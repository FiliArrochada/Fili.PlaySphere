using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using Fili.PlaySphere.Models;
using Fili.PlaySphere.Services;

namespace Fili.PlaySphere.ViewModels;

public partial class StoreGameDetailsViewModel : PageViewModel
{
    private readonly AppServices _services;

    public StoreGameDetailsViewModel(AppServices services, StoreGame game)
    {
        _services = services;
        Game = game;
        Store = services.Stores.GetStore(game.StoreId);

        Screenshots = new List<ScreenshotItem>
        {
            new() { Brush = CoverArt.Gradient(game.ColorA, game.ColorB), Label = "Key art" },
            new() { Brush = CoverArt.Gradient(game.ColorB, game.ColorA), Label = "Gameplay" },
            new() { Brush = CoverArt.Gradient(game.ColorA, "#10101E"), Label = "In-game" },
        };

        MoreFromStore = new ObservableCollection<StoreGame>(
            services.Stores.GamesForStore(game.StoreId)
                .Where(g => g.Id != game.Id)
                .Take(6));
    }

    public override string Title => Game.Title;

    public StoreGame Game { get; }
    public GameStore? Store { get; }
    public IReadOnlyList<ScreenshotItem> Screenshots { get; }
    public ObservableCollection<StoreGame> MoreFromStore { get; }

    public string BackendText => Store?.Backend ?? "store backend";
    /// <summary>Where the game really is; a demo game shows the made-up path of its universe.</summary>
    public string InstallPathText =>
        Game.InstallPath is { Length: > 0 } path ? path
        : Game.IsReal ? "Not installed"
        : $"~/Games/Fili.PlaySphere/{Game.StoreId}/{Game.Id}";
    public string DrmStatusText => Store?.DrmFree == true ? "DRM-free" : "Store DRM";
}
