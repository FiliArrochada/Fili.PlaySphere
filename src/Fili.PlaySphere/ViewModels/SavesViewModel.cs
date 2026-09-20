using System.Collections.ObjectModel;
using System.Linq;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Fili.PlaySphere.Models;
using Fili.PlaySphere.Services;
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

    public override string Title => "Saves";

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
            Groups.Add(new SaveGroup { Game = group.Game!, Saves = group.Saves });

        var all = _services.Library.Saves;
        HasSaves = all.Count > 0;
        IsSyncInProgress = all.Any(s => s.IsSyncing);
        HasConflicts = all.Any(s => s.HasConflict);
        var synced = all.Count(s => s.SyncState == SaveSyncState.Synced);
        SyncSummary = $"Cloud sync (placeholder): {synced} of {all.Count} saves synced";
    }

    [RelayCommand]
    private async Task OpenDetails(SaveFile? save)
    {
        if (save == null)
            return;
        var game = _services.Library.GetGame(save.GameId);
        var action = await _services.Dialogs.ShowAsync(
            new SaveDetailsDialogViewModel(save, game, _services.Dialogs));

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
            "Save restored",
            $"“{save.Label}” would now be loaded into the emulator. Restoring is mocked in this prototype.",
            "IconCheck");
    }

    [RelayCommand]
    private Task Export(SaveFile? save) =>
        _services.Dialogs.ShowMessageAsync(
            "Export save",
            "Exporting will be available once storage providers are connected. This is a placeholder action.");

    [RelayCommand]
    private async Task Delete(SaveFile? save)
    {
        if (save == null)
            return;
        var confirmed = await _services.Dialogs.ConfirmAsync(
            "Delete save?",
            $"“{save.Label}” ({save.KindText}) will be permanently deleted.");
        if (confirmed)
            _services.Library.DeleteSave(save);
    }

    [RelayCommand]
    private Task ResolveConflict(SaveFile? save) =>
        _services.Dialogs.ShowMessageAsync(
            "Sync conflict",
            "This save differs between this device and the cloud copy. Conflict resolution is a placeholder in this prototype.",
            "IconWarning");
}
