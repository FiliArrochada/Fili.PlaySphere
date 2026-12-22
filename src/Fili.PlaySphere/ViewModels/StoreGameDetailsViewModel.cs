using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using Fili.PlaySphere.Models;
using Fili.PlaySphere.Services;
using Fili.PlaySphere.Translations;

namespace Fili.PlaySphere.ViewModels;

public partial class StoreGameDetailsViewModel : PageViewModel
{
    private readonly AppServices _services;

    public StoreGameDetailsViewModel(AppServices services, StoreGame game)
    {
        _services = services;
        Game = game;
        Store = services.Stores.GetStore(game.StoreId);
        Screenshots = BuildScreenshots();

        MoreFromStore = new ObservableCollection<StoreGame>(
            services.Stores.GamesForStore(game.StoreId)
                .Where(g => g.Id != game.Id)
                .Take(6));
    }

    private ITranslations T => _services.Localizer.Current;

    public override string Title => Game.Title;

    public StoreGame Game { get; }
    public GameStore? Store { get; }
    public IReadOnlyList<ScreenshotItem> Screenshots { get; private set; }
    public ObservableCollection<StoreGame> MoreFromStore { get; }

    public string BackendText => Store?.Backend ?? T.Commands_StoreBackend;
    /// <summary>Where the game really is; a demo game shows the made-up path of its universe.</summary>
    public string InstallPathText =>
        Game.InstallPath is { Length: > 0 } path ? path
        : Game.IsReal ? T.StoreGameDetails_NotInstalled
        : $"~/Games/Fili.PlaySphere/{Game.StoreId}/{Game.Id}";
    public string DrmStatusText => Store?.DrmFree == true ? T.StoreDetails_DRMFree : T.StoreGameDetails_StoreDrm;

    /// <summary>The screenshot labels are written in a language when built.</summary>
    protected override void OnLanguageChanged()
    {
        Screenshots = BuildScreenshots();
        base.OnLanguageChanged();
    }

    private IReadOnlyList<ScreenshotItem> BuildScreenshots() => new List<ScreenshotItem>
    {
        new() { Brush = CoverArt.Gradient(Game.ColorA, Game.ColorB), Label = T.StoreGameDetails_KeyArt },
        new() { Brush = CoverArt.Gradient(Game.ColorB, Game.ColorA), Label = T.StoreGameDetails_Gameplay },
        new() { Brush = CoverArt.Gradient(Game.ColorA, "#10101E"), Label = T.StoreGameDetails_InGame },
    };
}
