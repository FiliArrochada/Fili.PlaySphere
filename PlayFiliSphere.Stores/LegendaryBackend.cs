using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Threading.Tasks;

namespace PlayFiliSphere.Stores;

/// <summary>
/// Epic Games Store via the legendary CLI (the same backend Heroic uses).
/// Reads legendary's own configuration directory — user.json (account),
/// installed.json (installs) and metadata/*.json (owned library) — and
/// launches through `legendary launch`. Signing in stays an external,
/// interactive step: run `legendary auth` once in a terminal.
/// </summary>
public sealed class LegendaryBackend : IStoreBackend
{
    private readonly string? _configDirOverride;
    private readonly string? _binaryOverride;

    public LegendaryBackend(string? configDirOverride = null, string? binaryOverride = null)
    {
        _configDirOverride = configDirOverride;
        _binaryOverride = binaryOverride;
    }

    public string StoreId => "epic";
    public string BackendName => "legendary";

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
            var userFile = Path.Combine(ConfigDir, "user.json");
            var hasBinary = Binary != null;

            if (!File.Exists(userFile))
            {
                return new BackendProbe(false, null, hasBinary
                    ? "legendary CLI found, but not signed in — run `legendary auth` in a terminal."
                    : "legendary CLI not found — install it and run `legendary auth`.");
            }

            using var doc = JsonDocument.Parse(File.ReadAllText(userFile));
            var account = doc.RootElement.TryGetProperty("displayName", out var name)
                ? name.GetString()
                : null;

            var detail = hasBinary
                ? $"legendary signed in · {CountOwned()} games in metadata."
                : "legendary account data found, but the CLI is missing from PATH (needed to launch).";
            return new BackendProbe(true, account, detail);
        }
        catch (Exception ex)
        {
            return new BackendProbe(false, null, $"legendary detection failed: {ex.Message}");
        }
    });

    public Task<IReadOnlyList<BackendGame>> GetGamesAsync() => Task.Run<IReadOnlyList<BackendGame>>(() =>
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
                        if (rootElement.TryGetProperty("metadata", out var meta) &&
                            meta.TryGetProperty("developer", out var dev))
                            developer = dev.GetString();

                        installed.TryGetValue(appName, out var install);
                        games.Add(new BackendGame
                        {
                            Id = appName,
                            Title = title,
                            Installed = install != null,
                            SizeMb = install?.SizeMb ?? 0,
                            InstallPath = install?.Path,
                            Developer = developer,
                            LaunchTarget = appName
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
            return Array.Empty<BackendGame>();
        }
    });

    public Task<LaunchResult> LaunchAsync(BackendGame game)
    {
        var binary = Binary;
        if (binary == null)
            return Task.FromResult(new LaunchResult(false,
                "The legendary CLI is not on PATH, so the game cannot be launched."));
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
