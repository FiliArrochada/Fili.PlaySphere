using System;
using Avalonia.Media;
using CommunityToolkit.Mvvm.ComponentModel;

namespace Fili.PlaySphere.Models;

public partial class Game : ObservableObject
{
    public required string Id { get; init; }
    public required string Title { get; init; }
    public required string ConsoleId { get; init; }
    public required string ConsoleName { get; init; }
    public required int ReleaseYear { get; init; }
    public required string Developer { get; init; }
    public required string Publisher { get; init; }
    public required string[] Genres { get; init; }
    public required string Description { get; init; }
    public required double SizeMb { get; init; }
    public DateTime AddedDate { get; init; }

    // Placeholder-art seeds (original gradients, no external images).
    public required string ColorA { get; init; }
    public required string ColorB { get; init; }

    // Mock technical metadata.
    public string EmulatorCore { get; init; } = "filisphere-core";
    public string Region { get; init; } = "World";
    public string FileFormat { get; init; } = ".fsr";
    public string Compatibility { get; init; } = "Perfect";
    public string ControllerProfile { get; init; } = "Standard Pad";

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(FavouriteLabel))]
    private bool _isFavourite;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsInstalled))]
    [NotifyPropertyChangedFor(nameof(IsNotInstalled))]
    [NotifyPropertyChangedFor(nameof(IsBusy))]
    [NotifyPropertyChangedFor(nameof(StatusText))]
    private InstallState _installState;

    /// <summary>0..100, only meaningful while downloading.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(StatusText))]
    private double _downloadProgress;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(PlaytimeText))]
    private int _playtimeMinutes;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(LastPlayedText))]
    private DateTime? _lastPlayed;

    /// <summary>Personal rating placeholder, 0 (unrated) to 5.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(RatingText))]
    private int _rating;

    public bool IsInstalled => InstallState == InstallState.Installed;
    public bool IsNotInstalled => InstallState == InstallState.NotInstalled;
    public bool IsBusy => InstallState is InstallState.Downloading or InstallState.Queued or InstallState.Paused;

    public string StatusText => InstallState switch
    {
        InstallState.Installed => "Installed",
        InstallState.Downloading => $"Downloading {DownloadProgress:0}%",
        InstallState.Queued => "Queued",
        InstallState.Paused => "Paused",
        InstallState.Failed => "Failed",
        _ => "Not installed"
    };

    public string FavouriteLabel => IsFavourite ? "Remove from favourites" : "Add to favourites";
    public string GenresText => string.Join(" · ", Genres);
    public string SizeText => SizeMb >= 1024 ? $"{SizeMb / 1024:0.0} GB" : $"{SizeMb:0} MB";
    public string RatingText => Rating > 0 ? $"{Rating}/5" : "Not rated";

    public string PlaytimeText => PlaytimeMinutes switch
    {
        <= 0 => "Never played",
        < 60 => $"{PlaytimeMinutes} min played",
        _ => $"{PlaytimeMinutes / 60}h {PlaytimeMinutes % 60}m played"
    };

    public string LastPlayedText => LastPlayed switch
    {
        null => "Never played",
        var d when (DateTime.Now - d.Value).TotalHours < 24 => "Played today",
        var d when (DateTime.Now - d.Value).TotalDays < 2 => "Played yesterday",
        var d when (DateTime.Now - d.Value).TotalDays < 30 => $"Played {(int)(DateTime.Now - d.Value).TotalDays} days ago",
        var d => $"Played {d.Value:MMM yyyy}"
    };

    private IBrush? _coverBrush;
    public IBrush CoverBrush => _coverBrush ??= CoverArt.Gradient(ColorA, ColorB);

    private string? _initials;
    public string Initials => _initials ??= CoverArt.Initials(Title);
}
