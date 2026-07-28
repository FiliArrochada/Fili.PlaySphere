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
    [NotifyPropertyChangedFor(nameof(IsSteadyConnected))]
    [NotifyPropertyChangedFor(nameof(IsDisconnected))]
    [NotifyPropertyChangedFor(nameof(IsBusy))]
    [NotifyPropertyChangedFor(nameof(StatusText))]
    private StoreConnectionState _connectionState = StoreConnectionState.Disconnected;

    [ObservableProperty]
    private string? _accountName;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(LastSyncedText))]
    private DateTime? _lastSynced;

    /// <summary>True when a real backend (local client / CLI) was detected for this store.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(StatusText))]
    [NotifyPropertyChangedFor(nameof(ConnectActionText))]
    [NotifyPropertyChangedFor(nameof(SyncActionText))]
    [NotifyPropertyChangedFor(nameof(DisconnectActionText))]
    [NotifyPropertyChangedFor(nameof(ConnectHint))]
    private bool _hasRealBackend;

    /// <summary>Human-readable result of probing the real backend.</summary>
    [ObservableProperty]
    private string _backendStatus = "Checking for a local backend…";

    public bool IsConnected => ConnectionState is StoreConnectionState.Connected or StoreConnectionState.Syncing;

    /// <summary>Connected and idle — the only state that should display a "Connected" badge.</summary>
    public bool IsSteadyConnected => ConnectionState == StoreConnectionState.Connected;

    public bool IsDisconnected => ConnectionState == StoreConnectionState.Disconnected;
    public bool IsBusy => ConnectionState is StoreConnectionState.Connecting or StoreConnectionState.Syncing;

    // "Connect" is reserved for a genuine store connection. Real backends
    // IMPORT from the local client/CLI; the fallback is explicitly demo-only.
    public string StatusText => ConnectionState switch
    {
        StoreConnectionState.Connected => HasRealBackend ? "Library imported" : "Connected (demo)",
        StoreConnectionState.Connecting => HasRealBackend ? "Importing…" : "Connecting (demo)…",
        StoreConnectionState.Syncing => HasRealBackend ? "Re-importing library…" : "Syncing (demo)…",
        _ => HasRealBackend ? "Not imported" : "Not connected"
    };

    public string ConnectActionText => HasRealBackend ? "Import library" : "Connect (demo)";
    public string SyncActionText => HasRealBackend ? "Re-import" : "Sync (demo)";
    public string DisconnectActionText => HasRealBackend ? "Remove library" : "Disconnect";

    public string ConnectHint => HasRealBackend
        ? "Imports your games from the local client/CLI on this machine. No store sign-in happens inside this app."
        : "No real backend was found for this store, so this only loads fictional demo data — nothing connects to the store.";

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
