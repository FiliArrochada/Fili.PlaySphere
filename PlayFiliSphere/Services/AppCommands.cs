using CommunityToolkit.Mvvm.Input;
using PlayFiliSphere.Models;
using PlayFiliSphere.ViewModels;
using PlayFiliSphere.ViewModels.Dialogs;

namespace PlayFiliSphere.Services;

/// <summary>
/// App-wide commands exposed statically so item DataTemplates (game cards,
/// download rows, etc.) can bind without fragile ancestor lookups:
/// Command="{x:Static s:AppCommands.OpenGame}" CommandParameter="{Binding}".
/// </summary>
public static class AppCommands
{
    private static AppServices _services = null!;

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
                $"Launching {game.Title}",
                $"The {game.ConsoleName} core “{game.EmulatorCore}” would start now. " +
                "Emulation is not part of this prototype.",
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
                await services.Dialogs.ShowMessageAsync("Can't load ROM", ex.Message, "IconWarning");
            }
            catch (System.Exception ex)
            {
                await services.Dialogs.ShowMessageAsync(
                    "Something went wrong",
                    $"The ROM could not be started: {ex.Message}",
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
                "Cancel download?",
                $"Progress for “{t.Game.Title}” will be discarded.",
                "Cancel download");
            if (confirmed)
                services.Downloads.Cancel(t);
        });
    }
}
