using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Threading.Tasks;

namespace Fili.PlaySphere.Stores;

/// <summary>
/// Amazon Games via the nile CLI (Heroic's Amazon backend). Reads nile's
/// configuration directory — user.json, library.json and installed.json —
/// and launches through `nile launch`. Signing in stays external:
/// run `nile auth --login` once in a terminal.
/// </summary>
public sealed class NileBackend : IStoreBackend
{
    private readonly string? _configDirOverride;
    private readonly string? _binaryOverride;

    public NileBackend(string? configDirOverride = null, string? binaryOverride = null)
    {
        _configDirOverride = configDirOverride;
        _binaryOverride = binaryOverride;
    }

    public string StoreId => "amazon";
    public string BackendName => "nile";

    private string ConfigDir
    {
        get
        {
            if (_configDirOverride != null)
                return _configDirOverride;
            var baseDir = OperatingSystem.IsWindows()
                ? Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData)
                : Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ".config");
            return Path.Combine(baseDir, "nile");
        }
    }

    private string? Binary => _binaryOverride ?? CliLocator.Find("nile");

    public Task<BackendProbe> ProbeAsync() => Task.Run(() =>
    {
        try
        {
            var userFile = Path.Combine(ConfigDir, "user.json");
            var hasBinary = Binary != null;

            if (!File.Exists(userFile))
            {
                return new BackendProbe(false, null, hasBinary
                    ? "nile CLI found, but not signed in — run `nile auth --login` in a terminal."
                    : "nile CLI not found — install it and run `nile auth --login`.");
            }

            string? account = null;
            try
            {
                using var doc = JsonDocument.Parse(File.ReadAllText(userFile));
                foreach (var property in new[] { "given_name", "name", "user_id" })
                {
                    if (FindStringDeep(doc.RootElement, property) is { } found)
                    {
                        account = found;
                        break;
                    }
                }
            }
            catch
            {
                // Account name is cosmetic; auth file existing is what matters.
            }

            var detail = hasBinary
                ? $"nile signed in · {Plural.Games(ReadLibrary().Count)} in library cache."
                : "nile account data found, but the CLI is missing from PATH (needed to launch).";
            return new BackendProbe(true, account, detail);
        }
        catch (Exception ex)
        {
            return new BackendProbe(false, null, $"nile detection failed: {ex.Message}");
        }
    });

    public Task<IReadOnlyList<BackendGame>> GetGamesAsync(bool includeAccountLibrary = true) =>
        Task.Run<IReadOnlyList<BackendGame>>(() =>
    {
        try
        {
            var installed = ReadInstalled();
            var library = ReadLibrary();

            // Installed-only entries missing from the library cache still count.
            foreach (var (id, path) in installed)
            {
                if (library.All(g => g.Id != id))
                    library.Add(new BackendGame { Id = id, Title = id, LaunchTarget = id });
            }

            return library
                .Select(g => installed.TryGetValue(g.Id, out var path)
                    ? g with { Installed = true, InstallPath = path }
                    : g)
                .OrderBy(g => g.Title)
                .ToList();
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
                "The nile CLI is not on PATH, so the game cannot be launched."));
        try
        {
            Process.Start(new ProcessStartInfo
            {
                FileName = binary,
                ArgumentList = { "launch", game.LaunchTarget ?? game.Id },
                UseShellExecute = false,
                CreateNoWindow = true
            });
            return Task.FromResult(new LaunchResult(true, $"Launching “{game.Title}” via nile."));
        }
        catch (Exception ex)
        {
            return Task.FromResult(new LaunchResult(false, $"nile launch failed: {ex.Message}"));
        }
    }

    private List<BackendGame> ReadLibrary()
    {
        var games = new List<BackendGame>();
        try
        {
            var path = Path.Combine(ConfigDir, "library.json");
            if (!File.Exists(path))
                return games;
            using var doc = JsonDocument.Parse(File.ReadAllText(path));
            if (doc.RootElement.ValueKind != JsonValueKind.Array)
                return games;

            foreach (var entry in doc.RootElement.EnumerateArray())
            {
                // Entries are either {product:{id,title}} or flat {id,title}.
                var product = entry.TryGetProperty("product", out var p) ? p : entry;
                var id = product.TryGetProperty("id", out var idProp) ? idProp.GetString() : null;
                var title = product.TryGetProperty("title", out var titleProp) ? titleProp.GetString() : null;
                if (id == null)
                    continue;
                games.Add(new BackendGame
                {
                    Id = id,
                    Title = title ?? id,
                    LaunchTarget = id
                });
            }
        }
        catch
        {
            // Treat as empty library.
        }
        return games;
    }

    private Dictionary<string, string?> ReadInstalled()
    {
        var result = new Dictionary<string, string?>(StringComparer.OrdinalIgnoreCase);
        try
        {
            var path = Path.Combine(ConfigDir, "installed.json");
            if (!File.Exists(path))
                return result;
            using var doc = JsonDocument.Parse(File.ReadAllText(path));
            if (doc.RootElement.ValueKind != JsonValueKind.Array)
                return result;
            foreach (var entry in doc.RootElement.EnumerateArray())
            {
                var id = entry.TryGetProperty("id", out var idProp) ? idProp.GetString() : null;
                if (id == null)
                    continue;
                result[id] = entry.TryGetProperty("path", out var p) ? p.GetString() : null;
            }
        }
        catch
        {
            // Treat as nothing installed.
        }
        return result;
    }

    private static string? FindStringDeep(JsonElement element, string propertyName)
    {
        if (element.ValueKind == JsonValueKind.Object)
        {
            foreach (var property in element.EnumerateObject())
            {
                if (property.NameEquals(propertyName) && property.Value.ValueKind == JsonValueKind.String)
                    return property.Value.GetString();
                if (FindStringDeep(property.Value, propertyName) is { } nested)
                    return nested;
            }
        }
        else if (element.ValueKind == JsonValueKind.Array)
        {
            foreach (var item in element.EnumerateArray())
            {
                if (FindStringDeep(item, propertyName) is { } nested)
                    return nested;
            }
        }
        return null;
    }
}
