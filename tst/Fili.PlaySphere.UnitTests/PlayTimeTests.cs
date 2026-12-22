using Fili.PlaySphere.Models;
using Fili.PlaySphere.Services;
using Fili.PlaySphere.Stores;
using Xunit;

namespace Fili.PlaySphere.UnitTests;

/// <summary>
/// Play time from real sessions (design 01, first item): a launched game is timed from its first
/// process to its last, kept by library id, and shown when the library is read again.
/// </summary>
public sealed class PlayTimeTests : IDisposable
{
    private static readonly DateTime Noon = new(2026, 12, 22, 12, 0, 0);
    private readonly string _folder = Directory.CreateTempSubdirectory("playsphere-playtime-").FullName;
    private readonly string _game;

    public PlayTimeTests() => _game = Directory.CreateDirectory(Path.Combine(_folder, "Swan")).FullName;

    public void Dispose() => Directory.Delete(_folder, recursive: true);

    [Fact]
    public void SessionsAddUpAndTheLatestEndIsLastPlayed()
    {
        var store = new PlayTimeStore(_folder);

        store.Add("gog:1", new PlaySession(Noon, Noon.AddMinutes(30)));
        store.Add("gog:1", new PlaySession(Noon.AddDays(-1), Noon.AddDays(-1).AddSeconds(100)));

        // 30 minutes and 1m40s, rounded to 2; the earlier session leaves the date alone.
        var record = new PlayTimeStore(_folder).Get("gog:1");
        Assert.Equal(new PlayRecord(32, Noon.AddMinutes(30)), record);
        Assert.Null(store.Get("gog:2"));
    }

    [Fact]
    public void ADamagedRecordStartsOver()
    {
        File.WriteAllText(Path.Combine(_folder, "playtime.json"), "{ not json");
        var store = new PlayTimeStore(_folder);

        Assert.Null(store.Get("gog:1"));
        Assert.Equal(5, store.Add("gog:1", new PlaySession(Noon, Noon.AddMinutes(5))).Minutes);
        // Written over the damage, not only shown.
        Assert.Equal(5, new PlayTimeStore(_folder).Get("gog:1")?.Minutes);
    }

    [Fact]
    public async Task ASessionRunsFromTheFirstProcessSeenToTheLast()
    {
        // Nothing, then the game for three looks, then nothing; the clock moves a minute a look.
        var looks = 0;
        var exe = Path.Combine(_game, "swan.exe");
        var watcher = new GameProcessWatcher(() => ++looks is >= 2 and <= 4 ? new[] { exe } : Array.Empty<string>())
        {
            Interval = TimeSpan.FromMilliseconds(5),
            QuietTime = TimeSpan.FromMilliseconds(100),
            Now = () => Noon.AddMinutes(looks),
        };

        var session = await watcher.WaitForSessionAsync(_game, TestContext.Current.CancellationToken);

        Assert.Equal(new PlaySession(Noon.AddMinutes(2), Noon.AddMinutes(4)), session);
    }

    [Fact]
    public async Task AGameStartedFromTheStreamingHostIsTimedToo()
    {
        var looks = 0;
        var exe = Path.Combine(_game, "swan.exe");
        var watcher = new GameProcessWatcher(() => ++looks <= 3 ? new[] { exe } : Array.Empty<string>())
        {
            Interval = TimeSpan.FromMilliseconds(5),
            QuietTime = TimeSpan.FromMilliseconds(100),
            Now = () => Noon.AddMinutes(10 * looks),
        };
        var playTime = new PlayTimeStore(_folder);

        Assert.Null(await new GameLauncher(new[] { new Store(_game) }, watcher, playTime).RunAsync("gog:1", TestContext.Current.CancellationToken));

        Assert.Equal(new PlayRecord(20, Noon.AddMinutes(30)), playTime.Get("gog:1"));
    }

    [Fact]
    public Task ALaunchedGameShowsItsTimeAndKeepsItForTheNextRead() => UiThread.RunAsync(async () =>
    {
        var playTime = new PlayTimeStore(_folder);
        playTime.Add("gog:1", new PlaySession(Noon, Noon.AddMinutes(45)));
        var exe = Path.Combine(_game, "swan.exe");
        var looks = 0;
        var watcher = new GameProcessWatcher(() => ++looks <= 2 ? new[] { exe } : Array.Empty<string>())
        {
            Interval = TimeSpan.FromMilliseconds(5),
            QuietTime = TimeSpan.FromMilliseconds(100),
            Now = () => Noon.AddDays(1).AddMinutes(15 * looks),
        };
        var service = new StoreService(new NotificationService(null), new Localizer(), null, new[] { new Store(_game) },
            playTime: playTime, watcher: watcher);
        var gog = service.GetStore("gog")!;
        await service.RefreshStoreAsync(gog, includeAccountLibrary: false);
        var game = Assert.Single(service.GamesForStore("gog"));
        // The recorded session shows as soon as the library is read.
        Assert.Equal(45, game.PlaytimeMinutes);
        Assert.Equal(Noon.AddMinutes(45), game.LastPlayed);

        // The launch times the session in the background until the game closes.
        Assert.Null(await service.LaunchRealAsync(game));
        for (var waited = 0; game.PlaytimeMinutes == 45 && waited < 200; waited++)
            await Task.Delay(25);

        Assert.Equal(60, game.PlaytimeMinutes);
        Assert.Equal(Noon.AddDays(1).AddMinutes(30), game.LastPlayed);
        Assert.Equal(new PlayRecord(60, Noon.AddDays(1).AddMinutes(30)), playTime.Get("gog:1"));
    });

    /// <summary>One installed GOG game in <c>folder</c>, whose launch always works.</summary>
    private sealed class Store(string folder) : IStoreBackend
    {
        public string StoreId => "gog";
        public string BackendName => "fake";
        public Task<BackendProbe> ProbeAsync() => Task.FromResult(new BackendProbe(true, null, "fake"));

        public Task<IReadOnlyList<BackendGame>> GetGamesAsync(bool includeAccountLibrary = true) =>
            Task.FromResult<IReadOnlyList<BackendGame>>(new[]
            {
                new BackendGame { Id = "1", Title = "Swan", Installed = true, InstallPath = folder, LaunchTarget = Path.Combine(folder, "swan.exe") },
            });

        public Task<LaunchResult> LaunchAsync(BackendGame game) => Task.FromResult(new LaunchResult(true, ""));
    }
}
