using PlayFiliSphere.Content;
using PlayFiliSphere.DemoContent;

namespace PlayFiliSphere.Services;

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
        ILibraryContentSource? content = Config.LoadDemoContent ? new DemoContentSource() : null;

        Settings = new SettingsService();
        Notifications = new NotificationService(content?.CreateNotifications());
        Library = new LibraryService(content);
        Downloads = new DownloadService(Library, Notifications, content?.CreateDownloads(Library.Games));
        Stores = new StoreService(Notifications, content, backends: null, config: Config);
        Navigation = new NavigationService();
        Dialogs = new DialogService();
        Emulation = new EmulationService();
        FilePicker = new FilePickerService();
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
}
