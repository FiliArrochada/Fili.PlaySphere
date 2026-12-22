namespace Fili.PlaySphere.Translations.Interfaces;

public partial interface IMessages
{
    string Library_AllConsoles { get; }
    string Library_AllGenres { get; }
    string Library_AllYears { get; }
    string Library_ClearFilters { get; }
    string Library_ConsoleGames { get; }
    /// <summary>Takes {0}: the decade's first year, such as 1990.</summary>
    string Library_Decade { get; }
    string Library_EmptyMessage { get; }
    string Library_ErrorMessage { get; }
    string Library_FavouritesCollectionDescription { get; }
    string Library_FavouritesOnly { get; }
    string Library_FilterByConsole { get; }
    string Library_FilterByGenre { get; }
    string Library_FilterByReleasePeriod { get; }
    /// <summary>Takes {0}: the number of games shown.</summary>
    string Library_GameCount_Many { get; }
    /// <summary>Takes {0}: the number of games shown (1).</summary>
    string Library_GameCount_One { get; }
    string Library_GameLibrary { get; }
    string Library_GridView { get; }
    string Library_InstalledOnly { get; }
    /// <summary>Takes {0}: the number of installed store games.</summary>
    string Library_InstalledStoreCount_Many { get; }
    /// <summary>Takes {0}: the number of installed store games (1).</summary>
    string Library_InstalledStoreCount_One { get; }
    string Library_ListView { get; }
    string Library_ManageStores { get; }
    string Library_NoResultsMessage { get; }
    string Library_OfflineMessage { get; }
    string Library_RecentlyPlayedCollection { get; }
    string Library_RecentlyPlayedCollectionDescription { get; }
    string Library_RecentlyPlayedOnly { get; }
    string Library_Retry { get; }
    string Library_RetryConnection { get; }
    string Library_SearchYourLibrary { get; }
    string Library_SomethingGlitched { get; }
    string Library_SortGames { get; }
    string Library_SortMostPlayed { get; }
    string Library_SortRecentlyAdded { get; }
    string Library_SortReleaseYear { get; }
    string Library_SortTitleAZ { get; }
    string Library_SortTitleZA { get; }
    string Library_Title { get; }
    string Library_YouReOffline { get; }
    string Library_YourLibraryIsEmpty { get; }
}
