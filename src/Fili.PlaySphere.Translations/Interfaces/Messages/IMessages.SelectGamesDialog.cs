namespace Fili.PlaySphere.Translations.Interfaces;

public partial interface IMessages
{
    string SelectGamesDialog_AddSelected { get; }
    string SelectGamesDialog_FilterGames { get; }
    string SelectGamesDialog_FilterGamesName { get; }
    string SelectGamesDialog_NoGamesSelected { get; }
    /// <summary>Takes {0}: the number of selected games.</summary>
    string SelectGamesDialog_SelectedCount { get; }
}
