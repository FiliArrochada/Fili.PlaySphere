namespace Fili.PlaySphere.Translations.Interfaces;

public partial interface IMessages
{
    /// <summary>Takes {0}: the app name and version.</summary>
    string Settings_AboutText { get; }
    string Settings_Accessibility { get; }
    string Settings_AddFolder { get; }
    string Settings_AddLibraryFolder { get; }
    string Settings_AddLibraryFolderMessage { get; }
    string Settings_Appearance { get; }
    string Settings_ApplicationTheme { get; }
    string Settings_AutoSyncSaves { get; }
    string Settings_AutoSyncSavesHelp { get; }
    string Settings_AutoSyncStoreLibraries { get; }
    string Settings_CheckForUpdates { get; }
    string Settings_CloudSync { get; }
    string Settings_CloudSyncMessage { get; }
    string Settings_Configure { get; }
    string Settings_ContactStoreAccountsHelp { get; }
    string Settings_ContactStoreAccountsOnLaunch { get; }
    /// <summary>Takes {0}: the controller profile's name.</summary>
    string Settings_ControllerMappingMessage { get; }
    string Settings_Controllers { get; }
    string Settings_ControllersSubtitle { get; }
    string Settings_CoreUpdatesMessage { get; }
    string Settings_DemoContent { get; }
    string Settings_DevStateEmpty { get; }
    string Settings_DevStateError { get; }
    string Settings_DevStateLoading { get; }
    string Settings_DevStateNormal { get; }
    string Settings_DevStateOffline { get; }
    string Settings_Developer { get; }
    string Settings_DeveloperScreenState { get; }
    string Settings_DeveloperScreenStateHelp { get; }
    string Settings_DeveloperSubtitle { get; }
    string Settings_DownloadStoreArtwork { get; }
    string Settings_DownloadStoreArtworkHelp { get; }
    string Settings_EmulatorCores { get; }
    string Settings_HighContrastHelp { get; }
    string Settings_HighContrastTheme { get; }
    string Settings_HintAtHiddenAchievements { get; }
    string Settings_HintAtHiddenAchievementsHelp { get; }
    string Settings_InterfaceLanguage { get; }
    string Settings_Language { get; }
    string Settings_LibraryFolders { get; }
    string Settings_LibraryScreenState { get; }
    string Settings_LoadDemoContent { get; }
    string Settings_LoadDemoContentHelp { get; }
    string Settings_ManageAccounts { get; }
    string Settings_ReduceMotion { get; }
    string Settings_ReduceMotionAccessibility { get; }
    string Settings_ReduceMotionHelp { get; }
    string Settings_ReduceMotionShortHelp { get; }
    string Settings_SavesAndSync { get; }
    string Settings_Settings { get; }
    string Settings_Streaming { get; }
    string Settings_StreamingHelp { get; }
    string Settings_StreamingSubtitle { get; }
    /// <summary>Takes {0}: what went wrong, as the system words it.</summary>
    string Settings_SunshineFailed { get; }
    string Settings_SunshineLoginHelp { get; }
    string Settings_SunshineLoginNotKeptHelp { get; }
    string Settings_SunshineLoginRefused { get; }
    string Settings_SunshineNoGames { get; }
    string Settings_SunshinePassword { get; }
    string Settings_SunshineRemove { get; }
    string Settings_SunshineSync { get; }
    /// <summary>Takes {0}: games added, {1}: updated, {2}: removed.</summary>
    string Settings_SunshineSynced { get; }
    string Settings_SunshineUsername { get; }
    string Settings_SunshineWorking { get; }
    string Settings_SyncNow { get; }
    string Settings_SystemLanguage { get; }
    string Settings_Theme { get; }
    string Settings_ThemeAccessibility { get; }
    string Settings_ThemeArcadeDark { get; }
    string Settings_ThemeHelp { get; }
    string Settings_ThemeHighContrast { get; }
    string Settings_WiFiOnlyHelp { get; }
}
