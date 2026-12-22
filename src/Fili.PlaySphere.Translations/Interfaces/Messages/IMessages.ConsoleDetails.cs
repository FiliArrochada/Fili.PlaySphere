namespace Fili.PlaySphere.Translations.Interfaces;

public partial interface IMessages
{
    string ConsoleDetails_AllGames { get; }
    string ConsoleDetails_ControllerNote { get; }
    string ConsoleDetails_Core { get; }
    string ConsoleDetails_CoreVersionSeparator { get; }
    string ConsoleDetails_EmulatorConfiguration { get; }
    string ConsoleDetails_NoMatchMessage { get; }
    /// <summary>Takes {0}: the total playtime in whole hours.</summary>
    string ConsoleDetails_PlaytimeHours { get; }
    string ConsoleDetails_RenderBackend { get; }
    string ConsoleDetails_SearchThisConsole { get; }
    string ConsoleDetails_SearchThisConsoleSGames { get; }
    string ConsoleDetails_SortMostPlayed { get; }
    string ConsoleDetails_SortReleaseYear { get; }
    string ConsoleDetails_SortThisConsoleSGames { get; }
    string ConsoleDetails_SortTitleAZ { get; }
}
