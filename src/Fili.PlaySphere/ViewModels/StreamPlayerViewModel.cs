using System;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading;
using System.Threading.Channels;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Media.Imaging;
using Avalonia.Platform;
using Avalonia.Threading;
using Fili.PlaySphere.Services;
using Fili.PlaySphere.Streaming;
using Fili.PlaySphere.Streaming.Decoding;
using Fili.PlaySphere.Translations;

namespace Fili.PlaySphere.ViewModels;

/// <summary>
/// A game streamed from a Sunshine host: decodes the host's video frames with the person's own
/// FFmpeg (D10) off the UI thread and shows the newest picture. Without an FFmpeg it says where
/// to get one instead. Leaving the page ends the stream.
/// </summary>
public sealed class StreamPlayerViewModel : PageViewModel
{
    private readonly AppServices _services;
    private readonly FfmpegLookup _ffmpeg;
    private readonly Func<ValueTask>? _stop;
    private readonly CancellationTokenSource _cancel = new();
    private readonly Task _decoding;
    private DecodedPicture? _pending;
    private bool _stopped;

    /// <param name="title">The game's title, shown as the page's.</param>
    /// <param name="ffmpeg">Where FFmpeg was found, or where it was looked for.</param>
    /// <param name="frames">The host's video frames, each an H.264 access unit.</param>
    /// <param name="stop">Ends the stream; run once, when the page is left.</param>
    public StreamPlayerViewModel(AppServices services, string title, FfmpegLookup ffmpeg,
        ChannelReader<VideoFrame> frames, Func<ValueTask>? stop = null)
    {
        _services = services;
        _ffmpeg = ffmpeg;
        _stop = stop;
        GameTitle = title;
        _decoding = ffmpeg.Libraries is { } libraries
            ? Task.Run(() => DecodeAsync(libraries, frames, _cancel.Token))
            : Task.CompletedTask;
    }

    public override string Title => GameTitle;

    public string GameTitle { get; }

    private ITranslations T => _services.Localizer.Current;

    public bool HasDecoder => _ffmpeg.Libraries is not null;

    public bool HasNoDecoder => !HasDecoder;

    /// <summary>Where to get FFmpeg on this operating system.</summary>
    public string NoDecoderMessage => OperatingSystem.IsWindows() ? T.Stream_NoFfmpegWindows : T.Stream_NoFfmpegElsewhere;

    /// <summary>The places looked in for FFmpeg, so a person can see why theirs was missed.</summary>
    public string LookedIn => string.Format(T.Stream_LookedIn, string.Join("\n", _ffmpeg.Searched.Distinct()));

    /// <summary>The libavcodec version found; empty without one.</summary>
    public string DecoderLabel => _ffmpeg.Libraries is { } f ? $"FFmpeg {f.CodecVersion}" : "";

    /// <summary>The newest picture; null until the first one is decoded.</summary>
    public WriteableBitmap? Screen { get; private set; }

    public bool IsWaiting => HasDecoder && Screen is null;

    /// <summary>Pictures put on screen so far.</summary>
    public int PicturesShown { get; private set; }

    /// <summary>Raised after each picture is copied in; the view invalidates the image.</summary>
    public event Action? FramePresented;

    private async Task DecodeAsync(Ffmpeg libraries, ChannelReader<VideoFrame> frames, CancellationToken cancel)
    {
        using var decoder = new H264Decoder(libraries);
        try
        {
            await foreach (var frame in frames.ReadAllAsync(cancel))
            {
                if (decoder.Decode(frame.Data) is not { } picture)
                    continue;
                // Only the newest picture is shown: one already waiting for the UI is replaced.
                if (Interlocked.Exchange(ref _pending, picture) is null)
                    Dispatcher.UIThread.Post(Present);
            }
        }
        catch (OperationCanceledException)
        {
        }
    }

    private void Present()
    {
        if (Interlocked.Exchange(ref _pending, null) is not { } picture || _stopped)
            return;
        if (Screen is not { } screen || screen.PixelSize.Width != picture.Width || screen.PixelSize.Height != picture.Height)
        {
            Screen?.Dispose();
            Screen = screen = new WriteableBitmap(new PixelSize(picture.Width, picture.Height), new Vector(96, 96),
                PixelFormats.Bgra8888, AlphaFormat.Opaque);
            OnPropertyChanged(nameof(Screen));
            OnPropertyChanged(nameof(IsWaiting));
        }
        using (var framebuffer = screen.Lock())
        {
            var rowBytes = picture.Width * 4;
            for (var row = 0; row < picture.Height; row++)
                Marshal.Copy(picture.Bgra, row * rowBytes, framebuffer.Address + row * framebuffer.RowBytes, rowBytes);
        }
        PicturesShown++;
        FramePresented?.Invoke();
    }

    public override void OnDeactivated() => _ = StopAsync();

    /// <summary>
    /// Stops decoding and ends the stream, once: a later call waits for that same stop, so whoever
    /// waits knows the host has been told.
    /// </summary>
    public Task StopAsync()
    {
        _stopped = true;
        return _stopping ??= StopOnceAsync();
    }

    private Task? _stopping;

    private async Task StopOnceAsync()
    {
        await _cancel.CancelAsync();
        await _decoding;
        if (_stop is not null)
            await _stop();
    }
}
