using System;
using System.Collections.Generic;
using System.Security.Cryptography.X509Certificates;
using System.Threading;
using System.Threading.Channels;
using System.Threading.Tasks;
using Fili.PlaySphere.Streaming;

namespace Fili.PlaySphere.Services;

/// <summary>A stream a host started: its video frames, and how to end it.</summary>
public sealed record StartedStream(ChannelReader<VideoFrame> Frames, Func<ValueTask> Stop);

/// <summary>
/// What the Streaming page needs from a Sunshine host: pairing, its apps, and starting one.
/// The real one is <see cref="SunshineHostLink"/>; tests give a fake.
/// </summary>
public interface IHostLink : IDisposable
{
    /// <summary>The host's certificate once paired, to be kept for the next time.</summary>
    X509Certificate2? ServerCertificate { get; }

    Task<HostInfo> GetInfoAsync(CancellationToken cancel = default);

    /// <summary>Waits while the person types <paramref name="pin"/> into the host's PIN page.</summary>
    Task PairAsync(string pin, string deviceName, CancellationToken cancel = default);

    Task<IReadOnlyList<HostApp>> GetAppsAsync(CancellationToken cancel = default);

    /// <summary>Starts <paramref name="app"/>, or with <paramref name="resume"/> joins it while the host runs it.</summary>
    Task<StartedStream> StartAsync(HostApp app, bool resume, CancellationToken cancel = default);

    /// <summary>Quits the app the host is running.</summary>
    Task QuitAsync(CancellationToken cancel = default);
}

/// <summary>A real Sunshine host, through the app's own client (D5).</summary>
public sealed class SunshineHostLink(string address, ClientIdentity identity, X509Certificate2? pinned) : IHostLink
{
    private readonly SunshineHost _host = new(address, identity, pinned);

    public X509Certificate2? ServerCertificate => _host.ServerCertificate;

    public Task<HostInfo> GetInfoAsync(CancellationToken cancel = default) => _host.GetInfoAsync(cancel);

    public Task PairAsync(string pin, string deviceName, CancellationToken cancel = default) =>
        _host.PairAsync(pin, deviceName, cancel);

    public Task<IReadOnlyList<HostApp>> GetAppsAsync(CancellationToken cancel = default) => _host.GetAppsAsync(cancel);

    public async Task<StartedStream> StartAsync(HostApp app, bool resume, CancellationToken cancel = default)
    {
        var stream = await SunshineStream.StartAsync(_host, address, app.Id, new StreamSettings(), cancel, resume);
        // Leaving the page ends the stream only: the game keeps running on the host, to be
        // resumed or quit from the Streaming page (C25).
        return new StartedStream(stream.Frames, stream.DisposeAsync);
    }

    public Task QuitAsync(CancellationToken cancel = default) => _host.CancelAsync(cancel);

    public void Dispose() => _host.Dispose();
}
