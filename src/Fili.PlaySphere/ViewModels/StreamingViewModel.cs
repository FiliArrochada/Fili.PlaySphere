using System;
using System.Collections.ObjectModel;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using System.Threading;
using System.Threading.Channels;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Fili.PlaySphere.Services;
using Fili.PlaySphere.Streaming;
using Fili.PlaySphere.Streaming.Decoding;
using Fili.PlaySphere.Translations;

namespace Fili.PlaySphere.ViewModels;

/// <summary>
/// Playing from a Sunshine host (D1, D5): pair once with a PIN the person types on the host, list
/// the host's apps, and start one on the stream page. Desktop only.
/// </summary>
public sealed partial class StreamingViewModel : PageViewModel
{
    private readonly AppServices _services;
    private readonly PairedHosts _hosts;
    private readonly Func<string, X509Certificate2?, IHostLink> _connect;
    private readonly Func<FfmpegLookup> _findFfmpeg;
    private IHostLink? _link;
    private CancellationTokenSource? _pairing;
    private Func<ITranslations, string>? _message;

    /// <summary>Where the paired hosts and this client's identity are kept; the tests replace it.</summary>
    internal static Func<PairedHosts> CreateHosts { get; set; } =
        () => new PairedHosts(Path.Combine(AppConfig.ConfigDirectory, "streaming"));

    /// <summary>True on a desktop, the only place a stream can be received and decoded.</summary>
    public static bool IsSupported => OperatingSystem.IsWindows() || OperatingSystem.IsLinux() || OperatingSystem.IsMacOS();

    public StreamingViewModel(AppServices services)
        : this(services, CreateHosts(), null, () => Ffmpeg.Find())
    {
    }

    /// <param name="connect">Makes a link to a host from its address and pinned certificate; the real host when null.</param>
    internal StreamingViewModel(AppServices services, PairedHosts hosts,
        Func<string, X509Certificate2?, IHostLink>? connect, Func<FfmpegLookup> findFfmpeg)
    {
        _services = services;
        _hosts = hosts;
        _connect = connect ?? ((address, pinned) => new SunshineHostLink(address, _hosts.Identity(), pinned));
        _findFfmpeg = findFfmpeg;
        OpenStream = (title, ffmpeg, stream) => new StreamPlayerViewModel(_services, title, ffmpeg, stream.Frames, stream.Stop);
        Paired = _hosts.All() is { Count: > 0 } all ? all[^1] : null;
        _address = Paired?.Address ?? "localhost";
    }

    public override string Title => T.Streaming_Title;

    /// <summary>Makes the page a started stream plays in; tests swap it for one that decodes nothing.</summary>
    internal Func<string, FfmpegLookup, StartedStream, PageViewModel> OpenStream { get; set; }

    private ITranslations T => _services.Localizer.Current;

    /// <summary>The host to pair with; a paired host keeps its own.</summary>
    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(PairCommand))]
    private string _address;

    /// <summary>The host paired with, if any.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsPaired), nameof(IsNotPaired), nameof(PairedText))]
    [NotifyCanExecuteChangedFor(nameof(PairCommand))]
    private PairedHost? _paired;

    /// <summary>The PIN to type on the host, while pairing.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsPairing))]
    [NotifyCanExecuteChangedFor(nameof(PairCommand))]
    private string? _pin;

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(PairCommand), nameof(RefreshCommand), nameof(PlayCommand), nameof(QuitCommand))]
    private bool _isBusy;

    public bool IsPaired => Paired is not null;

    public bool IsNotPaired => Paired is null;

    public bool IsPairing => Pin is not null;

    public string PairedText => Paired is { } host ? string.Format(T.Streaming_PairedWith, host.Name, host.Address) : "";

    public ObservableCollection<HostApp> Apps { get; } = new();

    [ObservableProperty]
    private bool _hasNoApps;

    /// <summary>What the last action did, or why it failed; empty when there is nothing to say.</summary>
    public string Message => _message?.Invoke(T) ?? "";

    public bool HasMessage => _message is not null;

    private void Say(Func<ITranslations, string>? message)
    {
        _message = message;
        OnPropertyChanged(nameof(Message));
        OnPropertyChanged(nameof(HasMessage));
    }

    /// <summary>The app the host is running, as of the last refresh or start; it can be resumed or quit.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsRunning), nameof(RunningText), nameof(QuitText))]
    [NotifyCanExecuteChangedFor(nameof(QuitCommand))]
    private HostApp? _running;

    public bool IsRunning => Running is not null;

    public string RunningText => Running is { } app ? string.Format(T.Streaming_Running, app.Title) : "";

    public string QuitText => Running is { } app ? string.Format(T.Streaming_Quit, app.Title) : "";

    /// <summary>Each visit rereads the host: what runs there changes while the page is away.</summary>
    public override void OnActivated()
    {
        if (Paired is not null && !IsBusy)
            _ = RefreshAsync();
    }

    private bool CanPair() => !IsBusy && Paired is null && Pin is null && !string.IsNullOrWhiteSpace(Address);

    [RelayCommand(CanExecute = nameof(CanPair))]
    private async Task PairAsync()
    {
        var address = Address.Trim();
        // Four digits, as the host's PIN page takes them.
        Pin = RandomNumberGenerator.GetInt32(0, 10000).ToString("D4");
        Say(null);
        _pairing = new CancellationTokenSource();
        var link = _connect(address, null);
        try
        {
            var info = await link.GetInfoAsync(_pairing.Token);
            await link.PairAsync(Pin, Environment.MachineName, _pairing.Token);
            var host = new PairedHost(address, string.IsNullOrEmpty(info.Name) ? address : info.Name,
                link.ServerCertificate!.ExportCertificatePem());
            _hosts.Save(host);
            Replace(link);
            Paired = host;
            Pin = null;
            await RefreshAsync();
        }
        catch (OperationCanceledException) when (_pairing.IsCancellationRequested)
        {
            link.Dispose();
            Pin = null;
        }
        catch (Exception e)
        {
            link.Dispose();
            Pin = null;
            Say(t => string.Format(t.Streaming_PairFailed, e.Message));
        }
    }

    [RelayCommand]
    private void CancelPairing() => _pairing?.Cancel();

    private bool CanUseHost() => !IsBusy && Paired is not null;

    [RelayCommand(CanExecute = nameof(CanUseHost))]
    private async Task RefreshAsync()
    {
        if (Paired is not { } host)
            return;
        IsBusy = true;
        try
        {
            var link = Link(host);
            var apps = await link.GetAppsAsync();
            var info = await link.GetInfoAsync();
            Apps.Clear();
            foreach (var app in apps)
                Apps.Add(app);
            HasNoApps = Apps.Count == 0;
            Running = info.CurrentGame == 0 ? null : apps.FirstOrDefault(a => a.Id == info.CurrentGame);
            Say(null);
        }
        catch (Exception e)
        {
            Say(t => string.Format(t.Streaming_CouldNotReach, host.Address, e.Message));
        }
        finally
        {
            IsBusy = false;
        }
    }

    [RelayCommand(CanExecute = nameof(CanUseHost))]
    private async Task PlayAsync(HostApp? app)
    {
        if (app is null || Paired is not { } host)
            return;
        var ffmpeg = _findFfmpeg();
        if (ffmpeg.Libraries is null)
        {
            // Nothing is started on the host: the page says where to get FFmpeg.
            _services.Navigation.Push(new StreamPlayerViewModel(_services, app.Title, ffmpeg,
                Channel.CreateUnbounded<VideoFrame>().Reader));
            return;
        }
        if (Running is { } running && running.Id != app.Id)
        {
            // The host runs one app at a time; quitting the other is the person's choice.
            Say(t => string.Format(t.Streaming_OtherRunning, running.Title));
            return;
        }
        IsBusy = true;
        Say(t => string.Format(t.Streaming_Starting, app.Title));
        try
        {
            var stream = await Link(host).StartAsync(app, resume: Running is not null);
            Running = app;
            Say(null);
            _services.Navigation.Push(OpenStream(app.Title, ffmpeg, stream));
        }
        catch (Exception e)
        {
            Say(t => string.Format(t.Streaming_CouldNotStart, app.Title, e.Message));
        }
        finally
        {
            IsBusy = false;
        }
    }

    private bool CanQuit() => !IsBusy && Running is not null;

    [RelayCommand(CanExecute = nameof(CanQuit))]
    private async Task QuitAsync()
    {
        if (Paired is not { } host || Running is not { } running)
            return;
        IsBusy = true;
        try
        {
            await Link(host).QuitAsync();
            Running = null;
            Say(null);
        }
        catch (Exception e)
        {
            Say(t => string.Format(t.Streaming_CouldNotReach, host.Address, e.Message));
        }
        finally
        {
            IsBusy = false;
        }
    }

    [RelayCommand]
    private void Forget()
    {
        if (Paired is not { } host)
            return;
        _hosts.Forget(host.Address);
        Replace(null);
        Paired = null;
        Running = null;
        Apps.Clear();
        HasNoApps = false;
        Say(null);
    }

    private IHostLink Link(PairedHost host) => _link ??= _connect(host.Address, host.ServerCertificate());

    private void Replace(IHostLink? link)
    {
        _link?.Dispose();
        _link = link;
    }
}
