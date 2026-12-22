using System.Collections.ObjectModel;
using System.Linq;
using Fili.PlaySphere.Services;

namespace Fili.PlaySphere.ViewModels;

public partial class ConsolesViewModel : PageViewModel
{
    private readonly AppServices _services;

    public ConsolesViewModel(AppServices services)
    {
        _services = services;
    }

    public override string Title => _services.Localizer.Current.Common_Consoles;

    public ObservableCollection<ConsoleListItem> Consoles { get; } = new();

    public override void OnActivated()
    {
        Consoles.Clear();
        foreach (var console in _services.Library.Consoles)
        {
            var games = _services.Library.GamesForConsole(console.Id).ToList();
            Consoles.Add(new ConsoleListItem
            {
                Console = console,
                Localizer = _services.Localizer,
                GameCount = games.Count,
                InstalledCount = games.Count(g => g.IsInstalled)
            });
        }
    }
}
