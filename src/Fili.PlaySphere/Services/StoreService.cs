using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading.Tasks;
using Avalonia.Threading;
using Fili.PlaySphere.Content;
using Fili.PlaySphere.Models;
using Fili.PlaySphere.Stores;
using Fili.PlaySphere.Translations;

namespace Fili.PlaySphere.Services;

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

    /// <summary>The store's OAuth authenticator, when it supports in-app sign-in.</summary>
    Stores.IStoreAuthenticator? GetAuthenticator(string storeId);

    /// <summary>
    /// Refresh a store's state. With <paramref name="includeAccountLibrary"/>
    /// false nothing touches the network, the stored session or the connection
    /// state — only on-disk games are re-scanned.
    /// </summary>
    Task RefreshStoreAsync(GameStore store, bool includeAccountLibrary = true);

    /// <summary>Sign out of a store's OAuth session (keeps offline folders).</summary>
    Task SignOutAsync(GameStore store);

    /// <summary>Folders scanned for offline installs, when the backend supports them.</summary>
    IReadOnlyList<string> GetOfflineFolders(string storeId);

    Task AddOfflineFolderAsync(GameStore store, string folder);
    Task RemoveOfflineFolderAsync(GameStore store, string folder);

    /// <summary>Re-scan the configured offline folders (no connection required).</summary>
    Task RescanOfflineFoldersAsync(GameStore store);

    /// <summary>Finish sign-in bookkeeping after the OAuth dialog succeeds.</summary>
    Task CompleteSignInAsync(GameStore store);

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

    private readonly AppConfig? _config;
    private readonly Localizer _localizer;
    private readonly PlayTimeStore _playTime;
    private readonly GameProcessWatcher _watcher;

    /// <summary>Makes the play-time record of a service given none; the tests replace it, to stay out of app-data.</summary>
    internal static Func<PlayTimeStore> CreatePlayTime { get; set; } = () => new PlayTimeStore();

    /// <summary>Makes the watcher that times a launched game; the tests replace it with a fake process list.</summary>
    internal static Func<GameProcessWatcher> CreateWatcher { get; set; } = () => new GameProcessWatcher();

    public StoreService(
        INotificationService notifications,
        Localizer localizer,
        ILibraryContentSource? content,
        IEnumerable<IStoreBackend>? backends = null,
        AppConfig? config = null,
        PlayTimeStore? playTime = null,
        GameProcessWatcher? watcher = null)
    {
        _notifications = notifications;
        _localizer = localizer;
        _config = config;
        _backends = (backends ?? CreateBackends(config)).ToDictionary(b => b.StoreId);
        _playTime = playTime ?? CreatePlayTime();
        _watcher = watcher ?? CreateWatcher();

        // A store's description and folder hint are fixed when it is made; a screen showing them
        // reads DescriptionFor/OfflineImportHintFor, so it follows a language change.
        var t = T;
        Stores = new ObservableCollection<GameStore>
        {
            new()
            {
                Id = "steam", Name = "Steam", Backend = "steam-client",
                Description = t.Stores_SteamDescription,
                ColorA = "#66C0F4", ColorB = "#1B2838",
            },
            new()
            {
                Id = "epic", Name = "Epic Games Store", Backend = "legendary",
                Description = t.Stores_EpicDescription,
                ColorA = "#8A8A96", ColorB = "#18181C",
                OfflineImportHint = t.Stores_EpicOfflineImportHint,
            },
            new()
            {
                Id = "gog", Name = "GOG.com", Backend = "gogdl", DrmFree = true,
                Description = t.Stores_GogDescription,
                ColorA = "#B44AB8", ColorB = "#2B1030",
                OfflineImportHint = t.Stores_GogOfflineImportHint,
            },
            new()
            {
                Id = "amazon", Name = "Amazon Games", Backend = "nile",
                Description = t.Stores_AmazonDescription,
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

        // Advertise capabilities immediately so folder import is offered before
        // any async probe finishes (and even if probing finds nothing).
        foreach (var store in Stores)
        {
            if (!_backends.TryGetValue(store.Id, out var backend))
                continue;
            store.SupportsSignIn = backend is ISupportsSignIn;
            store.SupportsOfflineFolders = backend is ISupportsOfflineFolders;
            store.IsSignedIn = (backend as ISupportsSignIn)?.Authenticator.HasStoredSession ?? false;
        }

        Games = new ObservableCollection<StoreGame>();
        RebuildVisibleGames();

        _installTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(600) };
        _installTimer.Tick += (_, _) => TickInstalls();
    }

    public ObservableCollection<GameStore> Stores { get; }
    public ObservableCollection<StoreGame> Games { get; }

    /// <summary>The UI language, read when a message is written.</summary>
    private ITranslations T => _localizer.Current;

    /// <summary>A canonical store's description in <paramref name="language"/>; another store's own.</summary>
    public static string DescriptionFor(GameStore store, ITranslations language) => store.Id switch
    {
        "steam" => language.Stores_SteamDescription,
        "epic" => language.Stores_EpicDescription,
        "gog" => language.Stores_GogDescription,
        "amazon" => language.Stores_AmazonDescription,
        _ => store.Description,
    };

    /// <summary>What importing a folder does for a store, in <paramref name="language"/> where the store has its own hint.</summary>
    public static string OfflineImportHintFor(GameStore store, ITranslations language) => store.Id switch
    {
        "epic" => language.Stores_EpicOfflineImportHint,
        "gog" => language.Stores_GogOfflineImportHint,
        _ => store.OfflineImportHint,
    };

    public GameStore? GetStore(string id) => Stores.FirstOrDefault(s => s.Id == id);

    public IEnumerable<StoreGame> GamesForStore(string storeId) =>
        Games.Where(g => g.StoreId == storeId);

    /// <summary>Makes the backends of a service given none; the tests replace it, to stay off this machine's own games.</summary>
    internal static Func<AppConfig?, IReadOnlyList<IStoreBackend>> CreateBackends { get; set; } = DefaultBackends;

    /// <summary>Backends sharing one token store, seeded with configured offline folders.</summary>
    public static IReadOnlyList<IStoreBackend> DefaultBackends(AppConfig? config)
    {
        var tokens = new TokenStore();
        return new IStoreBackend[]
        {
            new SteamBackend(),
            new LegendaryBackend(
                authenticator: new EpicAuthenticator(tokens),
                offlineFolders: config?.EpicOfflineFolders),
            new GogBackend(
                authenticator: new GogAuthenticator(tokens),
                offlineFolders: config?.GogOfflineFolders),
            new NileBackend(),
        };
    }

    public IStoreAuthenticator? GetAuthenticator(string storeId) =>
        _backends.TryGetValue(storeId, out var backend) && backend is ISupportsSignIn signIn
            ? signIn.Authenticator
            : null;

    public IReadOnlyList<string> GetOfflineFolders(string storeId) =>
        _backends.TryGetValue(storeId, out var backend) && backend is ISupportsOfflineFolders folders
            ? folders.OfflineFolders.ToList()
            : Array.Empty<string>();

    /// <summary>
    /// Add a folder of games. This requires no store connection: the folder is
    /// scanned immediately and its games become playable straight away.
    /// </summary>
    public async Task AddOfflineFolderAsync(GameStore store, string folder)
    {
        if (!_backends.TryGetValue(store.Id, out var backend) ||
            backend is not ISupportsOfflineFolders capable ||
            string.IsNullOrWhiteSpace(folder))
            return;

        if (capable.OfflineFolders.Contains(folder, StringComparer.OrdinalIgnoreCase))
            return;

        capable.OfflineFolders.Add(folder);
        PersistOfflineFolders(store.Id, capable.OfflineFolders);
        // Local scan only — importing a folder must not touch the store account.
        await RefreshStoreAsync(store, includeAccountLibrary: false);

        var count = GamesForStore(store.Id).Count(g => g.IsOffline);
        _notifications.Publish(new AppNotification
        {
            Title = count > 0 ? T.Notifications_FolderImported : T.Notifications_NothingFoundInFolder,
            Message = count > 0
                ? string.Format(T.Notifications_FolderImportedMessage, store.Name, count)
                : string.Format(T.Notifications_NothingFoundInFolderMessage, store.Name),
            IconKey = "IconFolder"
        });
    }

    public async Task RemoveOfflineFolderAsync(GameStore store, string folder)
    {
        if (!_backends.TryGetValue(store.Id, out var backend) ||
            backend is not ISupportsOfflineFolders capable)
            return;

        var existing = capable.OfflineFolders
            .FirstOrDefault(f => string.Equals(f, folder, StringComparison.OrdinalIgnoreCase));
        if (existing == null)
            return;

        capable.OfflineFolders.Remove(existing);
        PersistOfflineFolders(store.Id, capable.OfflineFolders);
        await RefreshStoreAsync(store, includeAccountLibrary: false);
    }

    private void PersistOfflineFolders(string storeId, IEnumerable<string> folders)
    {
        if (_config == null)
            return;
        var target = _config.OfflineFoldersFor(storeId);
        target.Clear();
        target.AddRange(folders);
        _config.Save();
    }

    /// <summary>
    /// Re-probe a store and re-import its games.
    ///
    /// <paramref name="includeAccountLibrary"/> false keeps the whole operation
    /// local: no network, no use of a stored account session, and the store's
    /// connection/sign-in state is left completely alone. Folder imports and
    /// rescans always use that mode — asking to import a folder must never
    /// reach out to a store account.
    /// </summary>
    public async Task RefreshStoreAsync(GameStore store, bool includeAccountLibrary = true)
    {
        if (!_backends.TryGetValue(store.Id, out var backend))
            return;

        var probe = await backend.ProbeAsync();
        store.HasRealBackend = probe.Available;
        store.BackendStatus = probe.Detail;
        store.SupportsSignIn = backend is ISupportsSignIn;
        store.SupportsOfflineFolders = backend is ISupportsOfflineFolders;

        if (!probe.Available)
        {
            _allGames.RemoveAll(g => g.StoreId == store.Id && g.IsReal);
            if (includeAccountLibrary && store.IsConnected)
            {
                store.ConnectionState = StoreConnectionState.Disconnected;
                store.AccountName = null;
            }
            RebuildVisibleGames();
            return;
        }

        await ImportRealGamesAsync(store, backend, includeAccountLibrary);

        if (!includeAccountLibrary)
        {
            // Local-only refresh. For stores without in-app sign-in (Steam,
            // Amazon) reading the local client *is* the whole integration and
            // involves no account, so reflect the successful import. For
            // OAuth-capable stores we deliberately say nothing about the account.
            if (!store.SupportsSignIn)
            {
                store.AccountName = probe.AccountName ?? T.Stores_LocalInstalls;
                store.ConnectionState = StoreConnectionState.Connected;
                store.LastSynced = DateTime.Now;
            }
            RebuildVisibleGames();
            return;
        }

        store.IsSignedIn = (backend as ISupportsSignIn)?.Authenticator.HasStoredSession ?? false;
        store.LastSynced = DateTime.Now;

        if (store.IsSignedIn)
        {
            // A real account session: genuinely connected to the store.
            store.AccountName = probe.AccountName ?? store.AccountName;
            store.ConnectionState = StoreConnectionState.Connected;
        }
        else if (!store.SupportsSignIn)
        {
            // Local-client-only stores (Steam/Amazon): import is the whole story.
            store.AccountName = probe.AccountName ?? T.Stores_LocalInstalls;
            store.ConnectionState = StoreConnectionState.Connected;
        }
        else
        {
            // OAuth-capable store with local games but no session: the games are
            // fully usable, but we must not claim to be connected to the store.
            store.AccountName = null;
            store.ConnectionState = StoreConnectionState.Disconnected;
        }

        RebuildVisibleGames();
    }

    /// <summary>Re-scan configured offline folders. Never touches the network or the account.</summary>
    public Task RescanOfflineFoldersAsync(GameStore store) =>
        RefreshStoreAsync(store, includeAccountLibrary: false);

    public async Task SignOutAsync(GameStore store)
    {
        var authenticator = GetAuthenticator(store.Id);
        authenticator?.SignOut();
        store.IsSignedIn = false;
        await RefreshStoreAsync(store);
        _notifications.Publish(new AppNotification
        {
            Title = string.Format(T.Notifications_SignedOutOf, store.Name),
            Message = T.Notifications_SignedOutMessage,
            IconKey = "IconStore"
        });
    }

    public Task DetectBackendsAsync() => _probeTask ??= ProbeAllBackendsAsync();

    private async Task ProbeAllBackendsAsync()
    {
        foreach (var store in Stores)
        {
            if (!_backends.TryGetValue(store.Id, out var backend))
            {
                store.BackendStatus = T.Stores_NoBackendImplemented;
                continue;
            }

            try
            {
                // Import whatever this machine already has — local installs and
                // offline folders need no connection, sign-in or internet.
                // Reaching out to a signed-in account at launch is opt-in.
                var syncAccount = _config?.AutoSyncStoresOnLaunch == true;
                await RefreshStoreAsync(store, includeAccountLibrary: syncAccount);

                // Reflect a stored session without fetching anything.
                if (!syncAccount && backend is ISupportsSignIn signIn)
                {
                    store.IsSignedIn = signIn.Authenticator.HasStoredSession;
                    if (store.IsSignedIn)
                    {
                        store.AccountName = signIn.Authenticator.AccountName;
                        store.ConnectionState = StoreConnectionState.Connected;
                    }
                }
            }
            catch (Exception ex)
            {
                store.HasRealBackend = false;
                store.BackendStatus = string.Format(T.Stores_BackendProbeFailed, ex.Message);
            }
        }
    }

    /// <summary>Called after a successful OAuth sign-in.</summary>
    public async Task CompleteSignInAsync(GameStore store)
    {
        store.IsSignedIn = GetAuthenticator(store.Id)?.HasStoredSession ?? false;
        await RefreshStoreAsync(store);
        var count = GamesForStore(store.Id).Count();
        _notifications.Publish(new AppNotification
        {
            Title = string.Format(T.Notifications_SignedInTo, store.Name),
            Message = string.Format(T.Notifications_SignedInMessage, count),
            IconKey = "IconStore"
        });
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
            Title = string.Format(T.Notifications_DemoConnected, store.Name),
            Message = count > 0
                ? string.Format(T.Notifications_DemoGamesLoaded, count)
                : T.Notifications_NoDemoGames,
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
                Title = string.Format(T.Notifications_BackendUnavailable, store.Name),
                Message = probe.Detail,
                IconKey = "IconWarning"
            });
            return;
        }

        store.AccountName = probe.AccountName ?? T.Stores_LocalAccount;
        store.ConnectionState = StoreConnectionState.Syncing;
        var imported = await ImportRealGamesAsync(store, backend);
        if (store.ConnectionState != StoreConnectionState.Syncing)
            return; // user disconnected mid-flight
        store.ConnectionState = StoreConnectionState.Connected;
        store.LastSynced = DateTime.Now;
        RebuildVisibleGames();

        _notifications.Publish(new AppNotification
        {
            Title = string.Format(T.Notifications_LibraryImported, store.Name),
            Message = imported > 0
                ? string.Format(T.Notifications_GamesImportedFrom, imported, backend.BackendName)
                : T.Notifications_ImportFoundNoGames,
            IconKey = "IconStore"
        });
    }

    private async Task<int> ImportRealGamesAsync(
        GameStore store, IStoreBackend backend, bool includeAccountLibrary = true)
    {
        var backendGames = await backend.GetGamesAsync(includeAccountLibrary);

        if (includeAccountLibrary)
        {
            // Full refresh: real data replaces any demo entitlements for this store.
            _allGames.RemoveAll(g => g.StoreId == store.Id);
        }
        else
        {
            // Local-only refresh: replace on-disk entries, keep anything that
            // came from the account so a folder scan can't wipe it.
            _allGames.RemoveAll(g => g.StoreId == store.Id && (g.IsLocal || !g.IsReal));
        }

        var playRecords = _playTime.All();
        foreach (var game in backendGames)
        {
            // Don't duplicate an account entry that survived a local-only refresh.
            if (!includeAccountLibrary &&
                _allGames.Any(g => g.StoreId == store.Id && g.BackendGameId == game.Id))
                continue;

            var (colorA, colorB) = PaletteFor(game.Title);
            var played = playRecords.GetValueOrDefault($"{store.Id}:{game.Id}");
            _allGames.Add(new StoreGame
            {
                Id = $"{store.Id}:{game.Id}",
                Title = game.Title,
                StoreId = store.Id,
                StoreName = store.Name,
                ReleaseYear = 0,
                Developer = game.Developer ?? T.Stores_UnknownDeveloper,
                Genres = Array.Empty<string>(),
                Description = string.Format(T.Stores_ImportedFrom, backend.BackendName),
                SizeMb = game.SizeMb,
                ColorA = colorA,
                ColorB = colorB,
                IsReal = true,
                IsOffline = game.IsOffline,
                // On disk here → usable with no store connection.
                IsLocal = game.IsOffline || game.Installed,
                BackendGameId = game.Id,
                InstallPath = game.InstallPath,
                LaunchTarget = game.LaunchTarget,
                LaunchArguments = game.LaunchArguments,
                WorkingDirectory = game.WorkingDirectory,
                CoverImageUrl = game.CoverImageUrl,
                InstallState = game.Installed ? InstallState.Installed : InstallState.NotInstalled,
                // What PlaySphere timed itself; the store's own last-played date when later.
                PlaytimeMinutes = played?.Minutes ?? 0,
                LastPlayed = Latest(game.LastPlayed, played?.LastPlayed),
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
        foreach (var game in _allGames.Where(g => g.StoreId == store.Id && g.IsInstalling))
        {
            game.InstallState = InstallState.NotInstalled;
            game.DownloadProgress = 0;
        }

        // "Remove library" forgets imported entries, but games imported from
        // configured offline folders stay — remove the folder to drop those.
        _allGames.RemoveAll(g => g.StoreId == store.Id && g.IsReal && !g.IsOffline);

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

        var message = T.Notifications_EntitlementsUpToDate;
        if (store.HasRealBackend && _backends.TryGetValue(store.Id, out var backend))
        {
            var imported = await ImportRealGamesAsync(store, backend);
            message = string.Format(T.Notifications_GamesReimportedFrom, imported, backend.BackendName);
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
                ? string.Format(T.Notifications_LibraryReimported, store.Name)
                : string.Format(T.Notifications_DemoSynced, store.Name),
            Message = message,
            IconKey = "IconStore"
        });
    }

    public async Task<string?> LaunchRealAsync(StoreGame game)
    {
        if (!game.IsReal || game.BackendGameId == null ||
            !_backends.TryGetValue(game.StoreId, out var backend))
            return T.Stores_NoRealBackendAttached;

        var result = await backend.LaunchAsync(new BackendGame
        {
            Id = game.BackendGameId,
            Title = game.Title,
            LaunchTarget = game.LaunchTarget ?? game.BackendGameId,
            LaunchArguments = game.LaunchArguments,
            WorkingDirectory = game.WorkingDirectory,
            InstallPath = game.InstallPath
        });

        if (result.Success)
        {
            game.LastPlayed = DateTime.Now;
            _notifications.Publish(new AppNotification
            {
                Title = T.Notifications_Launching,
                Message = result.Message,
                IconKey = "IconPlay"
            });
            if (!string.IsNullOrEmpty(game.InstallPath))
                _ = TimeSessionAsync(game, game.InstallPath);
            return null;
        }
        return result.Message;
    }

    /// <summary>The newest of two dates, either of which may be unknown.</summary>
    private static DateTime? Latest(DateTime? a, DateTime? b) => a is null ? b : b is null ? a : a > b ? a : b;

    /// <summary>
    /// Times a launched game until nothing runs from its folder, adds the session to the play-time
    /// record and shows the result. Runs on in the background; a game that never appears adds nothing.
    /// </summary>
    private async Task TimeSessionAsync(StoreGame game, string installPath)
    {
        try
        {
            if (await _watcher.WaitForSessionAsync(installPath) is not { } session)
                return;
            var record = await Task.Run(() => _playTime.Add(game.Id, session));
            game.PlaytimeMinutes = record.Minutes;
            game.LastPlayed = Latest(game.LastPlayed, record.LastPlayed);
        }
        catch (Exception)
        {
            // Timing is a nicety: a folder that cannot be read never stops the app.
        }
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

    /// <summary>A demo game's simulated launch: a minute and now. Real games are timed (<see cref="TimeSessionAsync"/>).</summary>
    public void MarkLaunched(StoreGame game)
    {
        game.LastPlayed = DateTime.Now;
        game.PlaytimeMinutes += 1;
    }

    public void ToggleFavourite(StoreGame game) => game.IsFavourite = !game.IsFavourite;

    private void RebuildVisibleGames()
    {
        // Games that live on this machine are always available — no store
        // connection, sign-in or internet required. Account-derived and demo
        // entries only appear while their store is connected.
        var connected = Stores.Where(s => s.IsConnected).Select(s => s.Id).ToHashSet();
        Games.Clear();
        foreach (var game in _allGames.Where(g => g.IsLocal || connected.Contains(g.StoreId)))
            Games.Add(game);

        foreach (var store in Stores)
            store.HasLocalGames = _allGames.Any(g => g.StoreId == store.Id && g.IsLocal);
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
                    Title = T.Notifications_InstallComplete,
                    Message = string.Format(T.Notifications_InstallCompleteMessage, game.Title, game.StoreName),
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
