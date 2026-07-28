using System.Collections.Generic;
using PlayFiliSphere.Models;

namespace PlayFiliSphere.Content;

/// <summary>
/// Supplies the library's initial content. The frontend runs with an empty
/// library when no source is configured; the demo pack
/// (PlayFiliSphere.DemoContent) provides the fictional sample universe.
/// </summary>
public interface ILibraryContentSource
{
    string Name { get; }

    List<ConsolePlatform> CreateConsoles();
    List<Game> CreateGames();
    List<GameCollection> CreateCollections(List<Game> games);
    List<Achievement> CreateAchievements();
    List<SaveFile> CreateSaves();
    List<DownloadTask> CreateDownloads(IReadOnlyList<Game> games);
    List<AppNotification> CreateNotifications();
}
