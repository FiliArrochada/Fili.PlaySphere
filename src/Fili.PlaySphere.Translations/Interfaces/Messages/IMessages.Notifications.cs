namespace Fili.PlaySphere.Translations.Interfaces;

public partial interface IMessages
{
    /// <summary>Takes {0}: the store name.</summary>
    string Notifications_BackendUnavailable { get; }
    /// <summary>Takes {0}: the store name.</summary>
    string Notifications_DemoConnected { get; }
    /// <summary>Takes {0}: the number of demo games loaded.</summary>
    string Notifications_DemoGamesLoaded { get; }
    /// <summary>Takes {0}: the store name.</summary>
    string Notifications_DemoSynced { get; }
    string Notifications_DownloadComplete { get; }
    /// <summary>Takes {0}: the game title.</summary>
    string Notifications_DownloadCompleteMessage { get; }
    string Notifications_EntitlementsUpToDate { get; }
    string Notifications_FolderImported { get; }
    /// <summary>Takes {0}: the store name; {1}: the number of games imported from folders.</summary>
    string Notifications_FolderImportedMessage { get; }
    /// <summary>Takes {0}: the number of games imported; {1}: the backend's name, such as legendary.</summary>
    string Notifications_GamesImportedFrom { get; }
    /// <summary>Takes {0}: the number of games re-imported; {1}: the backend's name, such as legendary.</summary>
    string Notifications_GamesReimportedFrom { get; }
    string Notifications_ImportFoundNoGames { get; }
    string Notifications_InstallComplete { get; }
    /// <summary>Takes {0}: the game title; {1}: the store name.</summary>
    string Notifications_InstallCompleteMessage { get; }
    string Notifications_Launching { get; }
    /// <summary>Takes {0}: the store name.</summary>
    string Notifications_LibraryImported { get; }
    /// <summary>Takes {0}: the store name.</summary>
    string Notifications_LibraryReimported { get; }
    string Notifications_NoDemoGames { get; }
    string Notifications_NothingFoundInFolder { get; }
    /// <summary>Takes {0}: the store name.</summary>
    string Notifications_NothingFoundInFolderMessage { get; }
    /// <summary>Takes {0}: the number of games now available.</summary>
    string Notifications_SignedInMessage { get; }
    /// <summary>Takes {0}: the store name.</summary>
    string Notifications_SignedInTo { get; }
    string Notifications_SignedOutMessage { get; }
    /// <summary>Takes {0}: the store name.</summary>
    string Notifications_SignedOutOf { get; }
}
