using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json.Nodes;

namespace Fili.PlaySphere.Streaming;

/// <summary>Thrown when Sunshine does not accept the web UI's username and password.</summary>
public sealed class SunshineLoginException() : Exception("Sunshine did not accept the username and password.");

/// <summary>
/// The app list of the Sunshine running on this machine, through the local API behind its web UI,
/// signed in with the web UI's username and password. What it answers was found by trying it
/// against a running host.
/// </summary>
public sealed class SunshineApps : IDisposable
{
    public const int DefaultPort = 47990;

    private readonly HttpClient _http;

    /// <param name="handler">Replaces the connection, for tests.</param>
    public SunshineApps(string username, string password, int port = DefaultPort, HttpMessageHandler? handler = null)
    {
        // Its certificate is self-signed. That is accepted only because the address is always this
        // machine's own: the password never leaves it.
        _http = new HttpClient(handler ?? new SocketsHttpHandler
        {
            AllowAutoRedirect = false,
            UseProxy = false,
            SslOptions = { RemoteCertificateValidationCallback = (_, _, _, _) => true },
        })
        {
            BaseAddress = new Uri($"https://127.0.0.1:{port}/api/"),
            Timeout = TimeSpan.FromSeconds(15),
        };
        _http.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Basic",
            Convert.ToBase64String(Encoding.UTF8.GetBytes($"{username}:{password}")));
    }

    /// <summary>Every app, in the order their indexes count.</summary>
    public async Task<IReadOnlyList<JsonObject>> GetAsync(CancellationToken cancel = default)
    {
        var root = await SendAsync(HttpMethod.Get, "apps", null, cancel);
        return root["apps"]?.AsArray().OfType<JsonObject>().ToList()
               ?? throw new HostException("Sunshine's answer has no app list.");
    }

    /// <summary>Replaces the app at <paramref name="index"/>, or adds it with -1. A field left out is lost.</summary>
    public Task SaveAsync(JsonObject app, int index, CancellationToken cancel = default)
    {
        var body = (JsonObject)app.DeepClone();
        body["index"] = index;
        return SendAsync(HttpMethod.Post, "apps", body, cancel);
    }

    public Task DeleteAsync(int index, CancellationToken cancel = default) =>
        SendAsync(HttpMethod.Delete, $"apps/{index}", null, cancel);

    /// <summary>Stores a PNG cover and returns the path an app names it by.</summary>
    public async Task<string> UploadCoverAsync(string key, byte[] png, CancellationToken cancel = default)
    {
        var root = await SendAsync(HttpMethod.Post, "covers/upload",
            new JsonObject { ["key"] = key, ["data"] = Convert.ToBase64String(png) }, cancel);
        return (string?)root["path"] ?? throw new HostException("Sunshine did not say where it kept the cover.");
    }

    private async Task<JsonObject> SendAsync(HttpMethod method, string path, JsonObject? body, CancellationToken cancel)
    {
        using var request = new HttpRequestMessage(method, path);
        if (body != null)
            request.Content = new StringContent(body.ToJsonString(), Encoding.UTF8, "application/json");
        else if (method == HttpMethod.Delete)
            request.Content = new StringContent("", Encoding.UTF8, "application/json");

        using var response = await _http.SendAsync(request, cancel);
        if (response.StatusCode == HttpStatusCode.Unauthorized)
            throw new SunshineLoginException();
        if (!response.IsSuccessStatusCode)
            throw new HostException($"Sunshine answered {(int)response.StatusCode}.");

        var root = await response.Content.ReadFromJsonAsync<JsonObject>(cancel) ?? new JsonObject();
        if (root["status"] is JsonValue status && status.TryGetValue<bool>(out var ok) && !ok)
            throw new HostException($"Sunshine refused: {(string?)root["error"] ?? path}");
        return root;
    }

    public void Dispose() => _http.Dispose();
}
