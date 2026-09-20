using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading.Tasks;

namespace Fili.PlaySphere.Stores;

/// <summary>
/// Real Steam integration via the locally installed client: parses
/// libraryfolders.vdf / appmanifest_*.acf for installed games and
/// loginusers.vdf for the signed-in account; launches through the
/// steam:// protocol. Listing the full (not-installed) library would
/// need a Steam Web API key and is out of scope for now.
/// </summary>
public sealed class SteamBackend : IStoreBackend
{
    // Steamworks redistributable pseudo-app that shows up in every library.
    private const string RedistributablesAppId = "228980";

    private readonly string? _rootOverride;

    public SteamBackend(string? rootOverride = null) => _rootOverride = rootOverride;

    public string StoreId => "steam";
    public string BackendName => "steam-client";

    public Task<BackendProbe> ProbeAsync() => Task.Run(() =>
    {
        try
        {
            var root = FindSteamRoot();
            if (root == null)
                return new BackendProbe(false, null, "Steam client not found on this machine.");

            var account = ReadAccountName(root);
            var count = ReadInstalledGames(root).Count;
            return new BackendProbe(true, account,
                $"Steam installation found · {Plural.Games(count)} installed.");
        }
        catch (Exception ex)
        {
            return new BackendProbe(false, null, $"Steam detection failed: {ex.Message}");
        }
    });

    public Task<IReadOnlyList<BackendGame>> GetGamesAsync(bool includeAccountLibrary = true) =>
        Task.Run<IReadOnlyList<BackendGame>>(() =>
    {
        try
        {
            var root = FindSteamRoot();
            return root == null ? Array.Empty<BackendGame>() : ReadInstalledGames(root);
        }
        catch
        {
            return Array.Empty<BackendGame>();
        }
    });

    public Task<LaunchResult> LaunchAsync(BackendGame game)
    {
        try
        {
            Process.Start(new ProcessStartInfo
            {
                FileName = $"steam://rungameid/{game.Id}",
                UseShellExecute = true
            });
            return Task.FromResult(new LaunchResult(true, $"Asked Steam to launch “{game.Title}”."));
        }
        catch (Exception ex)
        {
            return Task.FromResult(new LaunchResult(false, $"Could not reach the Steam client: {ex.Message}"));
        }
    }

    // ------------------------------------------------------------- helpers

    private string? FindSteamRoot()
    {
        // An explicit override pins the root — no silent fallback to the
        // machine-wide installation (important for tests and custom setups).
        if (_rootOverride != null)
        {
            return Directory.Exists(Path.Combine(_rootOverride, "steamapps"))
                ? _rootOverride
                : null;
        }

        var candidates = new List<string?>
        {
            Environment.GetEnvironmentVariable("STEAM_ROOT"),
        };

        if (OperatingSystem.IsWindows())
        {
            candidates.Add(Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86), "Steam"));
            candidates.Add(Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), "Steam"));
            candidates.Add(@"C:\Steam");
        }
        else
        {
            var home = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
            candidates.Add(Path.Combine(home, ".steam", "steam"));
            candidates.Add(Path.Combine(home, ".local", "share", "Steam"));
            candidates.Add(Path.Combine(home, "Library", "Application Support", "Steam"));
        }

        return candidates.FirstOrDefault(c =>
            !string.IsNullOrEmpty(c) && Directory.Exists(Path.Combine(c!, "steamapps")));
    }

    private static string? ReadAccountName(string root)
    {
        try
        {
            var path = Path.Combine(root, "config", "loginusers.vdf");
            if (!File.Exists(path))
                return null;
            var users = VdfParser.Parse(File.ReadAllText(path)).GetChild("users");
            if (users == null)
                return null;

            VdfNode? best = null;
            foreach (var user in users.Children.Values)
            {
                if (user.GetValue("MostRecent") == "1")
                {
                    best = user;
                    break;
                }
                best ??= user;
            }
            return best?.GetValue("PersonaName") ?? best?.GetValue("AccountName");
        }
        catch
        {
            return null;
        }
    }

    private static List<BackendGame> ReadInstalledGames(string root)
    {
        var games = new List<BackendGame>();

        foreach (var library in ReadLibraryPaths(root))
        {
            var steamapps = Path.Combine(library, "steamapps");
            if (!Directory.Exists(steamapps))
                continue;

            foreach (var manifest in Directory.EnumerateFiles(steamapps, "appmanifest_*.acf"))
            {
                try
                {
                    var app = VdfParser.Parse(File.ReadAllText(manifest)).GetChild("AppState");
                    var appId = app?.GetValue("appid");
                    var name = app?.GetValue("name");
                    if (app == null || appId == null || name == null || appId == RedistributablesAppId)
                        continue;

                    double sizeMb = 0;
                    if (double.TryParse(app.GetValue("SizeOnDisk"), out var bytes))
                        sizeMb = bytes / (1024 * 1024);

                    DateTime? lastPlayed = null;
                    if (long.TryParse(app.GetValue("LastPlayed"), out var unix) && unix > 0)
                        lastPlayed = DateTimeOffset.FromUnixTimeSeconds(unix).LocalDateTime;

                    var installDir = app.GetValue("installdir");
                    games.Add(new BackendGame
                    {
                        Id = appId,
                        Title = name,
                        Installed = true,
                        SizeMb = sizeMb,
                        LastPlayed = lastPlayed,
                        InstallPath = installDir == null
                            ? null
                            : Path.Combine(steamapps, "common", installDir),
                        LaunchTarget = appId,
                        // Public store CDN art, the portrait Steam itself uses.
                        CoverImageUrl =
                            $"https://cdn.cloudflare.steamstatic.com/steam/apps/{appId}/library_600x900.jpg"
                    });
                }
                catch
                {
                    // Skip unreadable manifests; keep the rest.
                }
            }
        }

        return games
            .GroupBy(g => g.Id)
            .Select(g => g.First())
            .OrderBy(g => g.Title)
            .ToList();
    }

    private static IEnumerable<string> ReadLibraryPaths(string root)
    {
        var paths = new List<string> { root };
        try
        {
            var vdfPath = Path.Combine(root, "steamapps", "libraryfolders.vdf");
            if (File.Exists(vdfPath))
            {
                var parsed = VdfParser.Parse(File.ReadAllText(vdfPath));
                var folders = parsed.GetChild("libraryfolders") ?? parsed.GetChild("LibraryFolders");
                if (folders != null)
                {
                    // New format: numbered children with a "path" value.
                    foreach (var child in folders.Children.Values)
                    {
                        var path = child.GetValue("path");
                        if (!string.IsNullOrEmpty(path))
                            paths.Add(path);
                    }
                    // Old format: numbered values that are the paths themselves.
                    foreach (var (key, value) in folders.Values)
                    {
                        if (int.TryParse(key, out _) && !string.IsNullOrEmpty(value))
                            paths.Add(value);
                    }
                }
            }
        }
        catch
        {
            // Fall back to the root library only.
        }
        return paths.Distinct(StringComparer.OrdinalIgnoreCase);
    }
}
