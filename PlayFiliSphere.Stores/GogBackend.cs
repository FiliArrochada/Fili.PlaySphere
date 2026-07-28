using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Threading.Tasks;

namespace PlayFiliSphere.Stores;

/// <summary>
/// GOG integration via local installations: every GOG/gogdl install carries a
/// goggame-&lt;id&gt;.info manifest with the game's id, name and play tasks.
/// This backend scans the usual install folders (plus GOG_GAMES_PATH) and
/// launches the primary play task directly — DRM-free, no client needed.
/// Online library listing (OAuth against the GOG API, as gogdl/Heroic do)
/// is a later step.
/// </summary>
public sealed class GogBackend : IStoreBackend
{
    private readonly IReadOnlyList<string>? _foldersOverride;

    public GogBackend(IReadOnlyList<string>? foldersOverride = null) =>
        _foldersOverride = foldersOverride;

    public string StoreId => "gog";
    public string BackendName => "gogdl";

    private IEnumerable<string> GameFolders
    {
        get
        {
            if (_foldersOverride != null)
                return _foldersOverride;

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
            }
            else
            {
                var home = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
                folders.Add(Path.Combine(home, "GOG Games"));
                folders.Add(Path.Combine(home, "Games", "gog"));
            }
            return folders;
        }
    }

    public Task<BackendProbe> ProbeAsync() => Task.Run(() =>
    {
        try
        {
            var games = ScanInstalledGames();
            if (games.Count == 0)
            {
                return new BackendProbe(false, null,
                    "No local GOG installs found (looked for goggame-*.info manifests). " +
                    "Set GOG_GAMES_PATH to add a folder.");
            }
            return new BackendProbe(true, "Local installs",
                $"{games.Count} DRM-free GOG installs found on disk.");
        }
        catch (Exception ex)
        {
            return new BackendProbe(false, null, $"GOG detection failed: {ex.Message}");
        }
    });

    public Task<IReadOnlyList<BackendGame>> GetGamesAsync() =>
        Task.Run<IReadOnlyList<BackendGame>>(() =>
        {
            try
            {
                return ScanInstalledGames();
            }
            catch
            {
                return Array.Empty<BackendGame>();
            }
        });

    public Task<LaunchResult> LaunchAsync(BackendGame game)
    {
        if (game.LaunchTarget == null || !File.Exists(game.LaunchTarget))
            return Task.FromResult(new LaunchResult(false,
                "The game's executable could not be found on disk."));
        try
        {
            Process.Start(new ProcessStartInfo
            {
                FileName = game.LaunchTarget,
                WorkingDirectory = Path.GetDirectoryName(game.LaunchTarget) ?? "",
                UseShellExecute = true
            });
            return Task.FromResult(new LaunchResult(true, $"Launching “{game.Title}” (DRM-free)."));
        }
        catch (Exception ex)
        {
            return Task.FromResult(new LaunchResult(false, $"Launch failed: {ex.Message}"));
        }
    }

    private List<BackendGame> ScanInstalledGames()
    {
        var games = new List<BackendGame>();

        foreach (var folder in GameFolders.Where(Directory.Exists))
        {
            foreach (var gameDir in Directory.EnumerateDirectories(folder))
            {
                foreach (var infoFile in Directory.EnumerateFiles(gameDir, "goggame-*.info"))
                {
                    try
                    {
                        var game = ParseInfoFile(infoFile, gameDir);
                        if (game != null)
                            games.Add(game);
                    }
                    catch
                    {
                        // Skip malformed manifests.
                    }
                }
            }
        }

        return games
            .GroupBy(g => g.Id)
            .Select(g => g.First())
            .OrderBy(g => g.Title)
            .ToList();
    }

    private static BackendGame? ParseInfoFile(string infoFile, string gameDir)
    {
        using var doc = JsonDocument.Parse(File.ReadAllText(infoFile));
        var rootElement = doc.RootElement;

        var id = rootElement.TryGetProperty("gameId", out var idProp) ? idProp.GetString() : null;
        var name = rootElement.TryGetProperty("name", out var nameProp) ? nameProp.GetString() : null;
        if (id == null || name == null)
            return null;

        // DLC manifests reference a different root game — skip them.
        if (rootElement.TryGetProperty("rootGameId", out var rootId) &&
            rootId.GetString() is { } rootGameId && rootGameId != id)
            return null;

        string? exePath = null;
        if (rootElement.TryGetProperty("playTasks", out var tasks) &&
            tasks.ValueKind == JsonValueKind.Array)
        {
            foreach (var task in tasks.EnumerateArray())
            {
                var isPrimary = task.TryGetProperty("isPrimary", out var primary) &&
                                primary.ValueKind == JsonValueKind.True;
                var path = task.TryGetProperty("path", out var pathProp) ? pathProp.GetString() : null;
                if (path == null)
                    continue;
                var full = Path.Combine(gameDir, path.Replace('\\', Path.DirectorySeparatorChar));
                if (exePath == null || isPrimary)
                    exePath = full;
                if (isPrimary)
                    break;
            }
        }

        return new BackendGame
        {
            Id = id,
            Title = name,
            Installed = true,
            InstallPath = gameDir,
            LaunchTarget = exePath
        };
    }
}
