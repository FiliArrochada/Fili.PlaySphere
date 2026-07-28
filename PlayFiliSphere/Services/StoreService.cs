using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading.Tasks;
using Avalonia.Threading;
using PlayFiliSphere.Content;
using PlayFiliSphere.Models;
using PlayFiliSphere.Stores;

namespace PlayFiliSphere.Services;

public interface IStoreService
{
    /// <summary>The canonical integrations: Steam, Epic, GOG, Amazon.</summary>
    ObservableCollection<GameStore> Stores { get; }

    /// <summary>Entitlements of currently connected stores.</summary>
    ObservableCollection<StoreGame> Games { get; }

    GameStore? GetStore(string id);
    IEnumerable<StoreGame> GamesForStore(string storeId);

    /// <summary>Probe the real backends (local Steam client, legendary/nile configs, GOG installs).</summary>
    Task DetectBackendsAsync();

    Task ConnectAsync(GameStore store);
    Task DisconnectAsync(GameStore store);
    Task SyncAsync(GameStore store);

    void Install(StoreGame game);
    void CancelInstall(StoreGame game);
    void Uninstall(StoreGame game);
    void MarkLaunched(StoreGame game);
    void ToggleFavourite(StoreGame game);

    /// <summary>Launch a real entitlement through its backend; null message on success.</summary>
    Task<string?> LaunchRealAsync(StoreGame game);
}

/// <summary>
/// Heroic-style store integration layer. Authentication, library sync and
/// installs are simulated; the surface mirrors what per-store backends
/// (steam-client, legendary, gogdl, nile) will plug into later.
/// </summary>
public class StoreService : IStoreService
{
    // Deterministic placeholder-art palette for imported (real) games.
    private static readonly (string A, string B)[] ImportPalette =
    {
        ("#23D9E7", "#12303B"), ("#FF2E88", "#3B0A22"), ("#9D6BFF", "#241040"),
        ("#3DFF8A", "#0E4A2E"), ("#FFD447", "#4A3608"), ("#FB923C", "#4A1D08"),
        ("#4E9BFF", "#122B4E"), ("#F472B6", "#3B0A28"), ("#86EFAC", "#123B22"),
        ("#67E8F9", "#0A2E3B"),
    };

    private readonly INotificationService _notifications;
    private readonly Dictionary<string, IStoreBackend> _backends;
    private readonly List<StoreGame> _allGames;
    private readonly DispatcherTimer _installTimer;
    private readonly Random _random = new();
    private Task? _probeTask;

    public StoreService(
        INotificationService notifications,
        ILibraryContentSource? content,
        IEnumerable<IStoreBackend>? backends = null)
    {
        _notifications = notifications;
        _backends = (backends ?? new IStoreBackend[]
        {
            new SteamBackend(),
            new LegendaryBackend(),
            new GogBackend(),
            new NileBackend(),
        }).ToDictionary(b => b.StoreId);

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

    public Task DetectBackendsAsync() => _probeTask ??= ProbeAllBackendsAsync();

    private async Task ProbeAllBackendsAsync()
    {
        foreach (var store in Stores)
        {
            if (!_backends.TryGetValue(store.Id, out var backend))
            {
                store.BackendStatus = "No backend implemented yet.";
                continue;
            }
            try
            {
                var probe = await backend.ProbeAsync();
                store.HasRealBackend = probe.Available;
                store.BackendStatus = probe.Detail;
            }
            catch (Exception ex)
            {
                store.HasRealBackend = false;
                store.BackendStatus = $"Backend probe failed: {ex.Message}";
            }
        }
    }

    public async Task ConnectAsync(GameStore store)
    {
        if (!store.IsDisconnected)
            return;

        if (store.HasRealBackend && _backends.TryGetValue(store.Id, out var backend))
        {
            await ConnectRealAsync(store, backend);
            return;
        }

        store.ConnectionState = StoreConnectionState.Connecting;
        await Task.Delay(1200); // simulated OAuth round trip
        if (store.ConnectionState != StoreConnectionState.Connecting)
            return; // user backed out mid-flight
        store.AccountName = "player.one";
        store.ConnectionState = StoreConnectionState.Syncing;
        await Task.Delay(900); // simulated entitlement fetch
        if (store.ConnectionState != StoreConnectionState.Syncing)
            return; // user disconnected mid-flight
        store.ConnectionState = StoreConnectionState.Connected;
        store.LastSynced = DateTime.Now;
        RebuildVisibleGames();

        var count = _allGames.Count(g => g.StoreId == store.Id);
        _notifications.Publish(new AppNotification
        {
            Title = $"{store.Name} connected (demo)",
            Message = count > 0
                ? $"{count} fictional demo games loaded — no real store connection was made."
                : "No demo games available for this store.",
            IconKey = "IconStore"
        });
    }

    private async Task ConnectRealAsync(GameStore store, IStoreBackend backend)
    {
        store.ConnectionState = StoreConnectionState.Connecting;
        var probe = await backend.ProbeAsync();
        if (store.ConnectionState != StoreConnectionState.Connecting)
            return; // user backed out mid-flight
        if (!probe.Available)
        {
            store.ConnectionState = StoreConnectionState.Disconnected;
            store.HasRealBackend = false;
            store.BackendStatus = probe.Detail;
            _notifications.Publish(new AppNotification
            {
                Title = $"{store.Name} backend unavailable",
                Message = probe.Detail,
                IconKey = "IconWarning"
            });
            return;
        }

        store.AccountName = probe.AccountName ?? "Local account";
        store.ConnectionState = StoreConnectionState.Syncing;
        var imported = await ImportRealGamesAsync(store, backend);
        if (store.ConnectionState != StoreConnectionState.Syncing)
            return; // user disconnected mid-flight
        store.ConnectionState = StoreConnectionState.Connected;
        store.LastSynced = DateTime.Now;
        RebuildVisibleGames();

        _notifications.Publish(new AppNotification
        {
            Title = $"{store.Name} library imported",
            Message = imported > 0
                ? $"{imported} games imported from {backend.BackendName}."
                : "Import finished, but the backend reported no games.",
            IconKey = "IconStore"
        });
    }

    private async Task<int> ImportRealGamesAsync(GameStore store, IStoreBackend backend)
    {
        var backendGames = await backend.GetGamesAsync();

        // Real data replaces any demo entitlements for this store.
        _allGames.RemoveAll(g => g.StoreId == store.Id);

        foreach (var game in backendGames)
        {
            var (colorA, colorB) = PaletteFor(game.Title);
            _allGames.Add(new StoreGame
            {
                Id = $"{store.Id}:{game.Id}",
                Title = game.Title,
                StoreId = store.Id,
                StoreName = store.Name,
                ReleaseYear = 0,
                Developer = game.Developer ?? "Unknown",
                Genres = Array.Empty<string>(),
                Description = $"Imported from {backend.BackendName}.",
                SizeMb = game.SizeMb,
                ColorA = colorA,
                ColorB = colorB,
                IsReal = true,
                BackendGameId = game.Id,
                InstallPath = game.InstallPath,
                LaunchTarget = game.LaunchTarget,
                InstallState = game.Installed ? InstallState.Installed : InstallState.NotInstalled,
                LastPlayed = game.LastPlayed,
            });
        }
        return backendGames.Count;
    }

    private static (string A, string B) PaletteFor(string title)
    {
        var hash = 0;
        foreach (var c in title)
            hash = (hash * 31 + c) & 0x7FFFFFFF;
        return ImportPalette[hash % ImportPalette.Length];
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
        // Only an idle, connected store can start a sync.
        if (store.ConnectionState != StoreConnectionState.Connected)
            return;
        store.ConnectionState = StoreConnectionState.Syncing;

        var message = "Your entitlements are up to date.";
        if (store.HasRealBackend && _backends.TryGetValue(store.Id, out var backend))
        {
            var imported = await ImportRealGamesAsync(store, backend);
            message = $"{imported} games re-imported from {backend.BackendName}.";
        }
        else
        {
            await Task.Delay(1100);
        }

        if (store.ConnectionState != StoreConnectionState.Syncing)
        {
            // The user disconnected while the sync was in flight: stay
            // disconnected instead of stomping the state back to Connected.
            RebuildVisibleGames();
            return;
        }

        store.ConnectionState = StoreConnectionState.Connected;
        store.LastSynced = DateTime.Now;
        RebuildVisibleGames();
        _notifications.Publish(new AppNotification
        {
            Title = store.HasRealBackend
                ? $"{store.Name} library re-imported"
                : $"{store.Name} synced (demo)",
            Message = message,
            IconKey = "IconStore"
        });
    }

    public async Task<string?> LaunchRealAsync(StoreGame game)
    {
        if (!game.IsReal || game.BackendGameId == null ||
            !_backends.TryGetValue(game.StoreId, out var backend))
            return "This game has no real backend attached.";

        var result = await backend.LaunchAsync(new BackendGame
        {
            Id = game.BackendGameId,
            Title = game.Title,
            LaunchTarget = game.LaunchTarget ?? game.BackendGameId,
            InstallPath = game.InstallPath
        });

        if (result.Success)
        {
            MarkLaunched(game);
            _notifications.Publish(new AppNotification
            {
                Title = "Launching",
                Message = result.Message,
                IconKey = "IconPlay"
            });
            return null;
        }
        return result.Message;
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
