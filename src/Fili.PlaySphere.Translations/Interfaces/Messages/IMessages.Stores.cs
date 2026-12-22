namespace Fili.PlaySphere.Translations.Interfaces;

public partial interface IMessages
{
    string Stores_AmazonDescription { get; }
    /// <summary>Takes {0}: the error message the backend gave.</summary>
    string Stores_BackendProbeFailed { get; }
    /// <summary>Takes {0}: the store's game count; {1}: how many of them are installed.</summary>
    string Stores_Counts_Many { get; }
    /// <summary>Takes {0}: the store's game count (1); {1}: how many of them are installed.</summary>
    string Stores_Counts_One { get; }
    string Stores_EpicDescription { get; }
    string Stores_EpicOfflineImportHint { get; }
    string Stores_GogDescription { get; }
    string Stores_GogOfflineImportHint { get; }
    string Stores_HowLinkingWorksBody { get; }
    string Stores_HowStoreLinkingWorks { get; }
    /// <summary>Takes {0}: the backend's name, such as legendary.</summary>
    string Stores_ImportedFrom { get; }
    string Stores_Intro { get; }
    string Stores_Linked { get; }
    string Stores_LocalAccount { get; }
    string Stores_LocalInstalls { get; }
    string Stores_NoBackendImplemented { get; }
    string Stores_NoGamesYet { get; }
    string Stores_NoRealBackendAttached { get; }
    string Stores_SteamDescription { get; }
    string Stores_StoreGames { get; }
    string Stores_UnknownDeveloper { get; }
}
