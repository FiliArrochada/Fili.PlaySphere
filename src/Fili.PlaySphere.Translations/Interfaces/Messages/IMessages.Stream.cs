namespace Fili.PlaySphere.Translations.Interfaces;

public partial interface IMessages
{
    /// <summary>Takes {0}: the places looked in, one per line.</summary>
    string Stream_LookedIn { get; }
    /// <summary>Where to get FFmpeg off Windows: the system's package manager.</summary>
    string Stream_NoFfmpegElsewhere { get; }
    string Stream_NoFfmpegTitle { get; }
    /// <summary>Where to get FFmpeg on Windows: a shared build, from ffmpeg.org or winget.</summary>
    string Stream_NoFfmpegWindows { get; }
    string Stream_Picture { get; }
    string Stream_WaitingForPicture { get; }
}
