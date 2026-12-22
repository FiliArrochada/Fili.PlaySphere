using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Threading.Tasks;

namespace Fili.PlaySphere.Stores;

/// <summary>
/// GOG integration from three sources, merged by game id:
///   1. the signed-in GOG account's owned library (real OAuth, see GogAuthenticator),
///   2. local Galaxy/gogdl installs (goggame-*.info manifests in the usual folders),
///   3. user-added offline folders (plain installs / backups; exe auto-detected).
/// Everything is DRM-free, so launching runs the executable directly.
/// </summary>
public sealed class GogBackend : IStoreBackend, ISupportsOfflineFolders, ISupportsSignIn
{
    private readonly IReadOnlyList<string>? _galaxyFoldersOverride;

    public GogBackend(
        IReadOnlyList<string>? galaxyFoldersOverride = null,
        IStoreAuthenticator? authenticator = null,
        IEnumerable<string>? offlineFolders = null)
    {
        _galaxyFoldersOverride = galaxyFoldersOverride;
        // An explicit folder override means an isolated environment: never pick
        // up the real user's saved OAuth session in that case.
        Authenticator = authenticator ?? new GogAuthenticator(
            galaxyFoldersOverride == null ? new TokenStore() : TokenStore.InMemory());
        OfflineFolders = new List<string>(offlineFolders ?? Array.Empty<string>());
    }

    public string StoreId => "gog";
    public string BackendName => "gogdl";

    public IStoreAuthenticator Authenticator { get; }
    public IList<string> OfflineFolders { get; }

    private IEnumerable<string> GalaxyFolders
    {
        get
        {
            if (_galaxyFoldersOverride != null)
                return _galaxyFoldersOverride;

            var folders = new List<string>();
            var custom = Environment.GetEnvironmentVariable("GOG_GAMES_PATH");
            if (!string.IsNullOrEmpty(custom))
                folders.Add(custom);

            if (OperatingSystem.IsWindows())
            {
                folders.Add(Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86),
                    "GOG Galaxy", "Games"));
                folders.Add(@"C:\GOG Games");

                // The library folder chosen in Galaxy's settings, wherever it is.
                var library = GalaxyLibraryFolder(Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData),
                    "GOG.com", "Galaxy", "config.json"));
                if (library != null)
                    folders.Add(library);
            }
            else
            {
                var home = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
                folders.Add(Path.Combine(home, "GOG Games"));
                folders.Add(Path.Combine(home, "Games", "gog"));
            }
            return folders.Select(Path.TrimEndingDirectorySeparator)
                .Distinct(StringComparer.OrdinalIgnoreCase).ToList();
        }
    }

    /// <summary>The library folder GOG Galaxy's own config file names, or null when there is none.</summary>
    public static string? GalaxyLibraryFolder(string configFile)
    {
        try
        {
            if (!File.Exists(configFile))
                return null;
            using var doc = JsonDocument.Parse(File.ReadAllText(configFile));
            var path = doc.RootElement.TryGetProperty("libraryPath", out var value) &&
                       value.ValueKind == JsonValueKind.String
                ? value.GetString()
                : null;
            return string.IsNullOrWhiteSpace(path) ? null : path;
        }
        catch
        {
            return null; // unreadable or an unknown shape: the usual folders still count
        }
    }

    public Task<BackendProbe> ProbeAsync() => Task.Run(() =>
    {
        try
        {
            // Offline check only: never refresh tokens or contact GOG here.
            var signedIn = Authenticator.HasStoredSession;
            var local = ScanLocalInstalls().Count;
            var offline = ScanOfflineFolders().Count;

            if (signedIn)
            {
                var account = Authenticator.AccountName ?? "GOG account";
                return new BackendProbe(true, account,
                    $"Signed in to GOG as {account} · {Plural.Of(local, "Galaxy install")} · {Plural.Games(offline)} from folders.");
            }

            if (local + offline > 0)
            {
                return new BackendProbe(true, "Local installs",
                    $"Not signed in · {Plural.Of(local, "Galaxy install")} · {Plural.Games(offline)} from folders. " +
                    "Sign in to list your full GOG library.");
            }

            return new BackendProbe(false, null,
                "No GOG games found. Sign in to GOG, or add a folder containing offline installs.");
        }
        catch (Exception ex)
        {
            return new BackendProbe(false, null, $"GOG detection failed: {ex.Message}");
        }
    });

    public async Task<IReadOnlyList<BackendGame>> GetGamesAsync(bool includeAccountLibrary = true)
    {
        var merged = new Dictionary<string, BackendGame>(StringComparer.OrdinalIgnoreCase);

        // Owned library first (not installed), then local/offline installs win.
        // Skipped entirely for local-only refreshes: no session use, no network.
        if (includeAccountLibrary && Authenticator.HasStoredSession)
        {
            foreach (var game in await Authenticator.GetOnlineLibraryAsync())
                merged[game.Id] = game;
        }

        foreach (var game in ScanLocalInstalls().Concat(ScanOfflineFolders()))
        {
            if (merged.TryGetValue(game.Id, out var existing))
            {
                merged[game.Id] = existing with
                {
                    Installed = true,
                    SizeMb = game.SizeMb > 0 ? game.SizeMb : existing.SizeMb,
                    InstallPath = game.InstallPath,
                    LaunchTarget = game.LaunchTarget,
                    LaunchArguments = game.LaunchArguments,
                    WorkingDirectory = game.WorkingDirectory,
                    CoverImageUrl = game.CoverImageUrl ?? existing.CoverImageUrl,
                    IsOffline = game.IsOffline,
                };
            }
            else
            {
                merged[game.Id] = game;
            }
        }

        return merged.Values.OrderBy(g => g.Title).ToList();
    }

    public Task<LaunchResult> LaunchAsync(BackendGame game)
    {
        // DRM-free: run the executable directly.
        if (game.LaunchTarget != null && File.Exists(game.LaunchTarget))
        {
            try
            {
                Process.Start(new ProcessStartInfo
                {
                    FileName = game.LaunchTarget,
                    Arguments = game.LaunchArguments ?? "",
                    WorkingDirectory = game.WorkingDirectory ?? Path.GetDirectoryName(game.LaunchTarget) ?? "",
                    UseShellExecute = true
                });
                return Task.FromResult(new LaunchResult(true, $"Launching “{game.Title}” (DRM-free)."));
            }
            catch (Exception ex)
            {
                return Task.FromResult(new LaunchResult(false, $"Launch failed: {ex.Message}"));
            }
        }

        return Task.FromResult(new LaunchResult(false,
            game.Installed
                ? "No runnable executable was found for this game."
                : "This game is not installed locally. Install it (or add its folder) first."));
    }

    private List<BackendGame> ScanLocalInstalls()
    {
        var games = new List<BackendGame>();
        try
        {
            foreach (var folder in GalaxyFolders.Where(f => !string.IsNullOrWhiteSpace(f) && Directory.Exists(f)))
            {
                foreach (var gameDir in Directory.EnumerateDirectories(folder))
                {
                    foreach (var info in Directory.EnumerateFiles(gameDir, "goggame-*.info"))
                    {
                        var game = OfflineFolderScanner.ParseGogInfo(info, gameDir);
                        if (game != null)
                            games.Add(game);
                    }
                }
            }
        }
        catch
        {
            // Ignore unreadable roots.
        }
        return games;
    }

    private List<BackendGame> ScanOfflineFolders() =>
        OfflineFolders
            .SelectMany(folder => OfflineFolderScanner.Scan(folder, StoreId))
            .ToList();
}
