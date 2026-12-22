using System.Net;
using System.Text;
using System.Text.Json.Nodes;
using Fili.PlaySphere.Services;
using Fili.PlaySphere.Stores;
using Fili.PlaySphere.Streaming;
using Xunit;

namespace Fili.PlaySphere.UnitTests;

/// <summary>
/// Listing the library in this machine's Sunshine, against a stand-in that keeps an app list the
/// way the real one was seen to: indexes count from the start and close up after a delete, and a
/// save replaces the whole app.
/// </summary>
public sealed class SunshineSyncTests : IDisposable
{
    private const string Program = "C:/Apps/Fili.PlaySphere.Desktop.exe";

    private readonly string _root = Path.Combine(Path.GetTempPath(), "playsphere-sunshine-" + Guid.NewGuid().ToString("N"));

    public SunshineSyncTests() => Directory.CreateDirectory(_root);

    public void Dispose()
    {
        try { Directory.Delete(_root, recursive: true); } catch (IOException) { }
    }

    private sealed class FakeSunshine(params string[] apps) : HttpMessageHandler
    {
        public List<JsonObject> Apps { get; } = apps.Select(a => (JsonObject)JsonNode.Parse(a)!).ToList();
        public List<string> Requests { get; } = new();

        public IEnumerable<string> Names => Apps.Select(a => (string)a["name"]!);

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancel)
        {
            var path = request.RequestUri!.AbsolutePath;
            Requests.Add($"{request.Method} {path}");
            if (Encoding.UTF8.GetString(Convert.FromBase64String(request.Headers.Authorization!.Parameter!)) != "me:secret")
                return Answer(HttpStatusCode.Unauthorized, """{"status":false}""");

            if (request.Method == HttpMethod.Get)
            {
                var list = new JsonArray(Apps.Select(a => a.DeepClone()).ToArray());
                return Answer(HttpStatusCode.OK, new JsonObject { ["apps"] = list }.ToJsonString());
            }
            if (request.Method == HttpMethod.Delete)
            {
                Apps.RemoveAt(int.Parse(path.Split('/')[^1]));
                return Answer(HttpStatusCode.OK, """{"status":true}""");
            }

            var body = (JsonObject)JsonNode.Parse(await request.Content!.ReadAsStringAsync(cancel))!;
            if (path.EndsWith("covers/upload"))
                return Answer(HttpStatusCode.OK, $$"""{"status":true,"path":"covers/{{body["key"]}}.png"}""");
            var index = (int)body["index"]!;
            body.Remove("index");
            if (index < 0)
                Apps.Add(body);
            else
                Apps[index] = body;
            return Answer(HttpStatusCode.OK, """{"status":true}""");
        }

        private static HttpResponseMessage Answer(HttpStatusCode code, string json) =>
            new(code) { Content = new StringContent(json, Encoding.UTF8, "application/json") };
    }

    private static HostedGame Game(string id, string title, bool cover = true) =>
        new(id, title, () => Task.FromResult(cover ? new byte[] { 1 } : null));

    private static Task<GameSyncResult> Sync(FakeSunshine host, params HostedGame[] games) =>
        SunshineGameSync.SyncAsync(new SunshineApps("me", "secret", handler: host), Program, games, TestContext.Current.CancellationToken);

    [Fact]
    public async Task ASyncAddsUpdatesAndRemovesItsOwnAppsAndKeepsThePersonsOwn()
    {
        var host = new FakeSunshine(
            """{"name":"Gone","cmd":"\"D:/Old/Fili.PlaySphere.Desktop.exe\" --launch \"gog:9\""}""",
            """{"name":"Desktop"}""",
            """{"name":"Old name","cmd":"\"D:/Old/Fili.PlaySphere.Desktop.exe\" --launch \"gog:1\"","image-path":"mine.png","prep-cmd":[{"do":"x"}]}""",
            """{"name":"Gone too","cmd":"\"D:/Old/Fili.PlaySphere.Desktop.exe\" --launch \"steam:9\""}""",
            """{"name":"Mine","cmd":"other.exe --launch \"gog:1\""}""");

        var result = await Sync(host, Game("gog:1", "Swan"), Game("steam:2", "Fox"), Game("epic:3", "Owl", cover: false));

        Assert.Equal(new GameSyncResult(Added: 2, Updated: 1, Removed: 2), result);
        Assert.Equal(new[] { "Desktop", "Swan", "Mine", "Fox", "Owl" }, host.Names);
        var swan = host.Apps[1];
        Assert.Equal($"\"{Program}\" --launch \"gog:1\"", (string)swan["cmd"]!);
        Assert.Equal("mine.png", (string)swan["image-path"]!);
        Assert.Equal("x", (string)swan["prep-cmd"]![0]!["do"]!);
        Assert.Equal("covers/playsphere_steam_2.png", (string)host.Apps[3]["image-path"]!);
        Assert.False(host.Apps[4].ContainsKey("image-path"));
    }

    [Fact]
    public async Task AGalaxyAppForTheSameGameIsTakenOverAndAnotherOneKept()
    {
        var host = new FakeSunshine(
            """{"name":"Swan","cmd":"\"C:\\GOG Galaxy\\GalaxyClient.exe\" /command=runGame /gameId=1 /path=\"D:\\Swan\"","image-path":"swan.png"}""",
            """{"name":"Other","cmd":"\"C:\\GOG Galaxy\\GalaxyClient.exe\" /command=runGame /gameId=12 /path=\"D:\\Other\""}""");

        var result = await Sync(host, Game("gog:1", "Swan"));

        Assert.Equal(new GameSyncResult(0, 1, 0), result);
        Assert.Equal(new[] { "Swan", "Other" }, host.Names);
        Assert.Contains("--launch \"gog:1\"", (string)host.Apps[0]["cmd"]!);
        Assert.Contains("GalaxyClient", (string)host.Apps[1]["cmd"]!);
    }

    [Fact]
    public async Task ASecondSyncChangesNothingAndAnEmptyOneRemovesOnlyTheGames()
    {
        var host = new FakeSunshine("""{"name":"Desktop"}""");
        var games = new[] { Game("gog:1", "Swan"), Game("gog:2", "Fox") };
        await Sync(host, games);

        host.Requests.Clear();
        Assert.Equal(new GameSyncResult(0, 0, 0), await Sync(host, games));
        Assert.Equal(new[] { "GET /api/apps" }, host.Requests);

        Assert.Equal(new GameSyncResult(0, 0, 2), await Sync(host));
        Assert.Equal(new[] { "Desktop" }, host.Names);
    }

    [Fact]
    public async Task AWrongPasswordIsSaidSoAndChangesNothing()
    {
        var host = new FakeSunshine("""{"name":"Desktop"}""");
        using var apps = new SunshineApps("me", "wrong", handler: host);

        await Assert.ThrowsAsync<SunshineLoginException>(() =>
            SunshineGameSync.SyncAsync(apps, Program, new[] { Game("gog:1", "Swan") }, TestContext.Current.CancellationToken));
        Assert.Single(host.Apps);
    }

    [Fact]
    public Task TheServiceListsInstalledGamesAndLeavesSunshineAloneWhenThereAreNone() => UiThread.RunAsync(async () =>
    {
        var host = new FakeSunshine();
        var logins = new SunshineLoginStore(Path.Combine(_root, "login"), new Reverse());
        var login = new SunshineLogin("me", "secret");
        SunshineSyncService Service() => new(
            new StoreService(new NotificationService(null), new Localizer(), null, new[] { new GogBackend(new[] { _root }) }),
            new CoverImageService(new AppConfig { DownloadCoverArt = false }), logins,
            l => new SunshineApps(l.Username, l.Password, handler: host), Program);

        Assert.Null(await Service().SyncAsync(login));
        Assert.Empty(host.Requests);
        Assert.Null(logins.Load());

        Directory.CreateDirectory(Path.Combine(_root, "Swan"));
        File.WriteAllText(Path.Combine(_root, "Swan", "goggame-1.info"),
            """{ "gameId": "1", "name": "Swan", "playTasks": [ { "path": "swan.exe", "isPrimary": true } ] }""");
        Assert.Equal(new GameSyncResult(1, 0, 0), await Service().SyncAsync(login));
        Assert.Equal(new[] { "Swan" }, host.Names);
        Assert.Equal(login, logins.Load());
    });

    [Fact]
    public void ThePasswordIsNeverWrittenReadably()
    {
        var login = new SunshineLogin("me", "secret");
        var open = new SunshineLoginStore(_root, protector: null);
        open.Save(login);
        Assert.Empty(Directory.GetFiles(_root));
        Assert.Null(open.Load());

        var store = new SunshineLoginStore(_root, new Reverse());
        store.Save(login);
        Assert.Equal(login, store.Load());
        Assert.DoesNotContain("secret", File.ReadAllText(Assert.Single(Directory.GetFiles(_root))));
    }

    /// <summary>Stands in for the platform's encryption.</summary>
    private sealed class Reverse : ISessionProtector
    {
        public byte[] Protect(byte[] data) => Enumerable.Reverse(data).ToArray();
        public byte[] Unprotect(byte[] data) => Enumerable.Reverse(data).ToArray();
    }
}
