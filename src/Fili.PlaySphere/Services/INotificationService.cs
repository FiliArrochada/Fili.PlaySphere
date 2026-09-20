using System.Collections.ObjectModel;
using Fili.PlaySphere.Models;

namespace Fili.PlaySphere.Services;

public interface INotificationService
{
    ObservableCollection<AppNotification> Notifications { get; }
    void Publish(AppNotification notification);
    void Clear();
}

public class NotificationService : INotificationService
{
    public NotificationService(System.Collections.Generic.IEnumerable<AppNotification>? seed = null)
    {
        Notifications = new ObservableCollection<AppNotification>(
            seed ?? System.Linq.Enumerable.Empty<AppNotification>());
    }

    public ObservableCollection<AppNotification> Notifications { get; }

    public void Publish(AppNotification notification) =>
        Notifications.Insert(0, notification);

    public void Clear() => Notifications.Clear();
}
