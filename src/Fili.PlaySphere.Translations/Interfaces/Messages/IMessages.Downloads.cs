namespace Fili.PlaySphere.Translations.Interfaces;

public partial interface IMessages
{
    /// <summary>Takes {0}: the number of active or paused downloads.</summary>
    string Downloads_ActiveTab { get; }
    string Downloads_CancelDownload { get; }
    string Downloads_ClearCompleted { get; }
    string Downloads_Completed { get; }
    /// <summary>Takes {0}: the number of completed downloads.</summary>
    string Downloads_CompletedTab { get; }
    string Downloads_Downloading { get; }
    string Downloads_EmptyMessage { get; }
    string Downloads_EmptyTabMessage { get; }
    /// <summary>Takes {0}: the number of failed downloads.</summary>
    string Downloads_FailedTab { get; }
    string Downloads_NoDownloads { get; }
    string Downloads_NothingInThisTab { get; }
    string Downloads_Pause { get; }
    string Downloads_PauseAll { get; }
    string Downloads_PauseDownload { get; }
    string Downloads_Queued { get; }
    /// <summary>Takes {0}: the number of queued downloads.</summary>
    string Downloads_QueuedTab { get; }
    string Downloads_Resume { get; }
    string Downloads_ResumeAll { get; }
    string Downloads_ResumeDownload { get; }
    string Downloads_Retry { get; }
    string Downloads_RetryDownload { get; }
    /// <summary>Takes {0}: the space used, formatted (“52 GB”); {1}: the total capacity, formatted.</summary>
    string Downloads_StorageUsed { get; }
}
