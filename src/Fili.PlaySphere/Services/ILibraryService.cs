using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Threading.Tasks;
using Fili.PlaySphere.Models;

namespace Fili.PlaySphere.Services;

/// <summary>
/// Read/query surface over the game universe. Backed by in-memory mock data;
/// designed so a real backend can replace it later.
/// </summary>
public interface ILibraryService
{
    ReadOnlyCollection<Game> Games { get; }
    ReadOnlyCollection<ConsolePlatform> Consoles { get; }
    ObservableCollection<GameCollection> Collections { get; }
    ReadOnlyCollection<Achievement> Achievements { get; }
    ObservableCollection<SaveFile> Saves { get; }

    /// <summary>Developer preview override for screen states (loading/empty/error/offline).</summary>
    DevScreenState DevState { get; set; }

    /// <summary>Simulates backend latency so loading states are visible.</summary>
    Task SimulateLoadAsync();

    Game? GetGame(string id);
    ConsolePlatform? GetConsole(string id);
    IEnumerable<Game> GamesForConsole(string consoleId);
    IEnumerable<Game> GamesForCollection(GameCollection collection);
    IEnumerable<Achievement> AchievementsForGame(string gameId);
    IEnumerable<SaveFile> SavesForGame(string gameId);

    void ToggleFavourite(Game game);
    void ToggleFavourite(ConsolePlatform console);
    void MarkPlayed(Game game);

    GameCollection CreateCollection(string name, string description);
    void DeleteCollection(GameCollection collection);
    void AddToCollection(GameCollection collection, Game game);
    void RemoveFromCollection(GameCollection collection, Game game);
    void DeleteSave(SaveFile save);
}
