using System.Threading.Channels;
using Avalonia.Controls;
using Avalonia.Threading;
using Fili.PlaySphere.Controls;
using Fili.PlaySphere.Services;
using Fili.PlaySphere.Streaming;
using Fili.PlaySphere.Streaming.Decoding;
using Fili.PlaySphere.ViewModels;
using Fili.PlaySphere.Views;
using Xunit;

namespace Fili.PlaySphere.UnitTests;

/// <summary>The stream's page: the picture the host sends, or where to get FFmpeg (D10).</summary>
public sealed class StreamPlayerTests
{
    [Fact]
    public Task WithoutFfmpegThePageSaysWhereToGetOne() => UiThread.RunAsync(() =>
    {
        var services = new AppServices();
        var lookup = new FfmpegLookup(null, ["first folder", "second folder"]);
        var model = new StreamPlayerViewModel(services, "A game", lookup, Channel.CreateUnbounded<VideoFrame>().Reader);
        var (window, view) = Show(model);

        var notice = view.FindControl<EmptyStateView>("NoDecoder")!;
        Assert.True(notice.IsEffectivelyVisible);
        Assert.Equal(services.Localizer.Current.Stream_NoFfmpegTitle, notice.Title);
        var expected = OperatingSystem.IsWindows()
            ? services.Localizer.Current.Stream_NoFfmpegWindows
            : services.Localizer.Current.Stream_NoFfmpegElsewhere;
        Assert.Equal(expected, notice.Message);
        var lookedIn = view.FindControl<SelectableTextBlock>("LookedIn")!.Text!;
        Assert.Contains("first folder\nsecond folder", lookedIn);
        Assert.False(view.FindControl<Image>("ScreenImage")!.IsEffectivelyVisible);
        window.Close();
    });

    [Fact]
    public Task AKeyFrameFromTheHostIsShownOnTheScreen() => UiThread.RunAsync(async () =>
    {
        var lookup = Ffmpeg.Find(Environment.GetEnvironmentVariable("PLAYSPHERE_FFMPEG"));
        if (lookup.Libraries is null)
        {
            Assert.Skip("No FFmpeg on this machine: set PLAYSPHERE_FFMPEG to a folder holding its shared libraries.");
            return;
        }
        var frames = Channel.CreateUnbounded<VideoFrame>();
        var model = new StreamPlayerViewModel(new AppServices(), "A game", lookup, frames.Reader);
        var (window, view) = Show(model);
        Assert.True(model.IsWaiting);

        await frames.Writer.WriteAsync(new VideoFrame(1, 2, DecodingTests.RedKeyFrame, false, 0));
        Pump(() => model.PicturesShown > 0);

        Assert.False(model.IsWaiting);
        var image = view.FindControl<Image>("ScreenImage")!;
        Assert.True(image.IsEffectivelyVisible);
        Assert.Same(model.Screen, image.Source);
        Assert.Equal(new Avalonia.PixelSize(64, 64), model.Screen!.PixelSize);
        using (var pixels = model.Screen.Lock())
        {
            var centre = new byte[4];
            System.Runtime.InteropServices.Marshal.Copy(pixels.Address + 32 * pixels.RowBytes + 32 * 4, centre, 0, 4);
            Assert.InRange(centre[2], 247, 255);
            Assert.InRange(centre[1], 0, 8);
            Assert.InRange(centre[0], 0, 8);
        }
        await model.StopAsync();
        window.Close();
    });

    [Fact]
    public Task LeavingThePageEndsTheStreamOnce() => UiThread.RunAsync(async () =>
    {
        var stops = 0;
        var model = new StreamPlayerViewModel(new AppServices(), "A game", new FfmpegLookup(null, []),
            Channel.CreateUnbounded<VideoFrame>().Reader, () => { stops++; return ValueTask.CompletedTask; });

        model.OnDeactivated();
        await model.StopAsync();

        Assert.Equal(1, stops);
    });

    [Fact]
    public Task AnotherStopWaitsUntilTheHostHasBeenTold() => UiThread.RunAsync(async () =>
    {
        // Leaving the page starts the stop without waiting; whoever stops next must still wait for
        // it, or the app can close before the host hears the stream has ended.
        var told = new TaskCompletionSource();
        var model = new StreamPlayerViewModel(new AppServices(), "A game", new FfmpegLookup(null, []),
            Channel.CreateUnbounded<VideoFrame>().Reader, async () => await told.Task);

        model.OnDeactivated();
        var second = model.StopAsync();
        await Task.Delay(50);
        Assert.False(second.IsCompleted);

        told.SetResult();
        await second.WaitAsync(TimeSpan.FromSeconds(5));
    });

    private static (Window, StreamPlayerView) Show(StreamPlayerViewModel model)
    {
        var view = new StreamPlayerView { DataContext = model };
        var window = new Window { Content = view, Width = 1000, Height = 700 };
        window.Show();
        Dispatcher.UIThread.RunJobs();
        return (window, view);
    }

    private static void Pump(Func<bool> done)
    {
        var until = DateTime.UtcNow.AddSeconds(10);
        while (!done() && DateTime.UtcNow < until)
        {
            Dispatcher.UIThread.RunJobs();
            Thread.Sleep(10);
        }
        Assert.True(done(), "Nothing arrived in time.");
    }
}
