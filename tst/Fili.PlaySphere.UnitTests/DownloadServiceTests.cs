using Fili.PlaySphere.Models;
using Fili.PlaySphere.Services;
using Xunit;

namespace Fili.PlaySphere.UnitTests;

/// <summary>The simulated download queue: two at a time, the rest waiting their turn.</summary>
public class DownloadServiceTests
{
    private static Game G(string id, double sizeMb = 1000) => new()
    {
        Id = id, Title = id, ConsoleId = "gb", ConsoleName = "Game Boy", ReleaseYear = 1990, Developer = "",
        Publisher = "", Genres = Array.Empty<string>(), Description = "", SizeMb = sizeMb,
        ColorA = "#000000", ColorB = "#FFFFFF",
    };

    private static (DownloadService Service, NotificationService Notifications) Create()
    {
        var notifications = new NotificationService();
        return (new DownloadService(new LibraryService(null), notifications), notifications);
    }

    private static DownloadTask TaskFor(DownloadService service, Game game) =>
        service.Downloads.Single(d => d.Game == game);

    [Fact]
    public Task TwoDownloadsRunAndTheThirdWaits() => UiThread.RunAsync(() =>
    {
        var (service, _) = Create();
        var (a, b, c) = (G("a"), G("b"), G("c"));

        service.Enqueue(a);
        service.Enqueue(b);
        service.Enqueue(c);

        Assert.Equal(DownloadState.Active, TaskFor(service, a).State);
        Assert.Equal(DownloadState.Active, TaskFor(service, b).State);
        Assert.Equal(DownloadState.Queued, TaskFor(service, c).State);
        Assert.Equal(InstallState.Queued, c.InstallState);
        Assert.Equal(3, service.PendingCount);
    });

    [Fact]
    public Task EnqueuingAGameAlreadyDownloadingAddsNothing() => UiThread.RunAsync(() =>
    {
        var (service, _) = Create();
        var a = G("a");
        service.Enqueue(a);
        service.Enqueue(a);
        Assert.Single(service.Downloads);
    });

    [Fact]
    public Task PausingFreesASlotForTheNextAndResumingWaitsForOne() => UiThread.RunAsync(() =>
    {
        var (service, _) = Create();
        var (a, b, c) = (G("a"), G("b"), G("c"));
        service.Enqueue(a);
        service.Enqueue(b);
        service.Enqueue(c);

        service.Pause(TaskFor(service, a));
        Assert.Equal(DownloadState.Paused, TaskFor(service, a).State);
        Assert.Equal(InstallState.Paused, a.InstallState);
        Assert.Equal(DownloadState.Active, TaskFor(service, c).State);

        service.Resume(TaskFor(service, a));
        Assert.Equal(DownloadState.Queued, TaskFor(service, a).State);
    });

    [Fact]
    public Task CancellingRemovesTheDownloadAndResetsTheGame() => UiThread.RunAsync(() =>
    {
        var (service, _) = Create();
        var (a, b) = (G("a"), G("b"));
        service.Enqueue(a);
        service.Enqueue(b);
        service.Tick();

        service.Cancel(TaskFor(service, a));

        Assert.DoesNotContain(service.Downloads, d => d.Game == a);
        Assert.Equal(InstallState.NotInstalled, a.InstallState);
        Assert.Equal(0, a.DownloadProgress);
    });

    [Fact]
    public Task AFinishedDownloadInstallsTheGameNotifiesAndStartsTheNext() => UiThread.RunAsync(() =>
    {
        var (service, notifications) = Create();
        var (tiny, big, next) = (G("tiny", sizeMb: 0.01), G("big"), G("next"));
        service.Enqueue(tiny);
        service.Enqueue(big);
        service.Enqueue(next);

        service.Tick();

        Assert.Equal(DownloadState.Completed, TaskFor(service, tiny).State);
        Assert.Equal(InstallState.Installed, tiny.InstallState);
        Assert.Equal(100, tiny.DownloadProgress);
        Assert.Contains("tiny", Assert.Single(notifications.Notifications).Message);
        Assert.Equal(DownloadState.Active, TaskFor(service, next).State);
        Assert.True(TaskFor(service, big).DownloadedMb > 0);

        service.ClearCompleted();
        Assert.DoesNotContain(service.Downloads, d => d.Game == tiny);
        Assert.Equal(2, service.PendingCount);
    });
}
