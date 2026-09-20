using System.Collections.Generic;
using Fili.PlaySphere.Models;

namespace Fili.PlaySphere.Content;

/// <summary>
/// Supplies the library's initial content. The frontend runs with an empty
/// library when no source is configured; the demo pack
/// (Fili.PlaySphere.DemoContent) provides the fictional sample universe.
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

    /// <summary>Fictional store entitlements, keyed to the canonical store ids.</summary>
    List<StoreGame> CreateStoreGames();

    /// <summary>Stores that start out connected: store id → account display name.</summary>
    Dictionary<string, string> CreateStoreAccounts();
}
