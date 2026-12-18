using Fili.PlaySphere.Content;
using Fili.PlaySphere.DemoContent;
using Fili.PlaySphere.Services.Gamepad;

namespace Fili.PlaySphere.Services;

/// <summary>
/// Composition root. The project deliberately avoids a DI container package;
/// services are singletons wired here and handed to view models by constructor.
/// Optional content (the fictional demo universe) loads based on config.json.
/// </summary>
public class AppServices
{
    public AppServices()
    {
        Config = AppConfig.Load();
        // The demo universe is test data: it loads only in Debug_DataTest builds
        // (where LoadDemoContent can still switch it off). Debug and Release start
        // empty and show real content only — stores, offline folders and ROMs.
        ILibraryContentSource? content = AppConfig.IsDataTest && Config.LoadDemoContent
            ? new DemoContentSource()
            : null;

        Settings = new SettingsService();
        Notifications = new NotificationService(content?.CreateNotifications());
        Library = new LibraryService(content);
        Downloads = new DownloadService(Library, Notifications, content?.CreateDownloads(Library.Games));
        Stores = new StoreService(Notifications, content, backends: null, config: Config);
        Navigation = new NavigationService();
        Dialogs = new DialogService();
        Emulation = new EmulationService();
        FilePicker = new FilePickerService();
        // A head that reads controllers (Desktop) supplies the service; elsewhere there is none.
        GamepadNavigator = new GamepadNavigator(GamepadInput.Factory?.Invoke() ?? new NullGamepadService());

        // Store artwork resolves in the background; games show generated art until it lands.
        CoverImages = new CoverImageService(Config);
        CoverImages.Watch(Stores.Games);

        // Local store detection + import at startup, so the library can list installed
        // games without visiting Stores first. Idempotent, offline-only: account
        // libraries are still gated on AppConfig.AutoSyncStoresOnLaunch.
        _ = Stores.DetectBackendsAsync();
    }

    public AppConfig Config { get; }
    public ISettingsService Settings { get; }
    public INotificationService Notifications { get; }
    public ILibraryService Library { get; }
    public IDownloadService Downloads { get; }
    public IStoreService Stores { get; }
    public INavigationService Navigation { get; }
    public IDialogService Dialogs { get; }
    public IEmulationService Emulation { get; }
    public FilePickerService FilePicker { get; }
    public CoverImageService CoverImages { get; }
    public GamepadNavigator GamepadNavigator { get; }
}
