namespace Fili.PlaySphere.Translations.Interfaces;

public partial interface IMessages
{
    string Streaming_Apps { get; }
    string Streaming_CancelPairing { get; }
    /// <summary>Takes {0}: the host's address; {1}: why, as the system said it (not translated).</summary>
    string Streaming_CouldNotReach { get; }
    /// <summary>Takes {0}: the app's title; {1}: why, as the system said it (not translated).</summary>
    string Streaming_CouldNotStart { get; }
    string Streaming_Forget { get; }
    string Streaming_HostAddress { get; }
    string Streaming_HostAddressHint { get; }
    string Streaming_NoApps { get; }
    /// <summary>Takes {0}: the title of the app the host is running.</summary>
    string Streaming_OtherRunning { get; }
    string Streaming_Pair { get; }
    /// <summary>Takes {0}: why, as the system said it (not translated).</summary>
    string Streaming_PairFailed { get; }
    string Streaming_PairHint { get; }
    /// <summary>Takes {0}: the host's name; {1}: its address.</summary>
    string Streaming_PairedWith { get; }
    string Streaming_PinHint { get; }
    string Streaming_PinTitle { get; }
    /// <summary>Takes {0}: the title of the app the host is running.</summary>
    string Streaming_Quit { get; }
    string Streaming_Refresh { get; }
    /// <summary>Takes {0}: the title of the app the host is running.</summary>
    string Streaming_Running { get; }
    /// <summary>Takes {0}: the app's title.</summary>
    string Streaming_Starting { get; }
    string Streaming_Subtitle { get; }
    string Streaming_Title { get; }
}
