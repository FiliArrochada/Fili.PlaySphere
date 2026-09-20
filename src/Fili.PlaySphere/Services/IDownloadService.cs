using System.Collections.ObjectModel;
using Fili.PlaySphere.Models;

namespace Fili.PlaySphere.Services;

/// <summary>
/// Simulated download queue. Progress is generated locally with a UI timer;
/// no network access is performed.
/// </summary>
public interface IDownloadService
{
    ObservableCollection<DownloadTask> Downloads { get; }

    /// <summary>Count of active + queued + paused items, for the shell indicator.</summary>
    int PendingCount { get; }

    /// <summary>Overall progress (0–100) across unfinished downloads, for the shell indicator.</summary>
    double OverallProgress { get; }

    bool WifiOnly { get; set; }

    void Enqueue(Game game);
    void Pause(DownloadTask task);
    void Resume(DownloadTask task);
    void Cancel(DownloadTask task);
    void Retry(DownloadTask task);
    void PauseAll();
    void ResumeAll();
    void ClearCompleted();
}
