using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace Fili.PlaySphere.Stores;

/// <summary>
/// Starts one installed game by its library id (<c>gog:1207659234</c>) without the app's window,
/// and stays until the game is closed. This is what a streaming host runs for a game: the stream
/// ends when this does. Only what is on this machine is read, never a store account.
/// </summary>
public sealed class GameLauncher(IEnumerable<IStoreBackend> backends, GameProcessWatcher watcher, PlayTimeStore? playTime = null)
{
    /// <summary>Returns null when the game ran and closed, otherwise why it did not.</summary>
    public async Task<string?> RunAsync(string gameId, CancellationToken cancel = default)
    {
        var parts = gameId.Split(':', 2);
        var backend = parts.Length == 2 ? backends.FirstOrDefault(b => b.StoreId == parts[0]) : null;
        if (backend == null)
            return $"“{gameId}” is not a store game's id.";

        var game = (await backend.GetGamesAsync(includeAccountLibrary: false))
            .FirstOrDefault(g => g.Id == parts[1] && g.Installed);
        if (game == null)
            return $"“{gameId}” is not installed on this machine.";

        var result = await backend.LaunchAsync(game);
        if (!result.Success)
            return result.Message;

        if (string.IsNullOrEmpty(game.InstallPath))
            return null; // nothing to watch: the game is on its own
        if (await watcher.WaitForSessionAsync(game.InstallPath, cancel) is not { } session)
            return $"“{game.Title}” did not start.";
        // The app shows this time the next time it reads the library.
        playTime?.Add(gameId, session);
        return null;
    }
}
