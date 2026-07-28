namespace PlayFiliSphere.Services;

/// <summary>
/// Composition root. The project deliberately avoids a DI container package;
/// services are singletons wired here and handed to view models by constructor.
/// </summary>
public class AppServices
{
    public AppServices()
    {
        Settings = new SettingsService();
        Notifications = new NotificationService();
        Library = new MockLibraryService();
        Downloads = new MockDownloadService(Library, Notifications);
        Navigation = new NavigationService();
        Dialogs = new DialogService();
    }

    public ISettingsService Settings { get; }
    public INotificationService Notifications { get; }
    public ILibraryService Library { get; }
    public IDownloadService Downloads { get; }
    public INavigationService Navigation { get; }
    public IDialogService Dialogs { get; }
}
