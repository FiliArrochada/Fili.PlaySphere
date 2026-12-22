namespace Fili.PlaySphere.Translations.Interfaces;

public partial interface IMessages
{
    string GameAchievements_EmptyFilterMessage { get; }
    string GameAchievements_GameDetails { get; }
    string GameAchievements_Hidden { get; }
    string GameAchievements_NoAchievements { get; }
    string GameAchievements_NothingInThisFilter { get; }
    string GameAchievements_OpenGameDetails { get; }
    /// <summary>Takes {0}: the unlocked achievement count; {1}: the game's achievement count.</summary>
    string GameAchievements_Summary { get; }
    string GameAchievements_ThisGameDoesnTHaveAchievements { get; }
    /// <summary>Takes {0}: the game title.</summary>
    string GameAchievements_Title { get; }
}
