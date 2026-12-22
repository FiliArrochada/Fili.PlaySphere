namespace Fili.PlaySphere.Translations.Interfaces;

public partial interface IMessages
{
    string Achievements_AllAchievements { get; }
    string Achievements_ByConsole { get; }
    string Achievements_ByGame { get; }
    string Achievements_NoAchievementsMatch { get; }
    string Achievements_NoMatchMessage { get; }
    string Achievements_OverallCompletion { get; }
    /// <summary>Takes {0}: the overall completion percentage, a number from 0 to 100.</summary>
    string Achievements_OverallPercent { get; }
    string Achievements_RareAchievements { get; }
    string Achievements_RareUnlocksSuffix { get; }
    string Achievements_RecentlyUnlocked { get; }
    string Achievements_SearchAchievements { get; }
    string Achievements_SearchAchievementsOrGames { get; }
    /// <summary>Takes {0}: the unlocked achievement count; {1}: the total achievement count.</summary>
    string Achievements_UnlockedOfTotal { get; }
    string Achievements_UnlockedSuffix { get; }
}
