namespace Fili.PlaySphere.Translations.Interfaces;

public partial interface IMessages
{
    /// <summary>Takes {0}: the store account's name.</summary>
    string StoreDetails_Account { get; }
    string StoreDetails_AddFolder { get; }
    string StoreDetails_Backend { get; }
    string StoreDetails_DRMFree { get; }
    string StoreDetails_Games { get; }
    string StoreDetails_Library { get; }
    string StoreDetails_NoResultsMessage { get; }
    string StoreDetails_NoSignInRequired { get; }
    string StoreDetails_OfflineFolder { get; }
    string StoreDetails_OfflineFoldersHelp { get; }
    string StoreDetails_OfflineGameFolders { get; }
    /// <summary>Takes {0}: the number of games imported from folders.</summary>
    string StoreDetails_OfflineGames_Many { get; }
    string StoreDetails_OfflineGames_None { get; }
    /// <summary>Takes {0}: the number of games imported from folders (1).</summary>
    string StoreDetails_OfflineGames_One { get; }
    string StoreDetails_PlayableWithoutSigningIn { get; }
    string StoreDetails_Playtime { get; }
    /// <summary>Takes {0}: the total playtime in whole hours.</summary>
    string StoreDetails_PlaytimeHours { get; }
    string StoreDetails_Real { get; }
    string StoreDetails_RemoveFolder { get; }
    string StoreDetails_Rescan { get; }
    string StoreDetails_RescanOfflineFolders { get; }
    string StoreDetails_SearchThisStore { get; }
    string StoreDetails_SearchThisStoreSGames { get; }
    string StoreDetails_Simulated { get; }
    string StoreDetails_SortThisStoreSGames { get; }
    string StoreDetails_StopScanningThisFolder { get; }
}
