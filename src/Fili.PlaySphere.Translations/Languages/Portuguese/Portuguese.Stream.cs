namespace Fili.PlaySphere.Translations.Languages;

public partial class Portuguese
{
    public string Stream_LookedIn => "Procurado em:\n{0}";
    public string Stream_NoFfmpegElsewhere => "O PlaySphere mostra a transmissão com o FFmpeg instalado neste computador e não encontrou nenhum. Instale o FFmpeg pelo gestor de pacotes do sistema (em Debian ou Ubuntu: sudo apt install ffmpeg) e volte a abrir a transmissão.";
    public string Stream_NoFfmpegTitle => "É preciso o FFmpeg para mostrar a transmissão";
    public string Stream_NoFfmpegWindows => "O PlaySphere mostra a transmissão com o FFmpeg instalado neste PC e não encontrou nenhum. Instale uma versão partilhada do FFmpeg (uma cuja pasta tenha as DLL avcodec): em ffmpeg.org/download, ou com winget install Gyan.FFmpeg.Shared. Depois volte a abrir a transmissão.";
    public string Stream_Picture => "A imagem transmitida";
    public string Stream_WaitingForPicture => "À espera da primeira imagem…";
}
