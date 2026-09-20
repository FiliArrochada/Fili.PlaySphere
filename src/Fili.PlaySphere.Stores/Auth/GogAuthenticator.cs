using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text.Json;
using System.Threading.Tasks;
using System.Web;

namespace Fili.PlaySphere.Stores;

/// <summary>
/// Real GOG OAuth 2.0 sign-in and library listing.
///
/// Uses GOG's public Galaxy client credentials and endpoints — the same ones
/// gogdl / Heroic / LGOGDownloader rely on for interoperability. The user signs
/// in on GOG's own page in their browser; we only ever see the resulting
/// authorization code.
///
/// NOT VERIFIED AGAINST LIVE SERVERS in this environment (no account/network
/// available here). Endpoint shapes follow GOG's documented Galaxy flow; treat
/// live behaviour as unproven until someone signs in for real.
/// </summary>
public sealed class GogAuthenticator : IStoreAuthenticator
{
    private const string ClientId = "46899977096215655";
    private const string ClientSecret = "9d85c43b1482497dbbce61f6e4aa173a433796eeae2ca8c5f6129f2dc4de46d9";
    private const string RedirectUri = "https://embed.gog.com/on_login_success?origin=client";

    private readonly TokenStore _tokens;
    private readonly HttpClient _http;

    public GogAuthenticator(TokenStore tokens, HttpClient? http = null)
    {
        _tokens = tokens;
        _http = http ?? new HttpClient { Timeout = TimeSpan.FromSeconds(30) };
    }

    public string StoreId => "gog";

    public string AuthorizationUrl =>
        $"https://auth.gog.com/auth?client_id={ClientId}" +
        $"&redirect_uri={Uri.EscapeDataString(RedirectUri)}" +
        "&response_type=code&layout=client2";

    public string Instructions =>
        "Sign in on GOG's website. When you land on a blank page, copy the whole address " +
        "from the browser's address bar (it contains “code=…”) and paste it below.";

    public bool HasStoredSession => _tokens.Get(StoreId).HasToken;
    public string? AccountName => _tokens.Get(StoreId).AccountName;

    public async Task<StoreAuthResult> CompleteSignInAsync(string pastedValue)
    {
        var code = ExtractCode(pastedValue);
        if (code == null)
            return new StoreAuthResult(false,
                "No authorization code found. Paste the full redirect URL containing “code=…”.");

        try
        {
            var url = $"https://auth.gog.com/token?client_id={ClientId}" +
                      $"&client_secret={ClientSecret}" +
                      "&grant_type=authorization_code" +
                      $"&code={Uri.EscapeDataString(code)}" +
                      $"&redirect_uri={Uri.EscapeDataString(RedirectUri)}";

            using var response = await _http.GetAsync(url);
            var body = await response.Content.ReadAsStringAsync();
            if (!response.IsSuccessStatusCode)
                return new StoreAuthResult(false, $"GOG rejected the code ({(int)response.StatusCode}). {Trim(body)}");

            var session = ReadTokenResponse(body);
            if (!session.HasToken)
                return new StoreAuthResult(false, "GOG's reply contained no access token.");

            session.AccountName = await FetchUserNameAsync(session.AccessToken!) ?? "GOG account";
            _tokens.Set(StoreId, session);
            return new StoreAuthResult(true, $"Signed in to GOG as {session.AccountName}.", session.AccountName);
        }
        catch (Exception ex)
        {
            return new StoreAuthResult(false, $"GOG sign-in failed: {ex.Message}");
        }
    }

    public async Task<StoreAuthResult> EnsureSessionAsync()
    {
        var session = _tokens.Get(StoreId);
        if (!session.HasToken)
            return new StoreAuthResult(false, "Not signed in to GOG.");
        if (!session.IsExpired)
            return new StoreAuthResult(true, "GOG session valid.", session.AccountName);
        if (string.IsNullOrEmpty(session.RefreshToken))
            return new StoreAuthResult(false, "GOG session expired — please sign in again.");

        try
        {
            var url = $"https://auth.gog.com/token?client_id={ClientId}" +
                      $"&client_secret={ClientSecret}" +
                      "&grant_type=refresh_token" +
                      $"&refresh_token={Uri.EscapeDataString(session.RefreshToken)}";

            using var response = await _http.GetAsync(url);
            var body = await response.Content.ReadAsStringAsync();
            if (!response.IsSuccessStatusCode)
                return new StoreAuthResult(false, "GOG session could not be refreshed — please sign in again.");

            var refreshed = ReadTokenResponse(body);
            refreshed.AccountName = session.AccountName;
            _tokens.Set(StoreId, refreshed);
            return new StoreAuthResult(true, "GOG session refreshed.", refreshed.AccountName);
        }
        catch (Exception ex)
        {
            return new StoreAuthResult(false, $"GOG refresh failed: {ex.Message}");
        }
    }

    public async Task<IReadOnlyList<BackendGame>> GetOnlineLibraryAsync()
    {
        var ensured = await EnsureSessionAsync();
        if (!ensured.Success)
            return Array.Empty<BackendGame>();

        var session = _tokens.Get(StoreId);
        var games = new List<BackendGame>();

        try
        {
            using var request = new HttpRequestMessage(HttpMethod.Get, "https://embed.gog.com/user/data/games");
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", session.AccessToken);
            using var response = await _http.SendAsync(request);
            if (!response.IsSuccessStatusCode)
                return games;

            using var doc = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
            if (!doc.RootElement.TryGetProperty("owned", out var owned) ||
                owned.ValueKind != JsonValueKind.Array)
                return games;

            var ids = owned.EnumerateArray()
                .Select(e => e.ValueKind == JsonValueKind.Number
                    ? e.GetInt64().ToString()
                    : e.GetString())
                .Where(id => !string.IsNullOrEmpty(id))
                .Select(id => id!)
                .ToList();

            // Product details come in bulk; keep batches modest to stay polite.
            foreach (var batch in Chunk(ids, 40))
            {
                var url = "https://api.gog.com/products?ids=" + string.Join(",", batch);
                try
                {
                    using var detail = await _http.GetAsync(url);
                    if (!detail.IsSuccessStatusCode)
                        continue;
                    using var detailDoc = JsonDocument.Parse(await detail.Content.ReadAsStringAsync());
                    if (detailDoc.RootElement.ValueKind != JsonValueKind.Array)
                        continue;
                    foreach (var product in detailDoc.RootElement.EnumerateArray())
                    {
                        var id = product.TryGetProperty("id", out var idProp)
                            ? (idProp.ValueKind == JsonValueKind.Number
                                ? idProp.GetInt64().ToString()
                                : idProp.GetString())
                            : null;
                        var title = product.TryGetProperty("title", out var titleProp)
                            ? titleProp.GetString()
                            : null;
                        if (id == null || title == null)
                            continue;
                        games.Add(new BackendGame
                        {
                            Id = id,
                            Title = title,
                            Installed = false,
                            LaunchTarget = null
                        });
                    }
                }
                catch
                {
                    // Skip a failing batch, keep the rest of the library.
                }
            }
        }
        catch
        {
            // Network trouble: return whatever we managed to collect.
        }

        return games;
    }

    public void SignOut() => _tokens.Clear(StoreId);

    // ------------------------------------------------------------- helpers

    private async Task<string?> FetchUserNameAsync(string accessToken)
    {
        try
        {
            using var request = new HttpRequestMessage(HttpMethod.Get, "https://embed.gog.com/userData.json");
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);
            using var response = await _http.SendAsync(request);
            if (!response.IsSuccessStatusCode)
                return null;
            using var doc = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
            return doc.RootElement.TryGetProperty("username", out var username)
                ? username.GetString()
                : null;
        }
        catch
        {
            return null;
        }
    }

    private static StoreSession ReadTokenResponse(string body)
    {
        using var doc = JsonDocument.Parse(body);
        var root = doc.RootElement;
        var expiresIn = root.TryGetProperty("expires_in", out var exp) && exp.TryGetInt32(out var seconds)
            ? seconds
            : 3600;
        return new StoreSession
        {
            AccessToken = root.TryGetProperty("access_token", out var access) ? access.GetString() : null,
            RefreshToken = root.TryGetProperty("refresh_token", out var refresh) ? refresh.GetString() : null,
            AccountId = root.TryGetProperty("user_id", out var user) ? user.GetString() : null,
            ExpiresAt = DateTime.UtcNow.AddSeconds(expiresIn),
        };
    }

    /// <summary>Accept a full redirect URL, a query fragment, or a bare code.</summary>
    public static string? ExtractCode(string pasted)
    {
        var value = pasted?.Trim();
        if (string.IsNullOrEmpty(value))
            return null;

        if (value.Contains("code=", StringComparison.OrdinalIgnoreCase))
        {
            try
            {
                var queryStart = value.IndexOf('?');
                var query = queryStart >= 0 ? value[(queryStart + 1)..] : value;
                var parsed = HttpUtility.ParseQueryString(query);
                var code = parsed["code"];
                if (!string.IsNullOrEmpty(code))
                    return code;
            }
            catch
            {
                // Fall through to manual parsing.
            }

            var index = value.IndexOf("code=", StringComparison.OrdinalIgnoreCase) + 5;
            var end = value.IndexOfAny(new[] { '&', '#', ' ' }, index);
            return end < 0 ? value[index..] : value[index..end];
        }

        // A bare code pasted on its own.
        return value.Contains(' ') || value.Contains('/') ? null : value;
    }

    private static IEnumerable<List<T>> Chunk<T>(IEnumerable<T> source, int size)
    {
        var batch = new List<T>(size);
        foreach (var item in source)
        {
            batch.Add(item);
            if (batch.Count == size)
            {
                yield return batch;
                batch = new List<T>(size);
            }
        }
        if (batch.Count > 0)
            yield return batch;
    }

    private static string Trim(string body) =>
        body.Length <= 200 ? body : body[..200] + "…";
}
