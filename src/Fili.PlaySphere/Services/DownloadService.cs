using System;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Linq;
using Avalonia.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using Fili.PlaySphere.Models;

namespace Fili.PlaySphere.Services;

/// <summary>
/// Simulated download queue (no network access). Optionally seeded with demo
/// downloads by a content source.
/// </summary>
public partial class DownloadService : ObservableObject, IDownloadService
{
    private const int MaxConcurrent = 2;

    private readonly ILibraryService _library;
    private readonly INotificationService _notifications;
    private readonly Localizer _localizer;
    private readonly DispatcherTimer _timer;
    private readonly Random _random = new();

    /// <param name="localizer">The language notifications are written in; the views' one when omitted.</param>
    public DownloadService(
        ILibraryService library,
        INotificationService notifications,
        System.Collections.Generic.IEnumerable<DownloadTask>? seed = null,
        Localizer? localizer = null)
    {
        _library = library;
        _notifications = notifications;
        _localizer = localizer ?? Localizer.Instance;
        Downloads = new ObservableCollection<DownloadTask>(seed ?? Enumerable.Empty<DownloadTask>());
        foreach (var task in Downloads)
            task.PropertyChanged += OnTaskChanged;

        _timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(600) };
        _timer.Tick += (_, _) => Tick();
        UpdateTimer();
        RaiseSummaryChanged();
    }

    public ObservableCollection<DownloadTask> Downloads { get; }

    public int PendingCount => Downloads.Count(d => d.State is DownloadState.Active or DownloadState.Queued or DownloadState.Paused);

    public double OverallProgress
    {
        get
        {
            var pending = Downloads.Where(d => !d.IsCompleted && !d.IsFailed).ToList();
            if (pending.Count == 0)
                return 0;
            return pending.Average(d => d.ProgressPercent);
        }
    }

    [ObservableProperty]
    private bool _wifiOnly = true;

    public void Enqueue(Game game)
    {
        if (Downloads.Any(d => d.Game.Id == game.Id && !d.IsCompleted && !d.IsFailed))
            return;

        var task = new DownloadTask
        {
            Id = $"d-{Guid.NewGuid():N}",
            Game = game,
            State = DownloadState.Queued
        };
        task.PropertyChanged += OnTaskChanged;
        Downloads.Insert(0, task);
        game.InstallState = InstallState.Queued;
        PromoteQueued();
        UpdateTimer();
        RaiseSummaryChanged();
    }

    public void Pause(DownloadTask task)
    {
        if (!task.CanPause)
            return;
        task.State = DownloadState.Paused;
        task.SpeedMbps = 0;
        task.Game.InstallState = InstallState.Paused;
        PromoteQueued();
        AfterChange();
    }

    public void Resume(DownloadTask task)
    {
        if (!task.CanResume)
            return;
        task.State = ActiveSlotsFree ? DownloadState.Active : DownloadState.Queued;
        task.Game.InstallState = task.State == DownloadState.Active
            ? InstallState.Downloading
            : InstallState.Queued;
        AfterChange();
    }

    public void Cancel(DownloadTask task)
    {
        if (!task.CanCancel)
            return;
        task.PropertyChanged -= OnTaskChanged;
        Downloads.Remove(task);
        task.Game.InstallState = InstallState.NotInstalled;
        task.Game.DownloadProgress = 0;
        PromoteQueued();
        AfterChange();
    }

    public void Retry(DownloadTask task)
    {
        if (!task.IsFailed)
            return;
        task.Error = null;
        task.DownloadedMb = 0;
        task.State = ActiveSlotsFree ? DownloadState.Active : DownloadState.Queued;
        task.Game.InstallState = task.State == DownloadState.Active
            ? InstallState.Downloading
            : InstallState.Queued;
        AfterChange();
    }

    public void PauseAll()
    {
        foreach (var task in Downloads.Where(d => d.CanPause).ToList())
        {
            task.State = DownloadState.Paused;
            task.SpeedMbps = 0;
            task.Game.InstallState = InstallState.Paused;
        }
        AfterChange();
    }

    public void ResumeAll()
    {
        foreach (var task in Downloads.Where(d => d.CanResume).ToList())
        {
            task.State = DownloadState.Queued;
            task.Game.InstallState = InstallState.Queued;
        }
        PromoteQueued();
        AfterChange();
    }

    public void ClearCompleted()
    {
        foreach (var task in Downloads.Where(d => d.IsCompleted).ToList())
        {
            task.PropertyChanged -= OnTaskChanged;
            Downloads.Remove(task);
        }
        RaiseSummaryChanged();
    }

    private bool ActiveSlotsFree => Downloads.Count(d => d.IsActive) < MaxConcurrent;

    private void PromoteQueued()
    {
        foreach (var queued in Downloads.Where(d => d.IsQueued).ToList())
        {
            if (!ActiveSlotsFree)
                break;
            queued.State = DownloadState.Active;
            queued.Game.InstallState = InstallState.Downloading;
        }
    }

    /// <summary>One step of the simulation: every active download moves on. Internal for tests.</summary>
    internal void Tick()
    {
        foreach (var task in Downloads.Where(d => d.IsActive).ToList())
        {
            // Wander the speed a little so the simulation feels alive.
            var targetSpeed = 0.8 + _random.NextDouble() * 2.2;
            task.SpeedMbps = task.SpeedMbps <= 0 ? targetSpeed : task.SpeedMbps * 0.7 + targetSpeed * 0.3;
            task.DownloadedMb = Math.Min(task.TotalMb, task.DownloadedMb + task.SpeedMbps * 0.6);
            task.Game.InstallState = InstallState.Downloading;
            task.Game.DownloadProgress = task.ProgressPercent;

            if (task.DownloadedMb >= task.TotalMb)
            {
                task.State = DownloadState.Completed;
                task.SpeedMbps = 0;
                task.Game.InstallState = InstallState.Installed;
                task.Game.DownloadProgress = 100;
                _notifications.Publish(new AppNotification
                {
                    Title = _localizer.Current.Notifications_DownloadComplete,
                    Message = string.Format(_localizer.Current.Notifications_DownloadCompleteMessage, task.Game.Title),
                    IconKey = "IconDownload"
                });
                PromoteQueued();
            }
        }
        RaiseSummaryChanged();
        UpdateTimer();
    }

    private void UpdateTimer()
    {
        var shouldRun = Downloads.Any(d => d.IsActive);
        if (shouldRun && !_timer.IsEnabled)
            _timer.Start();
        else if (!shouldRun && _timer.IsEnabled)
            _timer.Stop();
    }

    private void AfterChange()
    {
        PromoteQueued();
        UpdateTimer();
        RaiseSummaryChanged();
    }

    private void OnTaskChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName is nameof(DownloadTask.State) or nameof(DownloadTask.DownloadedMb))
            RaiseSummaryChanged();
    }

    private void RaiseSummaryChanged()
    {
        OnPropertyChanged(nameof(PendingCount));
        OnPropertyChanged(nameof(OverallProgress));
    }
}
