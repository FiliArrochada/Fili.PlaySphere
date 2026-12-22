using Fili.PlaySphere.Stores;
using Xunit;

namespace Fili.PlaySphere.UnitTests;

/// <summary>
/// The store backends read what the store clients leave on disk. Each test builds that layout in
/// a throwaway folder and points the backend at it through its override, which never falls back
/// to the machine's own installs.
/// </summary>
public sealed class StoreBackendTests : IDisposable
{
    private readonly string _root = Path.Combine(Path.GetTempPath(), "playsphere-stores-" + Guid.NewGuid().ToString("N"));

    public StoreBackendTests() => Directory.CreateDirectory(_root);

    public void Dispose()
    {
        try { Directory.Delete(_root, recursive: true); } catch (IOException) { }
    }

    private string Write(string relative, string content = "")
    {
        var path = Path.Combine(_root, relative);
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllText(path, content);
        return path;
    }

    /// <summary>VDF with single quotes written for double, to keep one-line fixtures readable.</summary>
    private static string Q(string vdf) => vdf.Replace('\'', '"');

    private string Exe(string relative, int bytes = 1)
    {
        var path = Path.Combine(_root, relative);
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllBytes(path, new byte[bytes]);
        return path;
    }

    // ------------------------------------------------------------------ VDF

    [Fact]
    public void VdfReadsNestingCommentsEscapesAndUnquotedTokensCaseInsensitively()
    {
        var root = VdfParser.Parse("""
            // a comment
            "AppState"
            {
                "appid"  "10"
                "name"   "Say \"hi\"\tnow"
                unquoted value
                "UserConfig" { "language" "english" }
            }
            """);

        var app = root.GetChild("appstate");
        Assert.NotNull(app);
        Assert.Equal("10", app!.GetValue("APPID"));
        Assert.Equal("Say \"hi\"\tnow", app.GetValue("name"));
        Assert.Equal("value", app.GetValue("unquoted"));
        Assert.Equal("english", app.GetChild("UserConfig")!.GetValue("language"));
    }

    // ---------------------------------------------------------------- Steam

    [Fact]
    public async Task SteamListsEveryLibrarysGamesOnceSkippingTheRedistributables()
    {
        var steam = Path.Combine(_root, "Steam");
        var second = Path.Combine(_root, "Library2");
        Write("Steam/steamapps/libraryfolders.vdf", $$"""
            "libraryfolders"
            {
                "0" { "path" "{{steam.Replace("\\", "\\\\")}}" }
                "1" { "path" "{{second.Replace("\\", "\\\\")}}" }
            }
            """);
        Write("Steam/steamapps/appmanifest_20.acf",
            Q("'AppState' { 'appid' '20' 'name' 'Zeta' 'installdir' 'Zeta' 'SizeOnDisk' '2097152' 'LastPlayed' '0' }"));
        Write("Steam/steamapps/appmanifest_228980.acf",
            Q("'AppState' { 'appid' '228980' 'name' 'Steamworks Common Redistributables' }"));
        Write("Library2/steamapps/appmanifest_10.acf",
            Q("'AppState' { 'appid' '10' 'name' 'Alpha' 'installdir' 'Alpha' 'LastPlayed' '1700000000' }"));
        Write("Library2/steamapps/appmanifest_20.acf",
            Q("'AppState' { 'appid' '20' 'name' 'Zeta copy' }"));

        var games = await new SteamBackend(steam).GetGamesAsync();

        Assert.Equal(new[] { "Alpha", "Zeta" }, games.Select(g => g.Title));
        var zeta = games[1];
        Assert.Equal(2.0, zeta.SizeMb);
        Assert.Equal(Path.Combine(steam, "steamapps", "common", "Zeta"), zeta.InstallPath);
        Assert.Null(zeta.LastPlayed);
        Assert.NotNull(games[0].LastPlayed);
        Assert.All(games, g => Assert.True(g.Installed));
    }

    [Fact]
    public async Task SteamNamesTheMostRecentAccount()
    {
        Directory.CreateDirectory(Path.Combine(_root, "steamapps"));
        Write("config/loginusers.vdf", """
            "users"
            {
                "1" { "AccountName" "old" "PersonaName" "Old One" "MostRecent" "0" }
                "2" { "AccountName" "new" "PersonaName" "New One" "MostRecent" "1" }
            }
            """);

        var probe = await new SteamBackend(_root).ProbeAsync();

        Assert.True(probe.Available);
        Assert.Equal("New One", probe.AccountName);
    }

    [Fact]
    public async Task SteamWithAnOverrideThatHoldsNoInstallFindsNothing()
    {
        var probe = await new SteamBackend(Path.Combine(_root, "missing")).ProbeAsync();
        Assert.False(probe.Available);
        Assert.Empty(await new SteamBackend(Path.Combine(_root, "missing")).GetGamesAsync());
    }

    // ----------------------------------------------------------------- nile

    [Fact]
    public async Task NileMergesTheLibraryCacheWithInstallsInBothShapes()
    {
        Write("library.json", """
            [ { "product": { "id": "b", "title": "Bravo" } },
              { "id": "a", "title": "Alpha" },
              { "title": "no id" } ]
            """);
        Write("installed.json", """[ { "id": "a", "path": "D:/Games/Alpha" }, { "id": "c" } ]""");

        var games = await new NileBackend(_root, binaryOverride: "nile").GetGamesAsync();

        Assert.Equal(new[] { "Alpha", "Bravo", "c" }, games.Select(g => g.Title));
        Assert.True(games[0].Installed);
        Assert.Equal("D:/Games/Alpha", games[0].InstallPath);
        Assert.False(games[1].Installed);
        Assert.True(games[2].Installed);
    }

    // ------------------------------------------------------------ legendary

    [Fact]
    public async Task LegendaryReadsMetadataInstallsAndTheTallestBoxArt()
    {
        Write("metadata/Fox.json", """
            { "app_name": "Fox", "app_title": "Fox Game",
              "metadata": { "developer": "Den",
                "keyImages": [ { "type": "Thumbnail", "url": "thumb" },
                               { "type": "DieselGameBox", "url": "wide" },
                               { "type": "DieselGameBoxTall", "url": "tall" } ] } }
            """);
        Write("metadata/Owl.json", """{ "app_name": "Owl", "app_title": "Owl Game", "metadata": { "keyImages": [ { "type": "DieselGameBox", "url": "wide" } ] } }""");
        Write("installed.json", """{ "Fox": { "title": "Fox Game", "install_size": 1048576, "install_path": "D:/Fox" } }""");

        var games = await new LegendaryBackend(_root, binaryOverride: "legendary").GetGamesAsync(includeAccountLibrary: false);

        Assert.Equal(new[] { "Fox Game", "Owl Game" }, games.Select(g => g.Title));
        var fox = games[0];
        Assert.True(fox.Installed);
        Assert.Equal(1.0, fox.SizeMb);
        Assert.Equal("D:/Fox", fox.InstallPath);
        Assert.Equal("Den", fox.Developer);
        Assert.Equal("tall", fox.CoverImageUrl);
        Assert.Equal("wide", games[1].CoverImageUrl);
        Assert.False(games[1].Installed);
    }

    [Fact]
    public async Task LegendaryAddsOfflineFolderGamesWithoutASession()
    {
        Exe("Offline/Hawk/Hawk.exe");
        var backend = new LegendaryBackend(Path.Combine(_root, "cfg"), binaryOverride: "legendary",
            offlineFolders: new[] { Path.Combine(_root, "Offline") });

        var games = await backend.GetGamesAsync(includeAccountLibrary: false);
        var probe = await backend.ProbeAsync();

        Assert.Equal("Hawk", Assert.Single(games).Title);
        Assert.True(probe.Available);
        Assert.Equal("Offline installs", probe.AccountName);
    }

    // -------------------------------------------------------- offline folders

    [Fact]
    public void AFolderScanFindsGamesGroupedGamesAndGamesWithASupportFolder()
    {
        Exe("Games/Lynx/Lynx.exe");
        Exe("Games/Lynx/unins000.exe");
        Exe("Games/Collection/Moth/Moth.exe");
        Exe("Games/Collection/Newt/Newt.exe");
        Exe("Games/Otter/bin/otter_x64.exe");
        Directory.CreateDirectory(Path.Combine(_root, "Games", "Empty"));

        var games = OfflineFolderScanner.Scan(Path.Combine(_root, "Games"), "gog");

        Assert.Equal(new[] { "Lynx", "Moth", "Newt", "Otter" }, games.Select(g => g.Title).OrderBy(t => t));
        Assert.All(games, g => Assert.True(g.IsOffline && g.Installed));
        Assert.EndsWith("Lynx.exe", games.Single(g => g.Title == "Lynx").LaunchTarget);
        Assert.EndsWith("otter_x64.exe", games.Single(g => g.Title == "Otter").LaunchTarget);
    }

    [Fact]
    public void ARootPointedAtOneGameIsThatGameWithAStableId()
    {
        Exe("Single_Game/Run.exe");
        var first = Assert.Single(OfflineFolderScanner.Scan(Path.Combine(_root, "Single_Game"), "epic"));
        var again = Assert.Single(OfflineFolderScanner.Scan(Path.Combine(_root, "Single_Game"), "epic"));

        Assert.Equal("Single Game", first.Title);
        Assert.Equal(first.Id, again.Id);
        Assert.StartsWith("offline-epic-", first.Id);
    }

    [Fact]
    public void TheExecutablePickPrefersTheFoldersNameAndSkipsInstallersAndRedistributables()
    {
        Exe("Quail/big_other.exe", bytes: 5000);
        Exe("Quail/Bin/Quail.exe", bytes: 10);
        Exe("Quail/setup.exe", bytes: 9000);
        Exe("Quail/_CommonRedist/vc.exe", bytes: 9000);

        Assert.EndsWith(Path.Combine("Bin", "Quail.exe"), OfflineFolderScanner.FindGameExecutable(Path.Combine(_root, "Quail")));

        Exe("Raven/a.exe", bytes: 10);
        Exe("Raven/b.exe", bytes: 500);
        Assert.EndsWith("b.exe", OfflineFolderScanner.FindGameExecutable(Path.Combine(_root, "Raven")));
    }

    [Fact]
    public void AGogManifestGivesTheIdTitleAndPrimaryTaskAndADlcManifestIsSkipped()
    {
        Exe("Gog/Swan/game/swan.exe");
        Exe("Gog/Swan/tools.exe");
        Write("Gog/Swan/goggame-111.info", """
            { "gameId": "111", "name": "Swan Lake",
              "playTasks": [ { "path": "tools.exe" }, { "path": "game\\swan.exe", "isPrimary": true } ] }
            """);
        Write("Gog/Swan/goggame-222.info", """{ "gameId": "222", "rootGameId": "111", "name": "Swan DLC" }""");

        var game = Assert.Single(OfflineFolderScanner.Scan(Path.Combine(_root, "Gog"), "gog"));

        Assert.Equal("111", game.Id);
        Assert.Equal("Swan Lake", game.Title);
        Assert.Equal(Path.Combine(_root, "Gog", "Swan", "game", "swan.exe"), game.LaunchTarget);
        Assert.Equal("gog:111", game.CoverImageUrl);
        Assert.Null(OfflineFolderScanner.ParseGogInfo(Path.Combine(_root, "Gog", "Swan", "goggame-222.info"), Path.Combine(_root, "Gog", "Swan")));
    }

    [Fact]
    public async Task AGogGameKeepsItsArgumentsAndTheFolderItStartsIn()
    {
        Exe("Gog/Heron/DOSBOX/dosbox.exe");
        Write("Gog/Heron/goggame-333.info", """
            { "gameId": "333", "name": "Heron",
              "playTasks": [ { "path": "DOSBOX\\dosbox.exe", "arguments": "-conf \"..\\heron.conf\"", "workingDir": "DOSBOX", "isPrimary": true } ] }
            """);

        var game = Assert.Single(await new GogBackend(new[] { Path.Combine(_root, "Gog") }).GetGamesAsync());

        Assert.Equal("-conf \"..\\heron.conf\"", game.LaunchArguments);
        Assert.Equal(Path.Combine(_root, "Gog", "Heron", "DOSBOX"), game.WorkingDirectory);
    }

    [Fact]
    public void GalaxysOwnConfigNamesTheLibraryFolder()
    {
        Assert.Equal(@"D:\GogGames", GogBackend.GalaxyLibraryFolder(Write("galaxy.json", """{ "libraryPath": "D:\\GogGames" }""")));
        Assert.Null(GogBackend.GalaxyLibraryFolder(Write("none.json", """{ "libraryPath": -1 }""")));
        Assert.Null(GogBackend.GalaxyLibraryFolder(Write("broken.json", "{")));
        Assert.Null(GogBackend.GalaxyLibraryFolder(Path.Combine(_root, "missing.json")));
    }
}
