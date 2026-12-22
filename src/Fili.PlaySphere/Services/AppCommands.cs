using CommunityToolkit.Mvvm.Input;
using Fili.PlaySphere.Models;
using Fili.PlaySphere.Translations;
using Fili.PlaySphere.ViewModels;
using Fili.PlaySphere.ViewModels.Dialogs;

namespace Fili.PlaySphere.Services;

/// <summary>
/// App-wide commands exposed statically so item DataTemplates (game cards,
/// download rows, etc.) can bind without fragile ancestor lookups:
/// Command="{x:Static s:AppCommands.OpenGame}" CommandParameter="{Binding}".
/// </summary>
public static class AppCommands
{
    private static AppServices _services = null!;

    /// <summary>The UI language, read when a command runs.</summary>
    private static ITranslations T => _services.Localizer.Current;

    public static IRelayCommand<Game> OpenGame { get; private set; } = null!;
    public static IRelayCommand<ConsolePlatform> OpenConsole { get; private set; } = null!;
    public static IRelayCommand<GameCollection> OpenCollection { get; private set; } = null!;
    public static IRelayCommand<Game> OpenGameAchievements { get; private set; } = null!;
    public static IRelayCommand<Game> ToggleFavourite { get; private set; } = null!;
    public static IRelayCommand<ConsolePlatform> ToggleFavouriteConsole { get; private set; } = null!;
    public static IAsyncRelayCommand<Game> PlayGame { get; private set; } = null!;
    public static IAsyncRelayCommand<Game> DownloadGame { get; private set; } = null!;
    public static IRelayCommand<DownloadTask> PauseDownload { get; private set; } = null!;
    public static IRelayCommand<DownloadTask> ResumeDownload { get; private set; } = null!;
    public static IAsyncRelayCommand<DownloadTask> CancelDownload { get; private set; } = null!;
    public static IRelayCommand<DownloadTask> RetryDownload { get; private set; } = null!;

    /// <summary>Pick a ROM file and start a real emulation session.</summary>
    public static IAsyncRelayCommand OpenRom { get; private set; } = null!;

    // ---- stores ----
    public static IRelayCommand<GameStore> OpenStore { get; private set; } = null!;
    public static IAsyncRelayCommand<GameStore> ConnectStore { get; private set; } = null!;
    public static IAsyncRelayCommand<GameStore> DisconnectStore { get; private set; } = null!;
    public static IAsyncRelayCommand<GameStore> AddStoreFolder { get; private set; } = null!;
    public static IAsyncRelayCommand<GameStore> RescanStoreFolders { get; private set; } = null!;
    public static IAsyncRelayCommand<StoreFolderItem> RemoveStoreFolder { get; private set; } = null!;
    public static IAsyncRelayCommand<GameStore> SyncStore { get; private set; } = null!;
    public static IRelayCommand<StoreGame> OpenStoreGame { get; private set; } = null!;
    public static IAsyncRelayCommand<StoreGame> InstallStoreGame { get; private set; } = null!;
    public static IRelayCommand<StoreGame> CancelStoreInstall { get; private set; } = null!;
    public static IAsyncRelayCommand<StoreGame> UninstallStoreGame { get; private set; } = null!;
    public static IAsyncRelayCommand<StoreGame> LaunchStoreGame { get; private set; } = null!;
    public static IRelayCommand<StoreGame> ToggleFavouriteStoreGame { get; private set; } = null!;

    /// <summary>Jump to the global search section.</summary>
    public static IRelayCommand OpenSearch { get; private set; } = null!;

    /// <summary>Jump to a top-level section by its nav title ("Library", "Downloads", …).</summary>
    public static IRelayCommand<string> OpenSection { get; private set; } = null!;

    /// <summary>Called once the shell view model exists (sections live there).</summary>
    public static void AttachShell(MainViewModel shell)
    {
        OpenSearch = new RelayCommand(() => shell.OpenSearchCommand.Execute(null));
        OpenSection = new RelayCommand<string>(title =>
        {
            if (!string.IsNullOrEmpty(title))
                shell.OpenSectionByTitle(title);
        });
    }

    public static void Initialize(AppServices services)
    {
        _services = services;

        OpenGame = new RelayCommand<Game>(game =>
        {
            if (game != null)
                services.Navigation.Push(new GameDetailsViewModel(services, game));
        });

        OpenConsole = new RelayCommand<ConsolePlatform>(console =>
        {
            if (console != null)
                services.Navigation.Push(new ConsoleDetailsViewModel(services, console));
        });

        OpenCollection = new RelayCommand<GameCollection>(collection =>
        {
            if (collection != null)
                services.Navigation.Push(new CollectionDetailsViewModel(services, collection));
        });

        OpenGameAchievements = new RelayCommand<Game>(game =>
        {
            if (game != null)
                services.Navigation.Push(new GameAchievementsViewModel(services, game));
        });

        ToggleFavourite = new RelayCommand<Game>(game =>
        {
            if (game != null)
                services.Library.ToggleFavourite(game);
        });

        ToggleFavouriteConsole = new RelayCommand<ConsolePlatform>(console =>
        {
            if (console != null)
                services.Library.ToggleFavourite(console);
        });

        PlayGame = new AsyncRelayCommand<Game>(async game =>
        {
            if (game == null || !game.IsInstalled)
                return;
            services.Library.MarkPlayed(game);
            await services.Dialogs.ShowMessageAsync(
                string.Format(T.Commands_LaunchingTitle, game.Title),
                string.Format(T.Commands_LaunchingEmulatorMessage, game.ConsoleName, game.EmulatorCore),
                "IconPlay");
        });

        DownloadGame = new AsyncRelayCommand<Game>(async game =>
        {
            if (game == null || game.InstallState != InstallState.NotInstalled)
                return;
            var options = await services.Dialogs.ShowAsync(
                new DownloadOptionsDialogViewModel(game, services.Downloads.WifiOnly));
            if (options != null)
                services.Downloads.Enqueue(game);
        });

        OpenStore = new RelayCommand<GameStore>(store =>
        {
            if (store != null)
                services.Navigation.Push(new StoreDetailsViewModel(services, store));
        });

        ConnectStore = new AsyncRelayCommand<GameStore>(async store =>
        {
            if (store == null)
                return;

            // Stores with OAuth support get a real sign-in flow.
            var authenticator = services.Stores.GetAuthenticator(store.Id);
            if (authenticator != null && !store.IsSignedIn)
            {
                var signedIn = await services.Dialogs.ShowAsync(
                    new StoreSignInDialogViewModel(store, authenticator, services.Localizer));
                if (signedIn)
                    await services.Stores.CompleteSignInAsync(store);
                return;
            }

            await services.Stores.ConnectAsync(store);
        });

        AddStoreFolder = new AsyncRelayCommand<GameStore>(async store =>
        {
            if (store == null)
                return;

            var picked = await services.FilePicker.PickFolderAsync(
                string.Format(T.Files_ChooseStoreFolder, store.Name));

            // Dismissing the picker is not an error — say nothing.
            if (picked.Cancelled)
                return;

            if (!picked.IsUsable)
            {
                await services.Dialogs.ShowMessageAsync(
                    T.Commands_FolderNotUsable,
                    T.Commands_FolderNotUsableMessage,
                    "IconWarning");
                return;
            }

            await services.Stores.AddOfflineFolderAsync(store, picked.Path!);
        });

        RescanStoreFolders = new AsyncRelayCommand<GameStore>(async store =>
        {
            if (store != null)
                await services.Stores.RescanOfflineFoldersAsync(store);
        });

        RemoveStoreFolder = new AsyncRelayCommand<StoreFolderItem>(async item =>
        {
            if (item == null)
                return;
            var confirmed = await services.Dialogs.ConfirmAsync(
                T.Commands_RemoveFolderTitle,
                string.Format(T.Commands_RemoveFolderMessage, item.Path),
                T.Commands_Remove);
            if (confirmed)
                await services.Stores.RemoveOfflineFolderAsync(item.Store, item.Path);
        });

        DisconnectStore = new AsyncRelayCommand<GameStore>(async store =>
        {
            if (store == null || store.IsDisconnected)
                return;
            if (store.IsSignedIn)
            {
                var signOut = await services.Dialogs.ConfirmAsync(
                    string.Format(T.Commands_SignOutTitle, store.Name),
                    T.Commands_SignOutMessage,
                    T.Commands_SignOut);
                if (signOut)
                    await services.Stores.SignOutAsync(store);
                return;
            }

            var confirmed = store.HasRealBackend
                ? await services.Dialogs.ConfirmAsync(
                    string.Format(T.Commands_RemoveLibraryTitle, store.Name),
                    T.Commands_RemoveLibraryMessage,
                    T.Commands_RemoveLibrary)
                : await services.Dialogs.ConfirmAsync(
                    string.Format(T.Commands_DisconnectTitle, store.Name),
                    T.Commands_DisconnectMessage,
                    T.Commands_Disconnect);
            if (confirmed)
                await services.Stores.DisconnectAsync(store);
        });

        SyncStore = new AsyncRelayCommand<GameStore>(async store =>
        {
            if (store != null)
                await services.Stores.SyncAsync(store);
        });

        OpenStoreGame = new RelayCommand<StoreGame>(game =>
        {
            if (game != null)
                services.Navigation.Push(new StoreGameDetailsViewModel(services, game));
        });

        InstallStoreGame = new AsyncRelayCommand<StoreGame>(async game =>
        {
            if (game == null)
                return;
            if (game.IsReal)
            {
                var backend = services.Stores.GetStore(game.StoreId)?.Backend ?? T.Commands_TheStoreBackend;
                await services.Dialogs.ShowMessageAsync(
                    T.Commands_InstallViaBackend,
                    string.Format(T.Commands_InstallViaBackendMessage, backend, game.Title),
                    "IconDownload");
                return;
            }
            services.Stores.Install(game);
        });

        CancelStoreInstall = new RelayCommand<StoreGame>(game =>
        {
            if (game != null)
                services.Stores.CancelInstall(game);
        });

        UninstallStoreGame = new AsyncRelayCommand<StoreGame>(async game =>
        {
            if (game == null || !game.IsInstalled)
                return;
            var confirmed = await services.Dialogs.ConfirmAsync(
                string.Format(T.Commands_UninstallTitle, game.Title),
                string.Format(T.Commands_UninstallMessage, game.SizeText, game.StoreName),
                T.StoreGameDetails_Uninstall);
            if (confirmed)
                services.Stores.Uninstall(game);
        });

        LaunchStoreGame = new AsyncRelayCommand<StoreGame>(async game =>
        {
            if (game == null || !game.IsInstalled)
                return;

            // Real entitlements launch through their backend for real.
            if (game.IsReal)
            {
                var error = await services.Stores.LaunchRealAsync(game);
                if (error != null)
                    await services.Dialogs.ShowMessageAsync(T.Commands_LaunchFailed, error, "IconWarning");
                return;
            }

            services.Stores.MarkLaunched(game);
            var backend = services.Stores.GetStore(game.StoreId)?.Backend ?? T.Commands_StoreBackend;
            await services.Dialogs.ShowMessageAsync(
                string.Format(T.Commands_LaunchingTitle, game.Title),
                string.Format(T.Commands_DemoLaunchMessage, game.StoreName, backend),
                "IconPlay");
        });

        ToggleFavouriteStoreGame = new RelayCommand<StoreGame>(game =>
        {
            if (game != null)
                services.Stores.ToggleFavourite(game);
        });

        OpenRom = new AsyncRelayCommand(async () =>
        {
            try
            {
                var picked = await services.FilePicker.PickRomAsync(services.Emulation.SupportedExtensions);
                if (picked == null)
                    return;

                var core = services.Emulation.CreateCoreForFile(picked.FileName);
                core.LoadRom(picked.Data);

                var battery = BatterySaveStore.Load(picked.FileName);
                if (battery != null)
                    core.SetBatteryRam(battery);

                services.Navigation.Push(new PlayerViewModel(services, core, picked.FileName));
            }
            catch (Emulation.RomLoadException ex)
            {
                await services.Dialogs.ShowMessageAsync(T.Commands_CantLoadRom, ex.Message, "IconWarning");
            }
            catch (System.Exception ex)
            {
                await services.Dialogs.ShowMessageAsync(
                    T.Commands_SomethingWentWrong,
                    string.Format(T.Commands_RomCouldNotStart, ex.Message),
                    "IconWarning");
            }
        });

        PauseDownload = new RelayCommand<DownloadTask>(t => { if (t != null) services.Downloads.Pause(t); });
        ResumeDownload = new RelayCommand<DownloadTask>(t => { if (t != null) services.Downloads.Resume(t); });
        RetryDownload = new RelayCommand<DownloadTask>(t => { if (t != null) services.Downloads.Retry(t); });

        CancelDownload = new AsyncRelayCommand<DownloadTask>(async t =>
        {
            if (t == null)
                return;
            var confirmed = await services.Dialogs.ConfirmAsync(
                T.Commands_CancelDownloadTitle,
                string.Format(T.Commands_CancelDownloadMessage, t.Game.Title),
                T.Commands_CancelDownload);
            if (confirmed)
                services.Downloads.Cancel(t);
        });
    }
}
