using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading.Tasks;
using Fili.PlaySphere.Content;
using Fili.PlaySphere.Models;

namespace Fili.PlaySphere.Services;

/// <summary>
/// In-memory game library. Starts empty unless an <see cref="ILibraryContentSource"/>
/// (e.g. the demo content pack) is supplied at construction.
/// </summary>
public class LibraryService : ILibraryService
{
    private readonly List<Game> _games;
    private readonly List<ConsolePlatform> _consoles;
    private readonly List<Achievement> _achievements;

    private readonly Localizer _localizer;

    /// <param name="localizer">The language the built-in collections are named in; the views' one when omitted.</param>
    public LibraryService(ILibraryContentSource? content, Localizer? localizer = null)
    {
        _localizer = localizer ?? Localizer.Instance;
        if (content != null)
        {
            _consoles = content.CreateConsoles();
            _games = content.CreateGames();
            _achievements = content.CreateAchievements();
            Collections = new ObservableCollection<GameCollection>(content.CreateCollections(_games));
            Saves = new ObservableCollection<SaveFile>(content.CreateSaves());
        }
        else
        {
            _consoles = new List<ConsolePlatform>();
            _games = new List<Game>();
            _achievements = new List<Achievement>();
            Saves = new ObservableCollection<SaveFile>();
            // The two automatic collections always exist so favourite/recent
            // tracking keeps working with an empty library.
            Collections = new ObservableCollection<GameCollection>
            {
                new() { Id = "c-fav", IsBuiltIn = true },
                new() { Id = "c-recent", IsBuiltIn = true },
            };
            // Named in the UI language, and renamed when it changes (they cannot be renamed by hand).
            NameBuiltInCollections();
            _localizer.PropertyChanged += (_, e) =>
            {
                if (e.PropertyName == nameof(Localizer.Current))
                    NameBuiltInCollections();
            };
        }

        Games = _games.AsReadOnly();
        Consoles = _consoles.AsReadOnly();
        Achievements = _achievements.AsReadOnly();
    }

    private void NameBuiltInCollections()
    {
        var t = _localizer.Current;
        foreach (var collection in Collections)
        {
            switch (collection.Id)
            {
                case "c-fav":
                    collection.Name = t.Common_Favourites;
                    collection.Description = t.Library_FavouritesCollectionDescription;
                    break;
                case "c-recent":
                    collection.Name = t.Library_RecentlyPlayedCollection;
                    collection.Description = t.Library_RecentlyPlayedCollectionDescription;
                    break;
            }
        }
    }

    public ReadOnlyCollection<Game> Games { get; }
    public ReadOnlyCollection<ConsolePlatform> Consoles { get; }
    public ObservableCollection<GameCollection> Collections { get; }
    public ReadOnlyCollection<Achievement> Achievements { get; }
    public ObservableCollection<SaveFile> Saves { get; }

    public DevScreenState DevState { get; set; } = DevScreenState.Normal;

    public Task SimulateLoadAsync() =>
        Task.Delay(DevState == DevScreenState.Loading ? 60_000 : 350);

    public Game? GetGame(string id) => _games.FirstOrDefault(g => g.Id == id);
    public ConsolePlatform? GetConsole(string id) => _consoles.FirstOrDefault(c => c.Id == id);

    public IEnumerable<Game> GamesForConsole(string consoleId) =>
        _games.Where(g => g.ConsoleId == consoleId);

    public IEnumerable<Game> GamesForCollection(GameCollection collection) =>
        collection.GameIds.Select(GetGame).Where(g => g != null)!;

    public IEnumerable<Achievement> AchievementsForGame(string gameId) =>
        _achievements.Where(a => a.GameId == gameId);

    public IEnumerable<SaveFile> SavesForGame(string gameId) =>
        Saves.Where(s => s.GameId == gameId);

    public void ToggleFavourite(Game game)
    {
        game.IsFavourite = !game.IsFavourite;
        var favourites = Collections.FirstOrDefault(c => c.Id == "c-fav");
        if (favourites == null)
            return;
        if (game.IsFavourite && !favourites.GameIds.Contains(game.Id))
            favourites.GameIds.Add(game.Id);
        else if (!game.IsFavourite)
            favourites.GameIds.Remove(game.Id);
        favourites.LastUpdated = DateTime.Now;
    }

    public void ToggleFavourite(ConsolePlatform console) =>
        console.IsFavourite = !console.IsFavourite;

    public void MarkPlayed(Game game)
    {
        game.LastPlayed = DateTime.Now;
        game.PlaytimeMinutes += 1;
        var recent = Collections.FirstOrDefault(c => c.Id == "c-recent");
        if (recent == null)
            return;
        recent.GameIds.Remove(game.Id);
        recent.GameIds.Insert(0, game.Id);
        recent.LastUpdated = DateTime.Now;
    }

    public GameCollection CreateCollection(string name, string description)
    {
        var collection = new GameCollection
        {
            Id = $"c-{Guid.NewGuid():N}",
            Name = name,
            Description = description,
            LastUpdated = DateTime.Now
        };
        Collections.Add(collection);
        return collection;
    }

    public void DeleteCollection(GameCollection collection)
    {
        if (!collection.IsBuiltIn)
            Collections.Remove(collection);
    }

    public void AddToCollection(GameCollection collection, Game game)
    {
        if (collection.GameIds.Contains(game.Id))
            return;
        collection.GameIds.Add(game.Id);
        collection.LastUpdated = DateTime.Now;
    }

    public void RemoveFromCollection(GameCollection collection, Game game)
    {
        collection.GameIds.Remove(game.Id);
        collection.LastUpdated = DateTime.Now;
    }

    public void DeleteSave(SaveFile save) => Saves.Remove(save);
}
