using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;

namespace Fili.PlaySphere.Stores;

/// <summary>
/// Imports games from plain folders on disk — offline installs, backups,
/// portable copies. Recognises GOG's goggame-*.info manifests when present
/// and otherwise falls back to picking the most plausible executable.
/// </summary>
public static class OfflineFolderScanner
{
    /// <summary>Executable names that are never the game itself.</summary>
    private static readonly string[] ExcludedNameFragments =
    {
        "unins", "uninstall", "setup", "install", "redist", "vcredist", "directx",
        "dxsetup", "dotnet", "crashreport", "crashhandler", "launcher_helper",
        "cleanup", "config", "settings", "patch", "update", "activation",
        "touchup", "helper", "reporter", "handler", "service", "server",
    };

    private static readonly string[] ExcludedDirFragments =
    {
        "redist", "redistributable", "_commonredist", "directx", "dotnet",
        "support", "vcredist", "prerequisites", "dependencies", "tools",
        "__redist", "installers",
    };

    /// <summary>Folders that are never a game on their own.</summary>
    private static readonly string[] SkippedFolderNames =
    {
        ".egstore", "manifests", "redist", "_commonredist", "directx",
        "$recycle.bin", "system volume information",
    };

    /// <summary>
    /// Scan a root folder for games. Each subdirectory is treated as a game;
    /// when a subdirectory holds no game itself we look one level deeper, so
    /// both "&lt;root&gt;/&lt;game&gt;" and "&lt;root&gt;/&lt;group&gt;/&lt;game&gt;"
    /// layouts work. A root pointed straight at a single game also works.
    /// </summary>
    public static IReadOnlyList<BackendGame> Scan(string root, string storeId, int maxDepth = 2)
    {
        var games = new List<BackendGame>();
        if (string.IsNullOrWhiteSpace(root) || !Directory.Exists(root))
            return games;

        ScanInto(games, root, storeId, depth: 0, maxDepth);

        // Nothing below the root? The root itself may be the game.
        if (games.Count == 0)
        {
            var game = ScanGameFolder(root, storeId);
            if (game != null)
                games.Add(game);
        }

        return games;
    }

    private static void ScanInto(List<BackendGame> games, string folder, string storeId,
        int depth, int maxDepth)
    {
        if (depth > maxDepth || games.Count >= 500)
            return;

        IEnumerable<string> subdirectories;
        try
        {
            subdirectories = Directory.EnumerateDirectories(folder);
        }
        catch
        {
            return; // unreadable folder contributes nothing
        }

        foreach (var directory in subdirectories)
        {
            var name = new DirectoryInfo(directory).Name;
            if (SkippedFolderNames.Any(skip => name.Equals(skip, StringComparison.OrdinalIgnoreCase)))
                continue;

            // A folder that holds a store manifest, or an executable right in it,
            // is the game itself.
            var hasManifest = HasGogManifest(directory);
            var directExe = hasManifest ? null : FindGameExecutable(directory, immediateOnly: true);

            if (!hasManifest && directExe == null && depth < maxDepth && IsGroupingFolder(directory))
            {
                // A container of game folders (e.g. "Epic Games/<game>"): go deeper
                // rather than importing the container as one bogus game.
                ScanInto(games, directory, storeId, depth + 1, maxDepth);
                continue;
            }

            var game = ScanGameFolder(directory, storeId);
            if (game != null)
                games.Add(game);
        }
    }

    private static bool HasGogManifest(string folder)
    {
        try
        {
            return Directory.EnumerateFiles(folder, "goggame-*.info").Any();
        }
        catch
        {
            return false;
        }
    }

    /// <summary>Subfolders that belong to a game rather than being games themselves.</summary>
    private static readonly string[] SupportSubdirNames =
    {
        "bin", "bin32", "bin64", "binaries", "win", "win32", "win64", "x64", "x86",
        "game", "app", "data", "retail", "build", "engine", "content", "release",
        "system", "exe", "launcher",
    };

    /// <summary>
    /// True when the folder looks like a container of game folders: it has no
    /// executable of its own, but its children do. A single child with a
    /// support-style name (bin/, Binaries/, …) means the folder IS the game.
    /// </summary>
    private static bool IsGroupingFolder(string folder)
    {
        var childrenWithExecutables = 0;
        string? lastChildName = null;

        try
        {
            foreach (var child in Directory.EnumerateDirectories(folder))
            {
                var name = new DirectoryInfo(child).Name;
                if (SkippedFolderNames.Any(skip => name.Equals(skip, StringComparison.OrdinalIgnoreCase)))
                    continue;
                if (!HasAnyExecutable(child))
                    continue;
                childrenWithExecutables++;
                lastChildName = name;
                if (childrenWithExecutables > 1)
                    return true; // several game-looking children → a container
            }
        }
        catch
        {
            return false;
        }

        if (childrenWithExecutables == 0 || lastChildName == null)
            return false;

        // One child only: a support folder means the parent is the game.
        return !SupportSubdirNames.Contains(lastChildName, StringComparer.OrdinalIgnoreCase);
    }

    private static bool HasAnyExecutable(string folder)
    {
        try
        {
            var checked_ = 0;
            foreach (var file in Directory.EnumerateFiles(folder, "*.exe", SearchOption.AllDirectories))
            {
                var name = Path.GetFileNameWithoutExtension(file);
                if (!ExcludedNameFragments.Any(bad => name.Contains(bad, StringComparison.OrdinalIgnoreCase)))
                    return true;
                if (++checked_ > 200)
                    break;
            }
        }
        catch
        {
            // Unreadable → treat as no executable.
        }
        return false;
    }

    /// <summary>Interpret a single folder as one game, or null if nothing usable is found.</summary>
    public static BackendGame? ScanGameFolder(string folder, string storeId)
    {
        try
        {
            // Preferred: a real GOG manifest gives us the id, title and play task.
            foreach (var info in Directory.EnumerateFiles(folder, "goggame-*.info"))
            {
                var manifest = ParseGogInfo(info, folder);
                if (manifest != null)
                    return manifest with { IsOffline = true };
            }

            var exe = FindGameExecutable(folder);
            if (exe == null)
                return null;

            var name = new DirectoryInfo(folder).Name;
            return new BackendGame
            {
                Id = $"offline-{storeId}-{StableHash(folder)}",
                Title = CleanTitle(name),
                Installed = true,
                SizeMb = MeasureFolderMb(folder),
                InstallPath = folder,
                LaunchTarget = exe,
                CoverImageUrl = LocalArtwork.Find(folder),
                IsOffline = true,
            };
        }
        catch
        {
            return null;
        }
    }

    /// <summary>Parse a goggame-&lt;id&gt;.info manifest (also used for Galaxy installs).</summary>
    public static BackendGame? ParseGogInfo(string infoFile, string gameDir)
    {
        try
        {
            using var doc = JsonDocument.Parse(File.ReadAllText(infoFile));
            var root = doc.RootElement;

            var id = root.TryGetProperty("gameId", out var idProp) ? idProp.GetString() : null;
            var name = root.TryGetProperty("name", out var nameProp) ? nameProp.GetString() : null;
            if (id == null || name == null)
                return null;

            // DLC manifests point at a different root game — skip them.
            if (root.TryGetProperty("rootGameId", out var rootId) &&
                rootId.GetString() is { } rootGameId && rootGameId != id)
                return null;

            string? exePath = null, arguments = null, workingDirectory = null;
            if (root.TryGetProperty("playTasks", out var tasks) && tasks.ValueKind == JsonValueKind.Array)
            {
                foreach (var task in tasks.EnumerateArray())
                {
                    var path = task.TryGetProperty("path", out var pathProp) ? pathProp.GetString() : null;
                    if (string.IsNullOrEmpty(path))
                        continue;
                    var full = InGame(path);
                    var isPrimary = task.TryGetProperty("isPrimary", out var primary) &&
                                    primary.ValueKind == JsonValueKind.True;
                    if (exePath == null || isPrimary)
                    {
                        exePath = full;
                        arguments = task.TryGetProperty("arguments", out var args) ? args.GetString() : null;
                        var folder = task.TryGetProperty("workingDir", out var dir) ? dir.GetString() : null;
                        workingDirectory = string.IsNullOrEmpty(folder) ? null : InGame(folder);
                    }
                    if (isPrimary)
                        break;
                }
            }

            exePath ??= FindGameExecutable(gameDir);

            return new BackendGame
            {
                Id = id,
                Title = name,
                Installed = true,
                SizeMb = MeasureFolderMb(gameDir),
                InstallPath = gameDir,
                LaunchTarget = exePath,
                LaunchArguments = arguments,
                WorkingDirectory = workingDirectory,
                CoverImageUrl = LocalArtwork.Find(gameDir) ?? $"gog:{id}",
            };

            string InGame(string relative) => Path.GetFullPath(Path.Combine(gameDir,
                relative.Replace('\\', Path.DirectorySeparatorChar).Replace('/', Path.DirectorySeparatorChar)));
        }
        catch
        {
            return null;
        }
    }

    /// <summary>
    /// Heuristic executable pick: prefer an exe whose name matches the folder,
    /// then the largest plausible exe, ignoring installers and redistributables.
    /// </summary>
    public static string? FindGameExecutable(string folder, bool immediateOnly = false)
    {
        try
        {
            var folderName = Normalise(new DirectoryInfo(folder).Name);
            var candidates = new List<FileInfo>();
            var searchOption = immediateOnly ? SearchOption.TopDirectoryOnly : SearchOption.AllDirectories;

            foreach (var file in Directory.EnumerateFiles(folder, "*.exe", searchOption))
            {
                var relative = Path.GetRelativePath(folder, file);
                if (relative.Split(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar)
                        .SkipLast(1)
                        .Any(segment => ExcludedDirFragments.Any(bad =>
                            segment.Contains(bad, StringComparison.OrdinalIgnoreCase))))
                    continue;

                var name = Path.GetFileNameWithoutExtension(file);
                if (ExcludedNameFragments.Any(bad => name.Contains(bad, StringComparison.OrdinalIgnoreCase)))
                    continue;

                // Keep the search bounded on huge trees.
                candidates.Add(new FileInfo(file));
                if (candidates.Count >= 400)
                    break;
            }

            if (candidates.Count == 0)
                return null;

            // Shallower paths win ties: a root-level exe beats a deeply nested one.
            return candidates
                .OrderByDescending(f => Normalise(Path.GetFileNameWithoutExtension(f.Name)) == folderName)
                .ThenByDescending(f => folderName.Length > 0 &&
                                       Normalise(Path.GetFileNameWithoutExtension(f.Name)).Contains(folderName))
                .ThenBy(f => f.FullName.Count(c => c is '\\' or '/'))
                .ThenByDescending(f => f.Length)
                .First().FullName;
        }
        catch
        {
            return null;
        }
    }

    private static double MeasureFolderMb(string folder)
    {
        try
        {
            long total = 0;
            var counted = 0;
            foreach (var file in Directory.EnumerateFiles(folder, "*", SearchOption.AllDirectories))
            {
                try
                {
                    total += new FileInfo(file).Length;
                }
                catch
                {
                    // Skip files we cannot stat.
                }
                if (++counted >= 20_000)
                    break; // don't crawl pathological trees forever
            }
            return total / (1024.0 * 1024.0);
        }
        catch
        {
            return 0;
        }
    }

    private static string CleanTitle(string folderName)
    {
        var cleaned = folderName.Replace('_', ' ').Replace('.', ' ').Trim();
        return string.IsNullOrWhiteSpace(cleaned) ? folderName : cleaned;
    }

    private static string Normalise(string value) =>
        new(value.Where(char.IsLetterOrDigit).Select(char.ToLowerInvariant).ToArray());

    private static string StableHash(string value)
    {
        // Deterministic across runs (string.GetHashCode is randomised per process).
        unchecked
        {
            var hash = 2166136261u;
            foreach (var c in value.ToLowerInvariant())
            {
                hash ^= c;
                hash *= 16777619u;
            }
            return hash.ToString("x8");
        }
    }
}
