using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Threading.Tasks;

namespace Fili.PlaySphere.Stores;

/// <summary>
/// Epic Games Store via the legendary CLI (the same backend Heroic uses).
/// Reads legendary's own configuration directory — user.json (account),
/// installed.json (installs) and metadata/*.json (owned library) — and
/// launches through `legendary launch`. Signing in stays an external,
/// interactive step: run `legendary auth` once in a terminal.
/// </summary>
public sealed class LegendaryBackend : IStoreBackend, ISupportsOfflineFolders, ISupportsSignIn
{
    private readonly string? _configDirOverride;
    private readonly string? _binaryOverride;

    public LegendaryBackend(
        string? configDirOverride = null,
        string? binaryOverride = null,
        IStoreAuthenticator? authenticator = null,
        IEnumerable<string>? offlineFolders = null)
    {
        _configDirOverride = configDirOverride;
        _binaryOverride = binaryOverride;
        // An explicit config override means an isolated environment: never pick
        // up the real user's saved OAuth session in that case.
        Authenticator = authenticator ?? new EpicAuthenticator(
            configDirOverride == null ? new TokenStore() : TokenStore.InMemory());
        OfflineFolders = new List<string>(offlineFolders ?? Array.Empty<string>());
    }

    public string StoreId => "epic";
    public string BackendName => "legendary";

    public IStoreAuthenticator Authenticator { get; }
    public IList<string> OfflineFolders { get; }

    private string ConfigDir =>
        _configDirOverride
        ?? Environment.GetEnvironmentVariable("LEGENDARY_CONFIG_PATH")
        ?? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),
            ".config", "legendary");

    private string? Binary => _binaryOverride ?? CliLocator.Find("legendary");

    public Task<BackendProbe> ProbeAsync() => Task.Run(() =>
    {
        try
        {
            var offline = ScanOfflineFolders().Count;

            // 1. Signed in to Epic directly (in-app OAuth). Offline check only:
            //    never refresh tokens or contact Epic here.
            if (Authenticator.HasStoredSession)
            {
                var account = Authenticator.AccountName ?? "Epic account";
                var launcher = Binary != null
                    ? "legendary CLI available for launching."
                    : "legendary CLI missing — store games can be listed but not launched.";
                return new BackendProbe(true, account,
                    $"Signed in to Epic as {account} · {launcher} · {Plural.Games(offline)} from folders.");
            }

            // 2. legendary's own session (signed in via `legendary auth`).
            var userFile = Path.Combine(ConfigDir, "user.json");
            var hasBinary = Binary != null;
            if (File.Exists(userFile))
            {
                using var doc = JsonDocument.Parse(File.ReadAllText(userFile));
                var account = doc.RootElement.TryGetProperty("displayName", out var name)
                    ? name.GetString()
                    : null;
                var detail = hasBinary
                    ? $"legendary signed in · {Plural.Games(CountOwned())} in metadata · {Plural.Games(offline)} from folders."
                    : $"legendary account data found, but the CLI is missing from PATH (needed to launch) · {Plural.Games(offline)} from folders.";
                return new BackendProbe(true, account, detail);
            }

            // 3. Offline folders only.
            if (offline > 0)
            {
                return new BackendProbe(true, "Offline installs",
                    $"Not signed in · {Plural.Games(offline)} imported from folders.");
            }

            return new BackendProbe(false, null, hasBinary
                ? "legendary CLI found but no session — sign in to Epic here, or run `legendary auth`."
                : "No Epic games found. Sign in to Epic, add an offline folder, or install the legendary CLI.");
        }
        catch (Exception ex)
        {
            return new BackendProbe(false, null, $"Epic detection failed: {ex.Message}");
        }
    });

    public async Task<IReadOnlyList<BackendGame>> GetGamesAsync(bool includeAccountLibrary = true)
    {
        var merged = new Dictionary<string, BackendGame>(StringComparer.OrdinalIgnoreCase);

        // 1. Owned library straight from Epic when signed in here. Skipped for
        //    local-only refreshes: no session use, no network.
        if (includeAccountLibrary && Authenticator.HasStoredSession)
        {
            foreach (var game in await Authenticator.GetOnlineLibraryAsync())
                merged[game.Id] = game;
        }

        // 2. legendary's config (owned metadata + installs).
        foreach (var game in ReadLegendaryGames())
        {
            merged[game.Id] = merged.TryGetValue(game.Id, out var existing)
                ? existing with
                {
                    Installed = existing.Installed || game.Installed,
                    SizeMb = game.SizeMb > 0 ? game.SizeMb : existing.SizeMb,
                    InstallPath = game.InstallPath ?? existing.InstallPath,
                    Developer = existing.Developer ?? game.Developer,
                    LaunchTarget = game.LaunchTarget ?? existing.LaunchTarget,
                }
                : game;
        }

        // 3. Offline folders: always installed, launched by exe.
        foreach (var game in ScanOfflineFolders())
            merged[game.Id] = game;

        return merged.Values.OrderBy(g => g.Title).ToList();
    }

    private List<BackendGame> ReadLegendaryGames()
    {
        try
        {
            var installed = ReadInstalled();
            var games = new List<BackendGame>();
            var metadataDir = Path.Combine(ConfigDir, "metadata");

            if (Directory.Exists(metadataDir))
            {
                foreach (var file in Directory.EnumerateFiles(metadataDir, "*.json"))
                {
                    try
                    {
                        using var doc = JsonDocument.Parse(File.ReadAllText(file));
                        var rootElement = doc.RootElement;
                        var appName = rootElement.GetProperty("app_name").GetString();
                        var title = rootElement.TryGetProperty("app_title", out var t)
                            ? t.GetString()
                            : appName;
                        if (appName == null || title == null)
                            continue;

                        string? developer = null;
                        string? coverUrl = null;
                        if (rootElement.TryGetProperty("metadata", out var meta))
                        {
                            if (meta.TryGetProperty("developer", out var dev))
                                developer = dev.GetString();
                            coverUrl = PickKeyImage(meta);
                        }

                        installed.TryGetValue(appName, out var install);
                        games.Add(new BackendGame
                        {
                            Id = appName,
                            Title = title,
                            Installed = install != null,
                            SizeMb = install?.SizeMb ?? 0,
                            InstallPath = install?.Path,
                            Developer = developer,
                            LaunchTarget = appName,
                            CoverImageUrl = coverUrl
                        });
                    }
                    catch
                    {
                        // Skip malformed metadata entries.
                    }
                }
            }
            else
            {
                // No metadata cache yet: fall back to installed games only.
                games.AddRange(installed.Select(kv => new BackendGame
                {
                    Id = kv.Key,
                    Title = kv.Value.Title ?? kv.Key,
                    Installed = true,
                    SizeMb = kv.Value.SizeMb,
                    InstallPath = kv.Value.Path,
                    LaunchTarget = kv.Key
                }));
            }

            return games.OrderBy(g => g.Title).ToList();
        }
        catch
        {
            return new List<BackendGame>();
        }
    }

    private List<BackendGame> ScanOfflineFolders() =>
        OfflineFolders
            .SelectMany(folder => OfflineFolderScanner.Scan(folder, StoreId))
            .ToList();

    public Task<LaunchResult> LaunchAsync(BackendGame game)
    {
        // Offline / folder-imported games run their executable directly —
        // no CLI or store runtime involved.
        if (game.LaunchTarget != null && File.Exists(game.LaunchTarget))
        {
            try
            {
                Process.Start(new ProcessStartInfo
                {
                    FileName = game.LaunchTarget,
                    WorkingDirectory = Path.GetDirectoryName(game.LaunchTarget) ?? "",
                    UseShellExecute = true
                });
                return Task.FromResult(new LaunchResult(true, $"Launching “{game.Title}”."));
            }
            catch (Exception ex)
            {
                return Task.FromResult(new LaunchResult(false, $"Launch failed: {ex.Message}"));
            }
        }

        var binary = Binary;
        if (binary == null)
            return Task.FromResult(new LaunchResult(false,
                "The legendary CLI is not on PATH, so store-managed games cannot be launched."));
        try
        {
            Process.Start(new ProcessStartInfo
            {
                FileName = binary,
                ArgumentList = { "launch", game.LaunchTarget ?? game.Id },
                UseShellExecute = false,
                CreateNoWindow = true
            });
            return Task.FromResult(new LaunchResult(true, $"Launching “{game.Title}” via legendary."));
        }
        catch (Exception ex)
        {
            return Task.FromResult(new LaunchResult(false, $"legendary launch failed: {ex.Message}"));
        }
    }


    /// <summary>
    /// Picks store artwork out of legendary's cached Epic metadata. Heroic reads the
    /// same keyImages block; the tall box art is the closest match to a cover, with
    /// the wide box and then anything else as fallbacks.
    /// </summary>
    private static string? PickKeyImage(JsonElement metadata)
    {
        if (!metadata.TryGetProperty("keyImages", out var images) ||
            images.ValueKind != JsonValueKind.Array)
            return null;

        string? Find(string type)
        {
            foreach (var image in images.EnumerateArray())
            {
                if (image.TryGetProperty("type", out var t) &&
                    string.Equals(t.GetString(), type, StringComparison.OrdinalIgnoreCase) &&
                    image.TryGetProperty("url", out var url))
                    return url.GetString();
            }
            return null;
        }

        return Find("DieselGameBoxTall")
               ?? Find("DieselStoreFrontTall")
               ?? Find("DieselGameBox")
               ?? Find("Thumbnail");
    }

    private sealed record InstallInfo(string? Title, double SizeMb, string? Path);

    private Dictionary<string, InstallInfo> ReadInstalled()
    {
        var result = new Dictionary<string, InstallInfo>(StringComparer.OrdinalIgnoreCase);
        try
        {
            var path = Path.Combine(ConfigDir, "installed.json");
            if (!File.Exists(path))
                return result;
            using var doc = JsonDocument.Parse(File.ReadAllText(path));
            foreach (var entry in doc.RootElement.EnumerateObject())
            {
                double sizeMb = 0;
                if (entry.Value.TryGetProperty("install_size", out var size) &&
                    size.TryGetInt64(out var bytes))
                    sizeMb = bytes / (1024.0 * 1024.0);
                result[entry.Name] = new InstallInfo(
                    entry.Value.TryGetProperty("title", out var t) ? t.GetString() : null,
                    sizeMb,
                    entry.Value.TryGetProperty("install_path", out var p) ? p.GetString() : null);
            }
        }
        catch
        {
            // Treat as nothing installed.
        }
        return result;
    }

    private int CountOwned()
    {
        try
        {
            var metadataDir = Path.Combine(ConfigDir, "metadata");
            return Directory.Exists(metadataDir)
                ? Directory.EnumerateFiles(metadataDir, "*.json").Count()
                : 0;
        }
        catch
        {
            return 0;
        }
    }
}
