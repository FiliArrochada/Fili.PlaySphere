using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;

namespace Fili.PlaySphere.Stores;

/// <summary>
/// Real Epic Games Store sign-in and library listing.
///
/// Implements the same authorization-code exchange legendary uses: the user
/// signs in on Epic's own page, then Epic's redirect endpoint returns a JSON
/// blob containing an "authorizationCode" which the user pastes here. The
/// public launcher client credentials are the ones legendary/Heroic use for
/// interoperability; no credentials are ever entered into this app.
///
/// NOT VERIFIED AGAINST LIVE SERVERS in this environment (no account/network
/// available here). Endpoint shapes follow legendary's documented flow; treat
/// live behaviour as unproven until someone signs in for real.
/// </summary>
public sealed class EpicAuthenticator : IStoreAuthenticator
{
    private const string ClientId = "34a02cf8f4414e29b15921876da36f9a";
    private const string ClientSecret = "daafbccc737745039dffe53d94fc76cf";
    private const string TokenEndpoint =
        "https://account-public-service-prod03.ol.epicgames.com/account/api/oauth/token";
    private const string AssetsEndpoint =
        "https://launcher-public-service-prod06.ol.epicgames.com/launcher/api/public/assets/Windows?label=Live";
    private const string CatalogEndpoint =
        "https://catalog-public-service-prod06.ol.epicgames.com/catalog/api/shared/namespace";

    private readonly TokenStore _tokens;
    private readonly HttpClient _http;

    public EpicAuthenticator(TokenStore tokens, HttpClient? http = null)
    {
        _tokens = tokens;
        _http = http ?? new HttpClient { Timeout = TimeSpan.FromSeconds(30) };
    }

    public string StoreId => "epic";

    public string AuthorizationUrl =>
        "https://www.epicgames.com/id/login?redirectUrl=" +
        Uri.EscapeDataString(
            $"https://www.epicgames.com/id/api/redirect?clientId={ClientId}&responseType=code");

    public string Instructions =>
        "Sign in on Epic's website. Afterwards the page shows a small JSON blob containing " +
        "\"authorizationCode\": paste that code (or the whole JSON) below.";

    public bool HasStoredSession => _tokens.Get(StoreId).HasToken;
    public string? AccountName => _tokens.Get(StoreId).AccountName;

    public async Task<StoreAuthResult> CompleteSignInAsync(string pastedValue)
    {
        var code = ExtractCode(pastedValue);
        if (code == null)
            return new StoreAuthResult(false,
                "No authorization code found. Paste the JSON containing “authorizationCode” or the code itself.");

        try
        {
            using var request = new HttpRequestMessage(HttpMethod.Post, TokenEndpoint);
            request.Headers.Authorization = new AuthenticationHeaderValue("Basic", BasicCredentials());
            request.Content = new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["grant_type"] = "authorization_code",
                ["code"] = code,
                ["token_type"] = "eg1",
            });

            using var response = await _http.SendAsync(request);
            var body = await response.Content.ReadAsStringAsync();
            if (!response.IsSuccessStatusCode)
                return new StoreAuthResult(false,
                    $"Epic rejected the code ({(int)response.StatusCode}). Codes are single-use and expire quickly — try again. {Trim(body)}");

            var session = ReadTokenResponse(body);
            if (!session.HasToken)
                return new StoreAuthResult(false, "Epic's reply contained no access token.");

            _tokens.Set(StoreId, session);
            return new StoreAuthResult(true,
                $"Signed in to Epic as {session.AccountName ?? "your account"}.", session.AccountName);
        }
        catch (Exception ex)
        {
            return new StoreAuthResult(false, $"Epic sign-in failed: {ex.Message}");
        }
    }

    public async Task<StoreAuthResult> EnsureSessionAsync()
    {
        var session = _tokens.Get(StoreId);
        if (!session.HasToken)
            return new StoreAuthResult(false, "Not signed in to Epic.");
        if (!session.IsExpired)
            return new StoreAuthResult(true, "Epic session valid.", session.AccountName);
        if (string.IsNullOrEmpty(session.RefreshToken))
            return new StoreAuthResult(false, "Epic session expired — please sign in again.");

        try
        {
            using var request = new HttpRequestMessage(HttpMethod.Post, TokenEndpoint);
            request.Headers.Authorization = new AuthenticationHeaderValue("Basic", BasicCredentials());
            request.Content = new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["grant_type"] = "refresh_token",
                ["refresh_token"] = session.RefreshToken,
                ["token_type"] = "eg1",
            });

            using var response = await _http.SendAsync(request);
            var body = await response.Content.ReadAsStringAsync();
            if (!response.IsSuccessStatusCode)
                return new StoreAuthResult(false, "Epic session could not be refreshed — please sign in again.");

            var refreshed = ReadTokenResponse(body);
            refreshed.AccountName ??= session.AccountName;
            _tokens.Set(StoreId, refreshed);
            return new StoreAuthResult(true, "Epic session refreshed.", refreshed.AccountName);
        }
        catch (Exception ex)
        {
            return new StoreAuthResult(false, $"Epic refresh failed: {ex.Message}");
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
            // 1. Owned launcher assets: app name + namespace + catalog item id.
            using var request = new HttpRequestMessage(HttpMethod.Get, AssetsEndpoint);
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", session.AccessToken);
            using var response = await _http.SendAsync(request);
            if (!response.IsSuccessStatusCode)
                return games;

            using var doc = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
            if (doc.RootElement.ValueKind != JsonValueKind.Array)
                return games;

            var assets = new List<(string AppName, string Namespace, string CatalogItemId)>();
            foreach (var asset in doc.RootElement.EnumerateArray())
            {
                var appName = asset.TryGetProperty("appName", out var a) ? a.GetString() : null;
                var ns = asset.TryGetProperty("namespace", out var n) ? n.GetString() : null;
                var catalogId = asset.TryGetProperty("catalogItemId", out var c) ? c.GetString() : null;
                if (appName == null || ns == null || catalogId == null)
                    continue;
                assets.Add((appName, ns, catalogId));
            }

            // 2. Catalog lookup per namespace gives human titles.
            foreach (var group in assets.GroupBy(x => x.Namespace))
            {
                foreach (var batch in Chunk(group.ToList(), 30))
                {
                    var ids = string.Join("&", batch.Select(b => $"id={Uri.EscapeDataString(b.CatalogItemId)}"));
                    var url = $"{CatalogEndpoint}/{group.Key}/bulk/items?{ids}&country=US&locale=en-US";
                    try
                    {
                        using var catalogRequest = new HttpRequestMessage(HttpMethod.Get, url);
                        catalogRequest.Headers.Authorization =
                            new AuthenticationHeaderValue("Bearer", session.AccessToken);
                        using var catalogResponse = await _http.SendAsync(catalogRequest);
                        if (!catalogResponse.IsSuccessStatusCode)
                            continue;

                        using var catalogDoc =
                            JsonDocument.Parse(await catalogResponse.Content.ReadAsStringAsync());
                        foreach (var (appName, _, catalogItemId) in batch)
                        {
                            if (!catalogDoc.RootElement.TryGetProperty(catalogItemId, out var item))
                                continue;

                            // Skip DLC / non-game entries.
                            var isGame = !item.TryGetProperty("categories", out var categories) ||
                                         categories.ValueKind != JsonValueKind.Array ||
                                         categories.EnumerateArray().Any(cat =>
                                             cat.TryGetProperty("path", out var p) &&
                                             p.GetString() is "games" or "applications");
                            var isDlc = item.TryGetProperty("mainGameItem", out _);
                            if (!isGame || isDlc)
                                continue;

                            var title = item.TryGetProperty("title", out var t) ? t.GetString() : appName;
                            var developer = item.TryGetProperty("developer", out var d) ? d.GetString() : null;
                            games.Add(new BackendGame
                            {
                                Id = appName,
                                Title = title ?? appName,
                                Developer = developer,
                                Installed = false,
                                LaunchTarget = appName
                            });
                        }
                    }
                    catch
                    {
                        // Skip a failing batch, keep the rest.
                    }
                }
            }
        }
        catch
        {
            // Network trouble: return whatever we collected.
        }

        return games;
    }

    public void SignOut() => _tokens.Clear(StoreId);

    // ------------------------------------------------------------- helpers

    private static string BasicCredentials() =>
        Convert.ToBase64String(Encoding.UTF8.GetBytes($"{ClientId}:{ClientSecret}"));

    private static StoreSession ReadTokenResponse(string body)
    {
        using var doc = JsonDocument.Parse(body);
        var root = doc.RootElement;
        var expiresIn = root.TryGetProperty("expires_in", out var exp) && exp.TryGetInt32(out var seconds)
            ? seconds
            : 7200;
        return new StoreSession
        {
            AccessToken = root.TryGetProperty("access_token", out var access) ? access.GetString() : null,
            RefreshToken = root.TryGetProperty("refresh_token", out var refresh) ? refresh.GetString() : null,
            AccountId = root.TryGetProperty("account_id", out var id) ? id.GetString() : null,
            AccountName = root.TryGetProperty("displayName", out var name) ? name.GetString() : null,
            ExpiresAt = DateTime.UtcNow.AddSeconds(expiresIn),
        };
    }

    /// <summary>Accept the redirect JSON, a URL with ?code=, or a bare code.</summary>
    public static string? ExtractCode(string pasted)
    {
        var value = pasted?.Trim();
        if (string.IsNullOrEmpty(value))
            return null;

        // Epic's redirect endpoint returns JSON with authorizationCode.
        if (value.StartsWith('{'))
        {
            try
            {
                using var doc = JsonDocument.Parse(value);
                if (doc.RootElement.TryGetProperty("authorizationCode", out var code))
                    return code.GetString();
            }
            catch
            {
                // Fall through.
            }
        }

        if (value.Contains("authorizationCode", StringComparison.OrdinalIgnoreCase))
        {
            var marker = value.IndexOf("authorizationCode", StringComparison.OrdinalIgnoreCase);
            var quoteStart = value.IndexOf('"', value.IndexOf(':', marker) + 1);
            if (quoteStart > 0)
            {
                var quoteEnd = value.IndexOf('"', quoteStart + 1);
                if (quoteEnd > quoteStart)
                    return value[(quoteStart + 1)..quoteEnd];
            }
        }

        if (value.Contains("code=", StringComparison.OrdinalIgnoreCase))
        {
            var index = value.IndexOf("code=", StringComparison.OrdinalIgnoreCase) + 5;
            var end = value.IndexOfAny(new[] { '&', '#', ' ', '"' }, index);
            return end < 0 ? value[index..] : value[index..end];
        }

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

    private static string Trim(string body) => body.Length <= 200 ? body : body[..200] + "…";
}
