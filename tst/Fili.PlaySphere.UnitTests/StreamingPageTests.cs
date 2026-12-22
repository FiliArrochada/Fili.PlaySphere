using System.Security.Cryptography.X509Certificates;
using System.Threading.Channels;
using Avalonia.Controls;
using Avalonia.Threading;
using Fili.PlaySphere.Services;
using Fili.PlaySphere.Streaming;
using Fili.PlaySphere.Streaming.Decoding;
using Fili.PlaySphere.Translations;
using Fili.PlaySphere.ViewModels;
using Fili.PlaySphere.Views;
using Xunit;

namespace Fili.PlaySphere.UnitTests;

/// <summary>The Streaming page: pairing with a PIN, the host's apps, starting, resuming and quitting one.</summary>
public sealed class StreamingPageTests
{
    private static readonly HostApp Desktop = new(1, "Desktop");
    private static readonly HostApp AGame = new(2, "A game");

    [Fact]
    public Task PairingShowsThePinKeepsTheHostAndListsItsApps() => UiThread.RunAsync(async () =>
    {
        var folder = TempFolder();
        var host = new FakeHost();
        var model = Page(folder, host);
        var (window, view) = Show(model);

        model.Address = "  gaming-pc ";
        var pairing = model.PairCommand.ExecuteAsync(null);
        Dispatcher.UIThread.RunJobs();

        // While the host waits for the PIN, the page shows the very PIN it sent.
        Assert.True(model.IsPairing);
        Assert.Matches("^[0-9]{4}$", model.Pin);
        Assert.Equal(model.Pin, host.PinSent);
        Assert.Equal(model.Pin, view.FindControl<TextBlock>("Pin")!.Text);
        Assert.True(view.FindControl<TextBlock>("Pin")!.IsEffectivelyVisible);

        host.PinTyped.SetResult();
        await pairing;

        Assert.True(model.IsPaired);
        Assert.False(model.IsPairing);
        Assert.Equal("gaming-pc", host.Address);
        Assert.Equal(new[] { "Desktop", "A game" }, model.Apps.Select(a => a.Title));
        Assert.Equal(string.Format(T.Streaming_PairedWith, "Gaming PC", "gaming-pc"), model.PairedText);

        // The next visit, in a new run of the app, is still paired with the host's own certificate.
        var kept = Assert.Single(new PairedHosts(folder).All());
        Assert.Equal("gaming-pc", kept.Address);
        Assert.Equal(host.Certificate.Thumbprint, kept.ServerCertificate().Thumbprint);
        Assert.True(Page(folder, new FakeHost()).IsPaired);
        window.Close();
    });

    [Fact]
    public Task CancellingOrFailingPairingLeavesThePageUnpaired() => UiThread.RunAsync(async () =>
    {
        var folder = TempFolder();
        var host = new FakeHost();
        var model = Page(folder, host);

        var pairing = model.PairCommand.ExecuteAsync(null);
        model.CancelPairingCommand.Execute(null);
        await pairing;
        Assert.False(model.IsPaired);
        Assert.False(model.IsPairing);
        Assert.False(model.HasMessage);

        host = new FakeHost { PairFailure = new HostException("The PIN did not match.") };
        model = Page(folder, host);
        pairing = model.PairCommand.ExecuteAsync(null);
        host.PinTyped.SetResult();
        await pairing;
        Assert.False(model.IsPaired);
        Assert.Equal(string.Format(T.Streaming_PairFailed, "The PIN did not match."), model.Message);
        Assert.Empty(new PairedHosts(folder).All());
    });

    [Fact]
    public Task PlayingOpensTheStreamPageAndResumesWhatTheHostRuns() => UiThread.RunAsync(async () =>
    {
        var host = new FakeHost { Running = AGame.Id };
        var model = await PairedPage(host);

        Assert.Equal(AGame, model.Running);
        Assert.Equal(string.Format(T.Streaming_Running, "A game"), model.RunningText);

        // Another app while one runs: nothing starts, and the page says what to quit.
        await model.PlayCommand.ExecuteAsync(Desktop);
        Assert.Empty(host.Started);
        Assert.Equal(string.Format(T.Streaming_OtherRunning, "A game"), model.Message);

        // The running app is joined, not launched again, and its stream opens in the page.
        await model.PlayCommand.ExecuteAsync(AGame);
        Assert.Equal(new[] { (AGame, true) }, host.Started);
        var page = Assert.IsType<StreamPlayerViewModel>(Shown(model));
        Assert.Equal("A game", page.GameTitle);
        Assert.True(Opened.TryGetValue(model, out var opened));
        Assert.Same(host.LastStream, opened);
        Assert.False(model.HasMessage);
    });

    [Fact]
    public Task QuittingEndsTheRunningAppSoAnotherCanStart() => UiThread.RunAsync(async () =>
    {
        var host = new FakeHost { Running = AGame.Id };
        var model = await PairedPage(host);

        await model.QuitCommand.ExecuteAsync(null);
        Assert.Equal(1, host.Quits);
        Assert.Null(model.Running);

        await model.PlayCommand.ExecuteAsync(Desktop);
        Assert.Equal(new[] { (Desktop, false) }, host.Started);
        Assert.Equal(Desktop, model.Running);
    });

    [Fact]
    public Task ForgettingAHostUnpairsIt() => UiThread.RunAsync(async () =>
    {
        var folder = TempFolder();
        var model = await PairedPage(new FakeHost(), folder);

        model.ForgetCommand.Execute(null);

        Assert.False(model.IsPaired);
        Assert.Empty(model.Apps);
        Assert.Empty(new PairedHosts(folder).All());
    });

    private static async Task<StreamingViewModel> PairedPage(FakeHost host, string? folder = null)
    {
        folder ??= TempFolder();
        new PairedHosts(folder).Save(new PairedHost("gaming-pc", "Gaming PC", host.Certificate.ExportCertificatePem()));
        var model = Page(folder, host);
        await model.RefreshCommand.ExecuteAsync(null);
        return model;
    }

    private static ITranslations T => new AppServices().Localizer.Current;

    /// <summary>The stream each page opened, by page.</summary>
    private static readonly System.Runtime.CompilerServices.ConditionalWeakTable<StreamingViewModel, StartedStream> Opened = new();

    private static StreamingViewModel Page(string folder, FakeHost host)
    {
        var services = new AppServices();
        // FFmpeg counts as found, so starting goes to the host; nothing here is decoded.
        var found = new FfmpegLookup(
            (Ffmpeg)System.Runtime.CompilerServices.RuntimeHelpers.GetUninitializedObject(typeof(Ffmpeg)), []);
        var model = new StreamingViewModel(services, new PairedHosts(folder), (address, _) => host.ConnectTo(address), () => found);
        model.OpenStream = (title, _, stream) =>
        {
            Opened.AddOrUpdate(model, stream);
            return new StreamPlayerViewModel(services, title, new FfmpegLookup(null, []), stream.Frames, stream.Stop);
        };
        Pages.AddOrUpdate(model, services);
        return model;
    }

    private static readonly System.Runtime.CompilerServices.ConditionalWeakTable<StreamingViewModel, AppServices> Pages = new();

    /// <summary>The page the Streaming page's own app has on screen.</summary>
    private static PageViewModel? Shown(StreamingViewModel model) =>
        Pages.TryGetValue(model, out var services) ? services.Navigation.Current : null;

    private static string TempFolder()
    {
        var folder = Path.Combine(Path.GetTempPath(), "playsphere-streaming-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(folder);
        return folder;
    }

    private static (Window, StreamingView) Show(StreamingViewModel model)
    {
        var view = new StreamingView { DataContext = model };
        var window = new Window { Content = view, Width = 1000, Height = 700 };
        window.Show();
        Dispatcher.UIThread.RunJobs();
        return (window, view);
    }

    private sealed class FakeHost : IHostLink
    {
        public X509Certificate2 Certificate { get; } = ClientIdentity.Create().Certificate;

        public TaskCompletionSource PinTyped { get; } = new();

        public Exception? PairFailure { get; init; }

        public string? PinSent { get; private set; }

        public string? Address { get; private set; }

        public int Running { get; set; }

        public int Quits { get; private set; }

        public StartedStream? LastStream { get; private set; }

        public List<(HostApp, bool)> Started { get; } = new();

        public X509Certificate2? ServerCertificate { get; private set; }

        public IHostLink ConnectTo(string address)
        {
            Address = address;
            return this;
        }

        public Task<HostInfo> GetInfoAsync(CancellationToken cancel = default) =>
            Task.FromResult(new HostInfo("Gaming PC", "1", ServerCertificate is not null, 47984, Running));

        public async Task PairAsync(string pin, string deviceName, CancellationToken cancel = default)
        {
            PinSent = pin;
            await PinTyped.Task.WaitAsync(cancel);
            if (PairFailure is not null)
                throw PairFailure;
            ServerCertificate = Certificate;
        }

        public Task<IReadOnlyList<HostApp>> GetAppsAsync(CancellationToken cancel = default) =>
            Task.FromResult<IReadOnlyList<HostApp>>(new[] { Desktop, AGame });

        public Task<StartedStream> StartAsync(HostApp app, bool resume, CancellationToken cancel = default)
        {
            Started.Add((app, resume));
            Running = app.Id;
            LastStream = new StartedStream(Channel.CreateUnbounded<VideoFrame>().Reader, () => ValueTask.CompletedTask);
            return Task.FromResult(LastStream);
        }

        public Task QuitAsync(CancellationToken cancel = default)
        {
            Quits++;
            Running = 0;
            return Task.CompletedTask;
        }

        public void Dispose()
        {
        }
    }
}
