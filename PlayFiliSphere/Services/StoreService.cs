using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading.Tasks;
using Avalonia.Threading;
using PlayFiliSphere.Content;
using PlayFiliSphere.Models;

namespace PlayFiliSphere.Services;

public interface IStoreService
{
    /// <summary>The canonical integrations: Steam, Epic, GOG, Amazon.</summary>
    ObservableCollection<GameStore> Stores { get; }

    /// <summary>Entitlements of currently connected stores.</summary>
    ObservableCollection<StoreGame> Games { get; }

    GameStore? GetStore(string id);
    IEnumerable<StoreGame> GamesForStore(string storeId);

    Task ConnectAsync(GameStore store);
    Task DisconnectAsync(GameStore store);
    Task SyncAsync(GameStore store);

    void Install(StoreGame game);
    void CancelInstall(StoreGame game);
    void Uninstall(StoreGame game);
    void MarkLaunched(StoreGame game);
    void ToggleFavourite(StoreGame game);
}

/// <summary>
/// Heroic-style store integration layer. Authentication, library sync and
/// installs are simulated; the surface mirrors what per-store backends
/// (steam-client, legendary, gogdl, nile) will plug into later.
/// </summary>
public class StoreService : IStoreService
{
    private readonly INotificationService _notifications;
    private readonly List<StoreGame> _allGames;
    private readonly DispatcherTimer _installTimer;
    private readonly Random _random = new();

    public StoreService(INotificationService notifications, ILibraryContentSource? content)
    {
        _notifications = notifications;

        Stores = new ObservableCollection<GameStore>
        {
            new()
            {
                Id = "steam", Name = "Steam", Backend = "steam-client",
                Description = "The biggest PC catalogue, playtime tracking and cloud saves.",
                ColorA = "#66C0F4", ColorB = "#1B2838",
            },
            new()
            {
                Id = "epic", Name = "Epic Games Store", Backend = "legendary",
                Description = "Weekly free games and the Unreal ecosystem, driven by the legendary CLI.",
                ColorA = "#8A8A96", ColorB = "#18181C",
            },
            new()
            {
                Id = "gog", Name = "GOG.com", Backend = "gogdl", DrmFree = true,
                Description = "DRM-free installers and lovingly patched classics, via gogdl.",
                ColorA = "#B44AB8", ColorB = "#2B1030",
            },
            new()
            {
                Id = "amazon", Name = "Amazon Games", Backend = "nile",
                Description = "Prime Gaming grabs and Amazon exclusives, via the nile CLI.",
                ColorA = "#FF9900", ColorB = "#232F3E",
            },
        };

        _allGames = content?.CreateStoreGames() ?? new List<StoreGame>();

        var accounts = content?.CreateStoreAccounts() ?? new Dictionary<string, string>();
        foreach (var store in Stores)
        {
            if (!accounts.TryGetValue(store.Id, out var account))
                continue;
            store.AccountName = account;
            store.ConnectionState = StoreConnectionState.Connected;
            store.LastSynced = DateTime.Now.AddHours(-3);
        }

        Games = new ObservableCollection<StoreGame>();
        RebuildVisibleGames();

        _installTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(600) };
        _installTimer.Tick += (_, _) => TickInstalls();
    }

    public ObservableCollection<GameStore> Stores { get; }
    public ObservableCollection<StoreGame> Games { get; }

    public GameStore? GetStore(string id) => Stores.FirstOrDefault(s => s.Id == id);

    public IEnumerable<StoreGame> GamesForStore(string storeId) =>
        Games.Where(g => g.StoreId == storeId);

    public async Task ConnectAsync(GameStore store)
    {
        if (!store.IsDisconnected)
            return;
        store.ConnectionState = StoreConnectionState.Connecting;
        await Task.Delay(1200); // simulated OAuth round trip
        store.AccountName = "player.one";
        store.ConnectionState = StoreConnectionState.Syncing;
        await Task.Delay(900); // simulated entitlement fetch
        store.ConnectionState = StoreConnectionState.Connected;
        store.LastSynced = DateTime.Now;
        RebuildVisibleGames();

        var count = _allGames.Count(g => g.StoreId == store.Id);
        _notifications.Publish(new AppNotification
        {
            Title = $"{store.Name} connected",
            Message = count > 0 ? $"{count} games found in your library." : "No games found for this account.",
            IconKey = "IconStore"
        });
    }

    public Task DisconnectAsync(GameStore store)
    {
        if (store.IsDisconnected)
            return Task.CompletedTask;
        foreach (var game in _allGames.Where(g => g.StoreId == store.Id && g.IsInstalling))
        {
            game.InstallState = InstallState.NotInstalled;
            game.DownloadProgress = 0;
        }
        store.ConnectionState = StoreConnectionState.Disconnected;
        store.AccountName = null;
        RebuildVisibleGames();
        UpdateInstallTimer();
        return Task.CompletedTask;
    }

    public async Task SyncAsync(GameStore store)
    {
        if (!store.IsConnected || store.ConnectionState == StoreConnectionState.Syncing)
            return;
        store.ConnectionState = StoreConnectionState.Syncing;
        await Task.Delay(1100);
        store.ConnectionState = StoreConnectionState.Connected;
        store.LastSynced = DateTime.Now;
        _notifications.Publish(new AppNotification
        {
            Title = $"{store.Name} library synced",
            Message = "Your entitlements are up to date.",
            IconKey = "IconStore"
        });
    }

    public void Install(StoreGame game)
    {
        if (game.InstallState != InstallState.NotInstalled)
            return;
        game.DownloadProgress = 0;
        game.InstallState = InstallState.Downloading;
        UpdateInstallTimer();
    }

    public void CancelInstall(StoreGame game)
    {
        if (!game.IsInstalling)
            return;
        game.InstallState = InstallState.NotInstalled;
        game.DownloadProgress = 0;
        UpdateInstallTimer();
    }

    public void Uninstall(StoreGame game)
    {
        if (!game.IsInstalled)
            return;
        game.InstallState = InstallState.NotInstalled;
        game.DownloadProgress = 0;
    }

    public void MarkLaunched(StoreGame game)
    {
        game.LastPlayed = DateTime.Now;
        game.PlaytimeMinutes += 1;
    }

    public void ToggleFavourite(StoreGame game) => game.IsFavourite = !game.IsFavourite;

    private void RebuildVisibleGames()
    {
        var connected = Stores.Where(s => s.IsConnected).Select(s => s.Id).ToHashSet();
        Games.Clear();
        foreach (var game in _allGames.Where(g => connected.Contains(g.StoreId)))
            Games.Add(game);
    }

    private void TickInstalls()
    {
        foreach (var game in _allGames.Where(g => g.InstallState == InstallState.Downloading))
        {
            // Simulated install speed scales a little with title size.
            var step = 4 + _random.NextDouble() * 8;
            game.DownloadProgress = Math.Min(100, game.DownloadProgress + step);
            if (game.DownloadProgress >= 100)
            {
                game.InstallState = InstallState.Installed;
                _notifications.Publish(new AppNotification
                {
                    Title = "Install complete",
                    Message = $"{game.Title} is ready to launch from {game.StoreName}.",
                    IconKey = "IconStore"
                });
            }
        }
        UpdateInstallTimer();
    }

    private void UpdateInstallTimer()
    {
        var shouldRun = _allGames.Any(g => g.InstallState == InstallState.Downloading);
        if (shouldRun && !_installTimer.IsEnabled)
            _installTimer.Start();
        else if (!shouldRun && _installTimer.IsEnabled)
            _installTimer.Stop();
    }
}
