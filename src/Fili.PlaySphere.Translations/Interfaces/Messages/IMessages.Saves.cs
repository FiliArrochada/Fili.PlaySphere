namespace Fili.PlaySphere.Translations.Interfaces;

public partial interface IMessages
{
    string Saves_ConflictsNeedAttention { get; }
    string Saves_DeleteSave { get; }
    /// <summary>Takes {0}: the save's label; {1}: its kind (battery save, save state, …).</summary>
    string Saves_DeleteSaveMessage { get; }
    string Saves_DeleteSaveQuestion { get; }
    string Saves_Details { get; }
    string Saves_EmptyMessage { get; }
    string Saves_ExportMessage { get; }
    string Saves_ExportSave { get; }
    string Saves_NoSavesYet { get; }
    string Saves_ResolveConflict { get; }
    string Saves_ResolveSyncConflict { get; }
    string Saves_RestoreSave { get; }
    string Saves_SaveRestored { get; }
    /// <summary>Takes {0}: the save's label.</summary>
    string Saves_SaveRestoredMessage { get; }
    string Saves_SyncConflict { get; }
    string Saves_SyncConflictMessage { get; }
    string Saves_SyncInProgress { get; }
    /// <summary>Takes {0}: the number of synced saves; {1}: the number of saves.</summary>
    string Saves_SyncSummary { get; }
}
