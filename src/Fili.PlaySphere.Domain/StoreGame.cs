using System;
using Avalonia.Media;
using CommunityToolkit.Mvvm.ComponentModel;

namespace Fili.PlaySphere.Models;

/// <summary>A game entitlement owned on an external store.</summary>
public partial class StoreGame : ObservableObject
{
    public required string Id { get; init; }
    public required string Title { get; init; }
    public required string StoreId { get; init; }
    public required string StoreName { get; init; }
    public required int ReleaseYear { get; init; }
    public required string Developer { get; init; }
    public required string[] Genres { get; init; }
    public required string Description { get; init; }
    public required double SizeMb { get; init; }
    public required string ColorA { get; init; }
    public required string ColorB { get; init; }

    /// <summary>Set when this entitlement came from a real backend.</summary>
    public bool IsReal { get; init; }

    /// <summary>Imported from a plain folder on disk rather than the store account.</summary>
    public bool IsOffline { get; init; }

    /// <summary>
    /// The game exists on this machine (folder import or local install), so it
    /// stays usable with no store connection and no account session.
    /// </summary>
    public bool IsLocal { get; init; }
    public string? BackendGameId { get; init; }
    public string? InstallPath { get; init; }

    /// <summary>Backend-specific launch payload (steam appid, legendary app name, exe path…).</summary>
    public string? LaunchTarget { get; init; }

    /// <summary>Command-line arguments for an executable <see cref="LaunchTarget"/>.</summary>
    public string? LaunchArguments { get; init; }

    /// <summary>The folder the executable starts in; its own folder when null.</summary>
    public string? WorkingDirectory { get; init; }

    /// <summary>
    /// Store artwork for this game (http(s) URL or a local file path), the way
    /// Heroic uses art_square/art_cover from store metadata. Null for demo and
    /// folder-imported games, which keep the generated placeholder art.
    /// </summary>
    public string? CoverImageUrl { get; init; }

    /// <summary>Resolved artwork, filled in asynchronously by CoverImageService.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasCoverImage))]
    private IImage? _coverImage;

    public bool HasCoverImage => CoverImage != null;


    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(FavouriteLabel))]
    private bool _isFavourite;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsInstalled))]
    [NotifyPropertyChangedFor(nameof(IsNotInstalled))]
    [NotifyPropertyChangedFor(nameof(IsInstalling))]
    [NotifyPropertyChangedFor(nameof(StatusText))]
    private InstallState _installState;

    /// <summary>0..100 while installing.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(StatusText))]
    private double _downloadProgress;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(PlaytimeText))]
    private int _playtimeMinutes;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(LastPlayedText))]
    private DateTime? _lastPlayed;

    public bool IsInstalled => InstallState == InstallState.Installed;
    public bool IsNotInstalled => InstallState == InstallState.NotInstalled;
    public bool IsInstalling => InstallState is InstallState.Downloading or InstallState.Queued;

    public string StatusText => InstallState switch
    {
        InstallState.Installed => "Installed",
        InstallState.Downloading => $"Installing {DownloadProgress:0}%",
        InstallState.Queued => "Queued",
        InstallState.Paused => "Paused",
        InstallState.Failed => "Failed",
        _ => "Not installed"
    };

    public string FavouriteLabel => IsFavourite ? "Remove from favourites" : "Add to favourites";
    public string GenresText => string.Join(" · ", Genres);
    public string YearText => ReleaseYear > 0 ? ReleaseYear.ToString() : "—";

    public string SizeText => SizeMb switch
    {
        <= 0 => "—",
        >= 1024 => $"{SizeMb / 1024:0.0} GB",
        _ => $"{SizeMb:0} MB"
    };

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
