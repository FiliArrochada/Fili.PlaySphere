using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using System.Xml.Linq;

namespace Fili.PlaySphere.Streaming;

/// <summary>One app a host offers to stream, from its app list.</summary>
public sealed record HostApp(int Id, string Title);

/// <summary>What a host says about itself.</summary>
public sealed record HostInfo(string Name, string AppVersion, bool Paired, int HttpsPort, int CurrentGame);

/// <summary>Thrown when a host refuses a step or answers in a way pairing cannot accept.</summary>
public sealed class HostException(string message) : Exception(message);

/// <summary>
/// A Sunshine host's web endpoints: plain HTTP for its info and pairing, HTTPS with this client's
/// certificate for everything after. The host's own certificate is self-signed, so HTTPS trusts it
/// only when it is the one the host handed over while pairing.
/// </summary>
public sealed class SunshineHost : IDisposable
{
    public const int DefaultHttpPort = 47989;

    private readonly string _address;
    private readonly ClientIdentity _identity;
    private readonly HttpClient _http;
    private HttpClient? _https;
    private int _httpsPort;

    public SunshineHost(string address, ClientIdentity identity, X509Certificate2? pinnedServerCertificate = null)
    {
        _address = address;
        _identity = identity;
        ServerCertificate = pinnedServerCertificate;
        // getservercert waits until the person has typed the PIN on the host.
        _http = new HttpClient { Timeout = TimeSpan.FromMinutes(3) };
    }

    /// <summary>The host's certificate, known after pairing; keep it to talk to the host again.</summary>
    public X509Certificate2? ServerCertificate { get; private set; }

    public async Task<HostInfo> GetInfoAsync(CancellationToken cancel = default)
    {
        var root = ServerCertificate is null
            ? await GetAsync(Http("serverinfo"), cancel)
            : await GetAsync(await HttpsAsync("serverinfo", cancel), cancel, _https);
        return new HostInfo(
            (string?)root.Element("hostname") ?? "",
            (string?)root.Element("appversion") ?? "",
            (string?)root.Element("PairStatus") == "1",
            int.TryParse((string?)root.Element("HttpsPort"), out var port) ? port : 47984,
            int.TryParse((string?)root.Element("currentgame"), out var game) ? game : 0);
    }

    /// <summary>
    /// Pairs with the host using <paramref name="pin"/>, which the person types into the host's own
    /// PIN page while the first request waits. Afterwards <see cref="ServerCertificate"/> is set.
    /// </summary>
    public async Task PairAsync(string pin, string deviceName, CancellationToken cancel = default)
    {
        // 1. Salt and our certificate; the host answers with its certificate once the PIN is in.
        var salt = RandomNumberGenerator.GetBytes(16);
        var key = PairingCrypto.DeriveKey(salt, pin);
        var first = await GetAsync(Http("pair",
            ("devicename", deviceName), ("updateState", "1"), ("phrase", "getservercert"),
            ("salt", Convert.ToHexString(salt)),
            ("clientcert", Convert.ToHexString(System.Text.Encoding.UTF8.GetBytes(_identity.CertificatePem)))), cancel);
        RequirePaired(first, "getservercert");
        var serverPem = System.Text.Encoding.UTF8.GetString(Convert.FromHexString((string?)first.Element("plaincert") ?? ""));
        var serverCert = X509Certificate2.CreateFromPem(serverPem);

        // 2. Our challenge; the host returns a hash it can only make knowing the key, and its own challenge.
        var clientChallenge = RandomNumberGenerator.GetBytes(16);
        var second = await GetAsync(Http("pair", ("clientchallenge", Hex(PairingCrypto.Encrypt(key, clientChallenge)))), cancel);
        RequirePaired(second, "clientchallenge");
        var response = PairingCrypto.Decrypt(key, Convert.FromHexString((string?)second.Element("challengeresponse") ?? ""));
        var serverHash = response[..32];
        var serverChallenge = response[32..48];

        // 3. Our answer to the host's challenge; the host reveals its secret, signed with its key.
        var clientSecret = RandomNumberGenerator.GetBytes(16);
        var clientHash = PairingCrypto.Hash(serverChallenge, ClientIdentity.SignatureOf(_identity.Certificate), clientSecret);
        var third = await GetAsync(Http("pair", ("serverchallengeresp", Hex(PairingCrypto.Encrypt(key, clientHash)))), cancel);
        RequirePaired(third, "serverchallengeresp");
        var pairingSecret = Convert.FromHexString((string?)third.Element("pairingsecret") ?? "");
        var serverSecret = pairingSecret[..16];
        var serverSignature = pairingSecret[16..];

        using (var serverKey = serverCert.GetRSAPublicKey() ?? throw new HostException("The host's certificate has no RSA key."))
        {
            if (!serverKey.VerifyData(serverSecret, serverSignature, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1))
                throw new HostException("The host's secret is not signed by its certificate.");
        }
        var expected = PairingCrypto.Hash(clientChallenge, ClientIdentity.SignatureOf(serverCert), serverSecret);
        if (!CryptographicOperations.FixedTimeEquals(expected, serverHash))
            throw new HostException("The PIN did not match: the host's answer does not fit the key.");

        // 4. Our secret, signed with our key; the host checks it against our earlier hash.
        var signature = _identity.Key.SignData(clientSecret, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1);
        var fourth = await GetAsync(Http("pair", ("clientpairingsecret", Hex(clientSecret.Concat(signature).ToArray()))), cancel);
        RequirePaired(fourth, "clientpairingsecret");

        // 5. The same over HTTPS, which proves both certificates work for TLS.
        ServerCertificate = serverCert;
        var fifth = await GetAsync(await HttpsAsync("pair", cancel, ("phrase", "pairchallenge")), cancel, _https);
        RequirePaired(fifth, "pairchallenge");
    }

    public async Task<IReadOnlyList<HostApp>> GetAppsAsync(CancellationToken cancel = default)
    {
        var root = await GetAsync(await HttpsAsync("applist", cancel), cancel, _https);
        return root.Elements("App")
            .Select(a => new HostApp((int?)a.Element("ID") ?? 0, (string?)a.Element("AppTitle") ?? ""))
            .ToList();
    }

    /// <summary>
    /// Starts <paramref name="appId"/> for a stream of the given size, with a fresh session key
    /// (<paramref name="key"/>, 16 bytes) and key id. Returns the RTSP address the host gives.
    /// With <paramref name="resume"/>, joins the app the host is already running instead: the
    /// host refuses a launch while one runs.
    /// </summary>
    public async Task<Uri> LaunchAsync(int appId, int width, int height, int fps, byte[] key, int keyId,
        CancellationToken cancel = default, bool resume = false)
    {
        var root = await HttpsGetAsync(resume ? "resume" : "launch", cancel,
            ("appid", appId.ToString()), ("mode", $"{width}x{height}x{fps}"), ("additionalStates", "1"), ("sops", "0"),
            ("rikey", Convert.ToHexString(key).ToLowerInvariant()), ("rikeyid", keyId.ToString()),
            ("localAudioPlayMode", "0"), ("surroundAudioInfo", "196610"), ("remoteControllersBitmap", "0"),
            ("gcmap", "0"), ("hdrMode", "0"));
        var url = (string?)root.Element("sessionUrl0");
        return url is null ? new Uri($"rtsp://{_address}:48010") : new Uri(url);
    }

    /// <summary>Stops the app this client started.</summary>
    public Task CancelAsync(CancellationToken cancel = default) => HttpsGetAsync("cancel", cancel);

    /// <summary>A GET over HTTPS to any endpoint, for the steps after pairing (launch, cancel).</summary>
    public async Task<XElement> HttpsGetAsync(string endpoint, CancellationToken cancel, params (string Name, string Value)[] query) =>
        await GetAsync(await HttpsAsync(endpoint, cancel, query), cancel, _https);

    private string Http(string endpoint, params (string Name, string Value)[] query) =>
        Url($"http://{_address}:{DefaultHttpPort}", endpoint, query);

    private async Task<string> HttpsAsync(string endpoint, CancellationToken cancel, params (string Name, string Value)[] query)
    {
        if (_https is null)
        {
            if (_httpsPort == 0)
                _httpsPort = (await GetInfoWithoutTlsAsync(cancel)).HttpsPort;
            // The host wants the client certificate on every connection: a resumed TLS session
            // carries none, and the host ends the handshake.
            var handler = new SocketsHttpHandler
            {
                SslOptions = new System.Net.Security.SslClientAuthenticationOptions
                {
                    AllowTlsResume = false,
                    ClientCertificates = new X509CertificateCollection { _identity.Certificate },
                    RemoteCertificateValidationCallback = (_, cert, _, _) =>
                        cert is not null && ServerCertificate is not null && cert.GetRawCertData().AsSpan().SequenceEqual(ServerCertificate.RawData),
                },
            };
            _https = new HttpClient(handler) { Timeout = TimeSpan.FromSeconds(90) }; // launch waits for the app
        }
        return Url($"https://{_address}:{_httpsPort}", endpoint, query);
    }

    private async Task<HostInfo> GetInfoWithoutTlsAsync(CancellationToken cancel)
    {
        var root = await GetAsync(Http("serverinfo"), cancel);
        return new HostInfo("", "", false,
            int.TryParse((string?)root.Element("HttpsPort"), out var port) ? port : 47984, 0);
    }

    private string Url(string origin, string endpoint, (string Name, string Value)[] query)
    {
        var parts = new List<string> { $"uniqueid={_identity.UniqueId}", $"uuid={Guid.NewGuid():N}" };
        parts.AddRange(query.Select(q => $"{q.Name}={Uri.EscapeDataString(q.Value)}"));
        return $"{origin}/{endpoint}?{string.Join("&", parts)}";
    }

    private async Task<XElement> GetAsync(string url, CancellationToken cancel, HttpClient? client = null)
    {
        var text = await (client ?? _http).GetStringAsync(url, cancel);
        var root = XElement.Parse(text);
        var status = (string?)root.Attribute("status_code");
        if (status != "200")
            throw new HostException($"The host answered {status}: {(string?)root.Attribute("status_message")}");
        return root;
    }

    private static void RequirePaired(XElement root, string step)
    {
        if ((string?)root.Element("paired") != "1")
            throw new HostException($"The host refused pairing at {step}.");
    }

    private static string Hex(byte[] bytes) => Convert.ToHexString(bytes);

    public void Dispose()
    {
        _http.Dispose();
        _https?.Dispose();
    }
}
