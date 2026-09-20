namespace Fili.PlaySphere.Models;

/// <summary>Installation lifecycle of a game in the local library.</summary>
public enum InstallState
{
    NotInstalled,
    Queued,
    Downloading,
    Paused,
    Failed,
    Installed
}

public enum DownloadState
{
    Active,
    Queued,
    Paused,
    Completed,
    Failed
}

public enum SaveKind
{
    Manual,
    Auto,
    SaveState
}

public enum SaveSyncState
{
    LocalOnly,
    Synced,
    Syncing,
    Conflict
}

public enum AchievementRarity
{
    Common,
    Uncommon,
    Rare,
    UltraRare
}

/// <summary>Developer-facing override used to preview screen states.</summary>
public enum DevScreenState
{
    Normal,
    Loading,
    Empty,
    Error,
    Offline
}

public enum AppTheme
{
    ArcadeDark,
    HighContrast
}

/// <summary>Account link state of an external game store.</summary>
public enum StoreConnectionState
{
    Disconnected,
    Connecting,
    Connected,
    Syncing
}
