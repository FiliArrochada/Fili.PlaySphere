using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Fili.PlaySphere.Models;
using Fili.PlaySphere.Streaming;

namespace Fili.PlaySphere.Services;

/// <summary>
/// Lists this machine's installed store games in its own Sunshine, so a streaming client shows
/// each as an app. Sunshine starts a game by running this program with <c>--launch</c>.
/// </summary>
public sealed class SunshineSyncService
{
    private readonly IStoreService _stores;
    private readonly CoverImageService _covers;
    private readonly Func<SunshineLogin, SunshineApps> _connect;
    private readonly string? _executable;

    /// <param name="executable">The program an app runs; null where there is none to run.</param>
    public SunshineSyncService(IStoreService stores, CoverImageService covers, SunshineLoginStore logins,
        Func<SunshineLogin, SunshineApps> connect, string? executable)
    {
        _stores = stores;
        _covers = covers;
        _connect = connect;
        _executable = executable;
        Logins = logins;
    }

    public SunshineLoginStore Logins { get; }

    /// <summary>False on the browser and mobile heads, which cannot host a stream.</summary>
    public bool IsSupported => _executable != null;

    /// <summary>This program's own executable on a desktop, else null (also when run by the dotnet host).</summary>
    public static string? DesktopExecutable()
    {
        if (!OperatingSystem.IsWindows() && !OperatingSystem.IsLinux() && !OperatingSystem.IsMacOS())
            return null;
        var path = Environment.ProcessPath;
        return Path.GetFileNameWithoutExtension(path) is { } name &&
               name.Contains("PlaySphere", StringComparison.OrdinalIgnoreCase)
            ? path
            : null;
    }

    /// <summary>
    /// Lists the installed games, updating and removing the apps of an earlier sync. Returns null,
    /// with nothing changed, when no game is installed: far likelier a missing drive than a wish
    /// to empty the list, which is what <see cref="RemoveAsync"/> is for.
    /// </summary>
    public async Task<GameSyncResult?> SyncAsync(SunshineLogin login)
    {
        await _stores.DetectBackendsAsync();
        var games = _stores.Games.Where(g => g.IsReal && g.IsInstalled).Select(Hosted).ToList();
        return games.Count == 0 ? null : await ApplyAsync(login, games);
    }

    /// <summary>Takes this library's games out of Sunshine again.</summary>
    public Task<GameSyncResult> RemoveAsync(SunshineLogin login) => ApplyAsync(login, new List<HostedGame>());

    private async Task<GameSyncResult> ApplyAsync(SunshineLogin login, IReadOnlyList<HostedGame> games)
    {
        using var sunshine = _connect(login);
        var result = await SunshineGameSync.SyncAsync(sunshine,
            _executable ?? throw new InvalidOperationException("No program to run on this platform."), games);
        Logins.Save(login);
        return result;
    }

    private HostedGame Hosted(StoreGame game) => new(game.Id, game.Title, () => _covers.GetPngAsync(game));
}
