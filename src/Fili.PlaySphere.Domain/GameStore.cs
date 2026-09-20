using System;
using Avalonia.Media;
using CommunityToolkit.Mvvm.ComponentModel;

namespace Fili.PlaySphere.Models;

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

    /// <summary>Store-specific explanation of what folder import does here.</summary>
    public string OfflineImportHint { get; init; } =
        "Point at a folder of games. Each subfolder is imported and its executable " +
        "detected automatically. These games launch directly — no store, account or internet.";

    public required string ColorA { get; init; }
    public required string ColorB { get; init; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsConnected))]
    [NotifyPropertyChangedFor(nameof(IsSteadyConnected))]
    [NotifyPropertyChangedFor(nameof(IsDisconnected))]
    [NotifyPropertyChangedFor(nameof(IsBusy))]
    [NotifyPropertyChangedFor(nameof(StatusText))]
    [NotifyPropertyChangedFor(nameof(HasLocalOnlyLibrary))]
    [NotifyPropertyChangedFor(nameof(ShowNotConnectedBadge))]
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
    [NotifyPropertyChangedFor(nameof(ConnectActionShortText))]
    [NotifyPropertyChangedFor(nameof(ConnectActionIcon))]
    [NotifyPropertyChangedFor(nameof(SyncActionShortText))]
    private bool _hasRealBackend;

    /// <summary>True when this store supports real in-app OAuth sign-in.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(StatusText))]
    [NotifyPropertyChangedFor(nameof(ConnectActionText))]
    [NotifyPropertyChangedFor(nameof(ConnectHint))]
    [NotifyPropertyChangedFor(nameof(ConnectActionShortText))]
    [NotifyPropertyChangedFor(nameof(ConnectActionIcon))]
    private bool _supportsSignIn;

    /// <summary>True when an OAuth session for this store is stored.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(StatusText))]
    [NotifyPropertyChangedFor(nameof(ConnectActionText))]
    [NotifyPropertyChangedFor(nameof(SyncActionText))]
    [NotifyPropertyChangedFor(nameof(ConnectHint))]
    [NotifyPropertyChangedFor(nameof(SyncActionShortText))]
    [NotifyPropertyChangedFor(nameof(DisconnectActionIcon))]
    [NotifyPropertyChangedFor(nameof(DisconnectActionText))]
    private bool _isSignedIn;

    /// <summary>True when this store can import games from plain folders.</summary>
    [ObservableProperty]
    private bool _supportsOfflineFolders;

    /// <summary>
    /// True when games for this store exist on this machine (folder imports or
    /// local installs). These are playable with no store connection at all.
    /// </summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(StatusText))]
    [NotifyPropertyChangedFor(nameof(HasLocalOnlyLibrary))]
    [NotifyPropertyChangedFor(nameof(ShowNotConnectedBadge))]
    private bool _hasLocalGames;

    /// <summary>Local games are available but we are not connected to the store.</summary>
    public bool HasLocalOnlyLibrary => HasLocalGames && IsDisconnected;

    /// <summary>Nothing here at all — the only case that shows a plain "not connected" badge.</summary>
    public bool ShowNotConnectedBadge => IsDisconnected && !HasLocalGames;

    /// <summary>Human-readable result of probing the real backend.</summary>
    [ObservableProperty]
    private string _backendStatus = "Checking for a local backend…";

    public bool IsConnected => ConnectionState is StoreConnectionState.Connected or StoreConnectionState.Syncing;

    /// <summary>Connected and idle — the only state that should display a "Connected" badge.</summary>
    public bool IsSteadyConnected => ConnectionState == StoreConnectionState.Connected;

    public bool IsDisconnected => ConnectionState == StoreConnectionState.Disconnected;
    public bool IsBusy => ConnectionState is StoreConnectionState.Connecting or StoreConnectionState.Syncing;

    // "Connected" is only claimed when there is a real store session (OAuth).
    // Local/CLI/folder sources are described as an import; the demo fallback
    // is always labelled as such.
    public string StatusText => ConnectionState switch
    {
        StoreConnectionState.Connected when IsSignedIn => "Signed in",
        StoreConnectionState.Connected when HasRealBackend => "Library imported",
        StoreConnectionState.Connected => "Connected (demo)",
        StoreConnectionState.Connecting when SupportsSignIn => "Signing in…",
        StoreConnectionState.Connecting when HasRealBackend => "Importing…",
        StoreConnectionState.Connecting => "Connecting (demo)…",
        StoreConnectionState.Syncing when IsSignedIn => "Refreshing library…",
        StoreConnectionState.Syncing when HasRealBackend => "Re-importing library…",
        StoreConnectionState.Syncing => "Syncing (demo)…",
        _ when HasLocalGames => "Local games only",
        _ when SupportsSignIn => "Not signed in",
        _ when HasRealBackend => "Not imported",
        _ => "Not connected"
    };

    public string ConnectActionText => (SupportsSignIn, HasRealBackend) switch
    {
        (true, _) => $"Sign in to {Name}",
        (false, true) => "Import library",
        _ => "Connect (demo)"
    };

    public string SyncActionText => IsSignedIn ? "Refresh library" : HasRealBackend ? "Re-import" : "Sync (demo)";
    public string DisconnectActionText => IsSignedIn ? "Sign out" : HasRealBackend ? "Remove library" : "Disconnect";

    // Compact labels + icons for the store cards, where full sentences don't fit.
    public string ConnectActionShortText => (SupportsSignIn, HasRealBackend) switch
    {
        (true, _) => "Sign in",
        (false, true) => "Import",
        _ => "Demo"
    };

    public string ConnectActionIcon => (SupportsSignIn, HasRealBackend) switch
    {
        (true, _) => "IconSignIn",
        (false, true) => "IconImport",
        _ => "IconStore"
    };

    public string SyncActionShortText => IsSignedIn ? "Refresh" : HasRealBackend ? "Re-import" : "Sync";
    public string DisconnectActionIcon => IsSignedIn ? "IconSignOut" : "IconTrash";

    public string ConnectHint => (SupportsSignIn, HasRealBackend) switch
    {
        (true, _) => "Signs in to your real store account in your browser — this app never sees your password.",
        (false, true) => "Imports your games from the local client/CLI on this machine.",
        _ => "No real backend was found for this store, so this only loads fictional demo data — nothing connects to the store."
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
