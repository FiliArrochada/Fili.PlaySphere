using System;
using CommunityToolkit.Mvvm.ComponentModel;

namespace Fili.PlaySphere.Models;

public partial class SaveFile : ObservableObject
{
    public required string Id { get; init; }
    public required string GameId { get; init; }
    public required string Label { get; init; }
    public required SaveKind Kind { get; init; }

    /// <summary>Save-state slot number; 0 for regular saves.</summary>
    public int Slot { get; init; }

    public required double SizeKb { get; init; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ModifiedText))]
    private DateTime _modified;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(SyncText))]
    [NotifyPropertyChangedFor(nameof(HasConflict))]
    [NotifyPropertyChangedFor(nameof(IsSyncing))]
    private SaveSyncState _syncState = SaveSyncState.LocalOnly;

    public string KindText => Kind switch
    {
        SaveKind.Manual => "Manual save",
        SaveKind.Auto => "Auto save",
        _ => $"Save state · Slot {Slot}"
    };

    public string SizeText => SizeKb >= 1024 ? $"{SizeKb / 1024:0.0} MB" : $"{SizeKb:0} KB";

    public string ModifiedText => (DateTime.Now - Modified).TotalDays switch
    {
        < 1 => $"Today {Modified:HH:mm}",
        < 2 => $"Yesterday {Modified:HH:mm}",
        _ => Modified.ToString("d MMM yyyy HH:mm")
    };

    public bool HasConflict => SyncState == SaveSyncState.Conflict;
    public bool IsSyncing => SyncState == SaveSyncState.Syncing;

    public string SyncText => SyncState switch
    {
        SaveSyncState.LocalOnly => "Local only",
        SaveSyncState.Synced => "Synced",
        SaveSyncState.Syncing => "Syncing…",
        _ => "Sync conflict"
    };
}
