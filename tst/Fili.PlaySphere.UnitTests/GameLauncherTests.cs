using Fili.PlaySphere.Stores;
using Xunit;

namespace Fili.PlaySphere.UnitTests;

/// <summary><c>--launch</c>: one game is started by id, and the wait lasts until it is closed.</summary>
public class GameLauncherTests
{
    private static readonly string Folder = Path.Combine(Path.GetTempPath(), "Swan");
    private static readonly string Launcher = Path.Combine(Folder, "launcher.exe");
    private static readonly string Swan = Path.Combine(Folder, "bin", "swan.exe");

    /// <summary>Looks return each entry in turn, then nothing running; the count is how many were made.</summary>
    private sealed class Processes(params string?[] looks)
    {
        public int Looks { get; private set; }

        public IEnumerable<string> Next()
        {
            var running = Looks < looks.Length ? looks[Looks] : null;
            Looks++;
            // A neighbour whose folder only starts with the same name is never the game.
            return running == null ? new[] { Folder + " 2" + Path.DirectorySeparatorChar + "other.exe" } : new[] { running };
        }
    }

    private static GameProcessWatcher Watcher(Processes processes, int startMs = 2000) => new(processes.Next)
    {
        Interval = TimeSpan.FromMilliseconds(5),
        QuietTime = TimeSpan.FromMilliseconds(400),
        StartTimeout = TimeSpan.FromMilliseconds(startMs),
    };

    private sealed class Store(bool launches = true) : IStoreBackend
    {
        public List<string> Launched { get; } = new();
        public string StoreId => "gog";
        public string BackendName => "fake";
        public Task<BackendProbe> ProbeAsync() => throw new NotSupportedException();

        public Task<IReadOnlyList<BackendGame>> GetGamesAsync(bool includeAccountLibrary = true)
        {
            Assert.False(includeAccountLibrary);
            return Task.FromResult<IReadOnlyList<BackendGame>>(new[]
            {
                new BackendGame { Id = "1", Title = "Swan", Installed = true, InstallPath = Folder },
                new BackendGame { Id = "2", Title = "Owned only" },
            });
        }

        public Task<LaunchResult> LaunchAsync(BackendGame game)
        {
            Launched.Add(game.Id);
            return Task.FromResult(new LaunchResult(launches, launches ? "" : "refused"));
        }
    }

    [Fact]
    public async Task TheWaitOutlastsALauncherHandingOverToTheGame()
    {
        // Nothing yet, the launcher, a gap while it hands over, then the game.
        var processes = new Processes(null, null, Launcher, null, null, Swan, Swan, Swan);
        var store = new Store();

        Assert.Null(await new GameLauncher(new[] { store }, Watcher(processes)).RunAsync("gog:1", TestContext.Current.CancellationToken));

        Assert.Equal(new[] { "1" }, store.Launched);
        Assert.True(processes.Looks > 8, $"stopped waiting after {processes.Looks} looks");
    }

    [Fact]
    public async Task AGameThatNeverAppearsOrCannotStartIsAnError()
    {
        var cancel = TestContext.Current.CancellationToken;
        Assert.Contains("did not start", await new GameLauncher(new[] { new Store() }, Watcher(new Processes(), startMs: 50)).RunAsync("gog:1", cancel));
        Assert.Equal("refused", await new GameLauncher(new[] { new Store(launches: false) }, Watcher(new Processes())).RunAsync("gog:1", cancel));
    }

    [Theory]
    [InlineData("")]
    [InlineData("gog")]
    [InlineData("other:1")]
    [InlineData("gog:2")]
    [InlineData("gog:3")]
    public async Task AnUnknownOrUninstalledGameStartsNothing(string id)
    {
        var store = new Store();
        Assert.NotNull(await new GameLauncher(new[] { store }, Watcher(new Processes())).RunAsync(id, TestContext.Current.CancellationToken));
        Assert.Empty(store.Launched);
    }

    [Fact]
    public async Task TheRunningProcessesOfThisMachineAreSeen()
    {
        // This test's own program runs from its folder, so the wait must still be on after a while.
        using var stop = new CancellationTokenSource(TimeSpan.FromMilliseconds(600));
        var watcher = new GameProcessWatcher { Interval = TimeSpan.FromMilliseconds(50), QuietTime = TimeSpan.Zero, StartTimeout = TimeSpan.Zero };
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
            watcher.WaitForExitAsync(Path.GetDirectoryName(Environment.ProcessPath)!, stop.Token));
    }
}
