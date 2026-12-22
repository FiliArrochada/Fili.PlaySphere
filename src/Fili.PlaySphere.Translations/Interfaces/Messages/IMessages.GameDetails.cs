namespace Fili.PlaySphere.Translations.Interfaces;

public partial interface IMessages
{
    /// <summary>Takes {0}: the unlocked achievement count; {1}: the game's achievement count.</summary>
    string GameDetails_AchievementSummary { get; }
    string GameDetails_Compatibility { get; }
    string GameDetails_DownloadGame { get; }
    string GameDetails_FileFormat { get; }
    string GameDetails_LastPlayed { get; }
    string GameDetails_Manage { get; }
    string GameDetails_NoAchievementsForThisGame { get; }
    string GameDetails_NoSaveFilesYet { get; }
    string GameDetails_PlaceholderArtwork { get; }
    string GameDetails_PlayGame { get; }
    string GameDetails_Rate1Of5 { get; }
    string GameDetails_Rate2Of5 { get; }
    string GameDetails_Rate3Of5 { get; }
    string GameDetails_Rate4Of5 { get; }
    string GameDetails_Rate5Of5 { get; }
    /// <summary>Takes {0}: the number of save files (more than one).</summary>
    string GameDetails_SaveCount_Many { get; }
    string GameDetails_SaveCount_None { get; }
    /// <summary>Takes {0}: the number of save files (one).</summary>
    string GameDetails_SaveCount_One { get; }
    string GameDetails_ScreenshotBossFight { get; }
    string GameDetails_ScreenshotGameplay { get; }
    string GameDetails_ScreenshotSecretArea { get; }
    string GameDetails_ScreenshotTitleScreen { get; }
    string GameDetails_Size { get; }
    string GameDetails_ThisGameHasNoAchievements { get; }
    string GameDetails_ViewAll { get; }
    string GameDetails_YouMightAlsoLike { get; }
    string GameDetails_YourRating { get; }
}
