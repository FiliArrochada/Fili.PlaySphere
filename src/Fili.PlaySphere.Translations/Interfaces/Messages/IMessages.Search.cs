namespace Fili.PlaySphere.Translations.Interfaces;

public partial interface IMessages
{
    string Search_ClearSearch { get; }
    string Search_Games { get; }
    string Search_GamesConsolesCollectionsAndAchievementsType { get; }
    string Search_GlobalSearch { get; }
    string Search_NoResultsMessage { get; }
    string Search_NothingFound { get; }
    string Search_Placeholder { get; }
    string Search_RecentSearches { get; }
    /// <summary>Takes {0}: the number of results.</summary>
    string Search_ResultCount_Many { get; }
    string Search_ResultCount_One { get; }
    string Search_SearchTheWholeSphere { get; }
    string Search_StoreGames { get; }
    string Search_TrySearchingFor { get; }
}
