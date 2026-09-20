using System;
using CommunityToolkit.Mvvm.ComponentModel;

namespace Fili.PlaySphere.Models;

public partial class DownloadTask : ObservableObject
{
    public required string Id { get; init; }
    public required Game Game { get; init; }
    public double TotalMb => Game.SizeMb;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(StatusText))]
    [NotifyPropertyChangedFor(nameof(IsActive))]
    [NotifyPropertyChangedFor(nameof(IsQueued))]
    [NotifyPropertyChangedFor(nameof(IsPaused))]
    [NotifyPropertyChangedFor(nameof(IsCompleted))]
    [NotifyPropertyChangedFor(nameof(IsFailed))]
    [NotifyPropertyChangedFor(nameof(CanPause))]
    [NotifyPropertyChangedFor(nameof(CanResume))]
    [NotifyPropertyChangedFor(nameof(CanCancel))]
    private DownloadState _state = DownloadState.Queued;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ProgressPercent))]
    [NotifyPropertyChangedFor(nameof(SizeSummary))]
    private double _downloadedMb;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(SpeedText))]
    [NotifyPropertyChangedFor(nameof(EtaText))]
    private double _speedMbps;

    [ObservableProperty]
    private string? _error;

    public double ProgressPercent => TotalMb <= 0 ? 0 : Math.Min(100, 100 * DownloadedMb / TotalMb);

    public bool IsActive => State == DownloadState.Active;
    public bool IsQueued => State == DownloadState.Queued;
    public bool IsPaused => State == DownloadState.Paused;
    public bool IsCompleted => State == DownloadState.Completed;
    public bool IsFailed => State == DownloadState.Failed;

    public bool CanPause => State is DownloadState.Active or DownloadState.Queued;
    public bool CanResume => State == DownloadState.Paused;
    public bool CanCancel => State is DownloadState.Active or DownloadState.Queued or DownloadState.Paused;

    public string StatusText => State switch
    {
        DownloadState.Active => "Downloading",
        DownloadState.Queued => "Queued",
        DownloadState.Paused => "Paused",
        DownloadState.Completed => "Completed",
        DownloadState.Failed => Error ?? "Failed",
        _ => ""
    };

    public string SizeSummary => $"{Format(DownloadedMb)} of {Format(TotalMb)}";

    public string SpeedText => State == DownloadState.Active ? $"{SpeedMbps:0.0} MB/s" : "—";

    public string EtaText
    {
        get
        {
            if (State != DownloadState.Active || SpeedMbps <= 0.01)
                return "—";
            var seconds = (TotalMb - DownloadedMb) / SpeedMbps;
            return seconds switch
            {
                < 60 => $"{seconds:0}s left",
                < 3600 => $"{seconds / 60:0}m left",
                _ => $"{seconds / 3600:0.#}h left"
            };
        }
    }

    public static string Format(double mb) =>
        mb >= 1024 ? $"{mb / 1024:0.0} GB" : $"{mb:0} MB";
}
