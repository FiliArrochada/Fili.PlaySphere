using System.Collections.ObjectModel;
using System.Linq;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Fili.PlaySphere.Services;
using Fili.PlaySphere.Translations;
using Fili.PlaySphere.ViewModels.Dialogs;

namespace Fili.PlaySphere.ViewModels;

public partial class CollectionsViewModel : PageViewModel
{
    private readonly AppServices _services;

    public CollectionsViewModel(AppServices services)
    {
        _services = services;
        services.Library.Collections.CollectionChanged += (_, _) => Rebuild();
    }

    private ITranslations T => _services.Localizer.Current;

    public override string Title => T.Common_Collections;

    public ObservableCollection<CollectionListItem> BuiltInCollections { get; } = new();
    public ObservableCollection<CollectionListItem> UserCollections { get; } = new();

    [ObservableProperty]
    private bool _hasUserCollections;

    public override void OnActivated() => Rebuild();

    private void Rebuild()
    {
        BuiltInCollections.Clear();
        UserCollections.Clear();
        foreach (var collection in _services.Library.Collections)
        {
            var item = new CollectionListItem(
                collection, _services.Library.GamesForCollection(collection).ToList(), _services.Localizer);
            if (collection.IsBuiltIn)
                BuiltInCollections.Add(item);
            else
                UserCollections.Add(item);
        }
        HasUserCollections = UserCollections.Count > 0;
    }

    [RelayCommand]
    private async Task CreateCollection()
    {
        var result = await _services.Dialogs.ShowAsync(new CollectionEditDialogViewModel(T));
        if (result == null)
            return;
        var collection = _services.Library.CreateCollection(result.Name, result.Description);
        AppCommands.OpenCollection.Execute(collection);
    }

    [RelayCommand]
    private async Task Rename(CollectionListItem? item)
    {
        if (item == null || item.Collection.IsBuiltIn)
            return;
        var result = await _services.Dialogs.ShowAsync(
            new CollectionEditDialogViewModel(T, item.Collection.Name, item.Collection.Description));
        if (result == null)
            return;
        item.Collection.Name = result.Name;
        item.Collection.Description = result.Description;
        item.Collection.LastUpdated = System.DateTime.Now;
        Rebuild();
    }

    [RelayCommand]
    private async Task Delete(CollectionListItem? item)
    {
        if (item == null || item.Collection.IsBuiltIn)
            return;
        var confirmed = await _services.Dialogs.ConfirmAsync(
            T.Collections_DeleteConfirmTitle,
            string.Format(T.Collections_DeleteConfirmMessage, item.Collection.Name),
            T.Common_Delete);
        if (confirmed)
            _services.Library.DeleteCollection(item.Collection);
    }
}
