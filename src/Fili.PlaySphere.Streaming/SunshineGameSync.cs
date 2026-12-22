using System.Text.Json.Nodes;
using System.Text.RegularExpressions;

namespace Fili.PlaySphere.Streaming;

/// <summary>A game to offer in Sunshine's app list.</summary>
/// <param name="GameId">The library id, <c>store:id</c>.</param>
/// <param name="CoverPng">Reads the cover as a PNG; null when there is none.</param>
public sealed record HostedGame(string GameId, string Title, Func<Task<byte[]?>> CoverPng);

/// <summary>What a sync changed.</summary>
public sealed record GameSyncResult(int Added, int Updated, int Removed);

/// <summary>
/// Keeps one app per game in Sunshine's list. An app is this library's when its command is
/// <c>… --launch "store:id"</c>; every other app is left alone, except one that starts the same GOG
/// game through Galaxy, which is taken over instead of listing the game twice.
/// </summary>
public static partial class SunshineGameSync
{
    /// <param name="executable">The program that runs <c>--launch</c>.</param>
    public static async Task<GameSyncResult> SyncAsync(
        SunshineApps sunshine, string executable, IReadOnlyList<HostedGame> games, CancellationToken cancel = default)
    {
        var wanted = games.DistinctBy(g => g.GameId).ToDictionary(g => g.GameId);
        var apps = await sunshine.GetAsync(cancel);
        var placed = new HashSet<string>();
        var surplus = new List<int>();
        int added = 0, updated = 0;

        for (var index = 0; index < apps.Count; index++)
        {
            var app = apps[index];
            var ownId = LaunchedGame(app);
            var id = ownId ?? GalaxyGame(app);
            if (id == null)
                continue;

            if (!wanted.TryGetValue(id, out var game) || !placed.Add(id))
            {
                if (ownId != null)
                    surplus.Add(index);
                continue;
            }

            // Whatever else the person set on the app (resolution commands, …) stays.
            var changed = (JsonObject)app.DeepClone();
            Fill(changed, game, executable);
            if (string.IsNullOrEmpty((string?)changed["image-path"]))
                await AddCoverAsync(sunshine, changed, game, cancel);
            if (JsonNode.DeepEquals(changed, app))
                continue;
            await sunshine.SaveAsync(changed, index, cancel);
            updated++;
        }

        // From the end, so the indexes still to go stay right; before adding, for the same reason.
        for (var i = surplus.Count - 1; i >= 0; i--)
            await sunshine.DeleteAsync(surplus[i], cancel);

        foreach (var game in wanted.Values.Where(g => !placed.Contains(g.GameId)))
        {
            var app = new JsonObject();
            Fill(app, game, executable);
            await AddCoverAsync(sunshine, app, game, cancel);
            await sunshine.SaveAsync(app, -1, cancel);
            added++;
        }

        return new GameSyncResult(added, updated, surplus.Count);
    }

    private static void Fill(JsonObject app, HostedGame game, string executable)
    {
        app["name"] = game.Title;
        app["cmd"] = $"\"{executable}\" --launch \"{game.GameId}\"";
        app["working-dir"] = Path.GetDirectoryName(executable) ?? "";
        // The command lasts as long as the game, so the stream ends with it.
        app["auto-detach"] = false;
        app["wait-all"] = false;
    }

    private static async Task AddCoverAsync(SunshineApps sunshine, JsonObject app, HostedGame game, CancellationToken cancel)
    {
        if (await game.CoverPng() is { } png)
            app["image-path"] = await sunshine.UploadCoverAsync("playsphere_" + UnsafeInAKey().Replace(game.GameId, "_"), png, cancel);
    }

    private static string? LaunchedGame(JsonObject app) => FirstGroup(LaunchCommand(), app);

    private static string? GalaxyGame(JsonObject app) =>
        FirstGroup(GalaxyCommand(), app) is { } id ? "gog:" + id : null;

    private static string? FirstGroup(Regex regex, JsonObject app) =>
        app["cmd"] is JsonValue value && value.TryGetValue<string>(out var command) &&
        regex.Match(command) is { Success: true } match
            ? match.Groups[1].Value
            : null;

    [GeneratedRegex("PlaySphere[^\"]*\"? --launch \"([^\"]+)\"", RegexOptions.IgnoreCase)]
    private static partial Regex LaunchCommand();

    [GeneratedRegex("GalaxyClient\\.exe\"? .*/command=runGame .*?/gameId=(\\d+)", RegexOptions.IgnoreCase)]
    private static partial Regex GalaxyCommand();

    [GeneratedRegex("[^A-Za-z0-9]+")]
    private static partial Regex UnsafeInAKey();
}
