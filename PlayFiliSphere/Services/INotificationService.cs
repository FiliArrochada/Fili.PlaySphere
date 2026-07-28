using System.Collections.ObjectModel;
using PlayFiliSphere.Models;

namespace PlayFiliSphere.Services;

public interface INotificationService
{
    ObservableCollection<AppNotification> Notifications { get; }
    void Publish(AppNotification notification);
    void Clear();
}

public class NotificationService : INotificationService
{
    public NotificationService()
    {
        Notifications = new ObservableCollection<AppNotification>(MockData.CreateNotifications());
    }

    public ObservableCollection<AppNotification> Notifications { get; }

    public void Publish(AppNotification notification) =>
        Notifications.Insert(0, notification);

    public void Clear() => Notifications.Clear();
}
