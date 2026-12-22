namespace Fili.PlaySphere.Translations.Languages;

public partial class English
{
    public string Stream_LookedIn => "Looked in:\n{0}";
    public string Stream_NoFfmpegElsewhere => "PlaySphere shows the stream with the FFmpeg installed on this computer, and found none. Install FFmpeg from your system's package manager (on Debian or Ubuntu: sudo apt install ffmpeg), then open the stream again.";
    public string Stream_NoFfmpegTitle => "FFmpeg is needed to show the stream";
    public string Stream_NoFfmpegWindows => "PlaySphere shows the stream with the FFmpeg installed on this PC, and found none. Install a shared build of FFmpeg (one whose folder holds avcodec DLLs): from ffmpeg.org/download, or with winget install Gyan.FFmpeg.Shared. Then open the stream again.";
    public string Stream_Picture => "The streamed picture";
    public string Stream_WaitingForPicture => "Waiting for the first picture…";
}
