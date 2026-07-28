using System;
using Avalonia.Media;
using CommunityToolkit.Mvvm.ComponentModel;

namespace PlayFiliSphere.Models;

/// <summary>
/// An external game store the launcher integrates with (Heroic-style:
/// Epic, GOG, Amazon — plus Steam). Auth and sync are simulated for now.
/// </summary>
public partial class GameStore : ObservableObject
{
    public required string Id { get; init; }
    public required string Name { get; init; }
    public required string Description { get; init; }

    /// <summary>The CLI/backend that would drive this store (legendary, gogdl, nile, steam-client).</summary>
    public required string Backend { get; init; }

    /// <summary>True when the store's games are DRM-free installs.</summary>
    public bool DrmFree { get; init; }

    public required string ColorA { get; init; }
    public required string ColorB { get; init; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsConnected))]
    [NotifyPropertyChangedFor(nameof(IsDisconnected))]
    [NotifyPropertyChangedFor(nameof(IsBusy))]
    [NotifyPropertyChangedFor(nameof(StatusText))]
    private StoreConnectionState _connectionState = StoreConnectionState.Disconnected;

    [ObservableProperty]
    private string? _accountName;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(LastSyncedText))]
    private DateTime? _lastSynced;

    public bool IsConnected => ConnectionState is StoreConnectionState.Connected or StoreConnectionState.Syncing;
    public bool IsDisconnected => ConnectionState == StoreConnectionState.Disconnected;
    public bool IsBusy => ConnectionState is StoreConnectionState.Connecting or StoreConnectionState.Syncing;

    public string StatusText => ConnectionState switch
    {
        StoreConnectionState.Connected => "Connected",
        StoreConnectionState.Connecting => "Connecting…",
        StoreConnectionState.Syncing => "Syncing library…",
        _ => "Not connected"
    };

    public string LastSyncedText => LastSynced switch
    {
        null => "Never synced",
        var d when (DateTime.Now - d.Value).TotalMinutes < 2 => "Synced just now",
        var d when (DateTime.Now - d.Value).TotalHours < 1 => $"Synced {(int)(DateTime.Now - d.Value).TotalMinutes}m ago",
        var d when (DateTime.Now - d.Value).TotalHours < 24 => $"Synced {(int)(DateTime.Now - d.Value).TotalHours}h ago",
        var d => $"Synced {d.Value:d MMM}"
    };

    private IBrush? _coverBrush;
    public IBrush CoverBrush => _coverBrush ??= CoverArt.Gradient(ColorA, ColorB);

    private string? _initials;
    public string Initials => _initials ??= CoverArt.Initials(Name);
}
