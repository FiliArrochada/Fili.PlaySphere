using System.Collections.ObjectModel;
using System.Linq;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Fili.PlaySphere.Models;
using Fili.PlaySphere.Services;
using Fili.PlaySphere.Translations;
using Fili.PlaySphere.ViewModels.Dialogs;

namespace Fili.PlaySphere.ViewModels;

public partial class SavesViewModel : PageViewModel
{
    private readonly AppServices _services;

    public SavesViewModel(AppServices services)
    {
        _services = services;
        services.Library.Saves.CollectionChanged += (_, _) => Rebuild();
    }

    public override string Title => T.Common_Saves;

    private ITranslations T => _services.Localizer.Current;

    protected override void OnLanguageChanged()
    {
        Rebuild();
        base.OnLanguageChanged();
    }

    public ObservableCollection<SaveGroup> Groups { get; } = new();

    [ObservableProperty] private bool _hasSaves;
    [ObservableProperty] private string _syncSummary = "";
    [ObservableProperty] private bool _isSyncInProgress;
    [ObservableProperty] private bool _hasConflicts;

    public override void OnActivated() => Rebuild();

    private void Rebuild()
    {
        Groups.Clear();
        var groups = _services.Library.Saves
            .GroupBy(s => s.GameId)
            .Select(g => new
            {
                Game = _services.Library.GetGame(g.Key),
                Saves = g.OrderByDescending(s => s.Modified).ToList()
            })
            .Where(g => g.Game != null)
            .OrderByDescending(g => g.Saves.Max(s => s.Modified));

        foreach (var group in groups)
            Groups.Add(new SaveGroup { Game = group.Game!, Saves = group.Saves, Localizer = _services.Localizer });

        var all = _services.Library.Saves;
        HasSaves = all.Count > 0;
        IsSyncInProgress = all.Any(s => s.IsSyncing);
        HasConflicts = all.Any(s => s.HasConflict);
        var synced = all.Count(s => s.SyncState == SaveSyncState.Synced);
        SyncSummary = string.Format(T.Saves_SyncSummary, synced, all.Count);
    }

    [RelayCommand]
    private async Task OpenDetails(SaveFile? save)
    {
        if (save == null)
            return;
        var game = _services.Library.GetGame(save.GameId);
        var action = await _services.Dialogs.ShowAsync(
            new SaveDetailsDialogViewModel(save, game, _services.Dialogs, _services.Localizer));

        switch (action)
        {
            case SaveDetailsAction.Restored:
                await Restore(save);
                break;
            case SaveDetailsAction.Deleted:
                await Delete(save);
                break;
            case SaveDetailsAction.OpenGame when game != null:
                AppCommands.OpenGame.Execute(game);
                break;
        }
    }

    [RelayCommand]
    private async Task Restore(SaveFile? save)
    {
        if (save == null)
            return;
        await _services.Dialogs.ShowMessageAsync(
            T.Saves_SaveRestored,
            string.Format(T.Saves_SaveRestoredMessage, save.Label),
            "IconCheck");
    }

    [RelayCommand]
    private Task Export(SaveFile? save) =>
        _services.Dialogs.ShowMessageAsync(
            T.Saves_ExportSave,
            T.Saves_ExportMessage);

    [RelayCommand]
    private async Task Delete(SaveFile? save)
    {
        if (save == null)
            return;
        var confirmed = await _services.Dialogs.ConfirmAsync(
            T.Saves_DeleteSaveQuestion,
            string.Format(T.Saves_DeleteSaveMessage, save.Label, save.KindText));
        if (confirmed)
            _services.Library.DeleteSave(save);
    }

    [RelayCommand]
    private Task ResolveConflict(SaveFile? save) =>
        _services.Dialogs.ShowMessageAsync(
            T.Saves_SyncConflict,
            T.Saves_SyncConflictMessage,
            "IconWarning");
}
