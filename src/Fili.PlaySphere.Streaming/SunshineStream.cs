using System.Net;
using System.Net.Sockets;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Channels;

namespace Fili.PlaySphere.Streaming;

/// <summary>What to ask the host for. H.264, SDR, stereo; plain video and audio, as on a LAN.</summary>
public sealed record StreamSettings(int Width = 1280, int Height = 720, int Fps = 60, int BitrateKbps = 10000);

/// <summary>
/// One running stream from a paired host: launches the app, runs the RTSP setup, holds the
/// encrypted control channel and turns the video datagrams into frames. Disposing leaves the
/// stream; the app keeps running on the host until <see cref="SunshineHost.CancelAsync"/>.
/// </summary>
public sealed class SunshineStream : IAsyncDisposable
{
    private const ushort RequestIdr = 0x0302, StartB = 0x0307, Ping = 0x0200;

    private readonly EnetPeer _control;
    private readonly ControlCipher _cipher;
    private readonly UdpClient _video;
    private readonly IPEndPoint _videoEnd;
    private readonly string? _pingPayload;
    private readonly CancellationTokenSource _stop = new();
    private readonly Channel<VideoFrame> _frames = Channel.CreateBounded<VideoFrame>(new BoundedChannelOptions(8) { FullMode = BoundedChannelFullMode.DropOldest });
    private readonly List<Task> _loops = new();
    private long _lastIdrRequest;

    private SunshineStream(EnetPeer control, ControlCipher cipher, UdpClient video, IPEndPoint videoEnd, string? pingPayload)
    {
        _control = control;
        _cipher = cipher;
        _video = video;
        _videoEnd = videoEnd;
        _pingPayload = pingPayload;
    }

    /// <summary>Whole frames in order; old ones are dropped if the reader falls behind.</summary>
    public ChannelReader<VideoFrame> Frames => _frames.Reader;

    /// <summary>Loss and repair counts.</summary>
    public VideoDepacketizer Video { get; } = new();

    /// <summary>Sees each video datagram before reassembly; false drops it. For loss tests and diagnostics.</summary>
    public Func<byte[], bool>? PacketFilter { get; set; }

    /// <summary>Messages the host sent on the control channel, as (type, body).</summary>
    public event Action<ushort, byte[]>? ControlMessage;

    /// <param name="resume">Join the app the host is already running rather than launch it.</param>
    public static async Task<SunshineStream> StartAsync(SunshineHost host, string address, int appId, StreamSettings settings,
        CancellationToken cancel = default, bool resume = false)
    {
        var key = RandomNumberGenerator.GetBytes(16);
        var url = await host.LaunchAsync(appId, settings.Width, settings.Height, settings.Fps, key, RandomNumberGenerator.GetInt32(int.MaxValue), cancel, resume);
        var hostAddress = (await Dns.GetHostAddressesAsync(address, cancel)).First(a => a.AddressFamily == AddressFamily.InterNetwork);

        // The host's URL may hold a token rather than an address: connect to the real one.
        var rtsp = new RtspClient(hostAddress.ToString(), url.Port, url.Host);
        var root = $"rtsp://{url.Host}:{url.Port}";
        await Expect(rtsp.SendAsync("OPTIONS", root, cancel: cancel));
        var describe = await Expect(rtsp.SendAsync("DESCRIBE", root, headers: [("Accept", "application/sdp")], cancel: cancel));
        (string, string)[] transport = [("Transport", "unicast;X-GS-ClientPort=50000-50001"), ("If-Modified-Since", "Thu, 01 Jan 1970 00:00:00 GMT")];
        await Expect(rtsp.SendAsync("SETUP", "streamid=audio/0/0", headers: transport, cancel: cancel));
        var video = await Expect(rtsp.SendAsync("SETUP", "streamid=video/0/0", headers: transport, cancel: cancel));
        var control = await Expect(rtsp.SendAsync("SETUP", "streamid=control/0/0", headers: transport, cancel: cancel));
        await Expect(rtsp.SendAsync("ANNOUNCE", "streamid=control/13/0", Sdp.Announce(settings, Sdp.EncryptionSupported(describe.Body), hostAddress.ToString()), cancel: cancel));
        await Expect(rtsp.SendAsync("PLAY", "/", cancel: cancel));

        var videoSocket = new UdpClient(new IPEndPoint(IPAddress.Any, 0));
        videoSocket.Client.ReceiveBufferSize = 8 << 20;
        var connectData = uint.TryParse(control.Header("X-SS-Connect-Data"), out var data) ? data : 0;
        EnetPeer peer;
        try
        {
            peer = await EnetPeer.ConnectAsync(new IPEndPoint(hostAddress, Sdp.ServerPort(control)), connectData, 0x30, TimeSpan.FromSeconds(10), cancel);
        }
        catch
        {
            videoSocket.Dispose();
            throw;
        }
        var stream = new SunshineStream(peer, new ControlCipher(key), videoSocket, new IPEndPoint(hostAddress, Sdp.ServerPort(video)), video.Header("X-SS-Ping-Payload"));
        stream.Send(RequestIdr, [0, 0]);
        stream.Send(StartB, [0]); // the host starts the streams on this
        stream._loops.Add(Task.Run(stream.PingLoopAsync));
        stream._loops.Add(Task.Run(stream.ControlLoopAsync));
        stream._loops.Add(Task.Run(stream.VideoLoopAsync));
        return stream;
    }

    private static async Task<RtspResponse> Expect(Task<RtspResponse> request)
    {
        var response = await request;
        return response.Status == 200 ? response : throw new HostException($"The host refused the stream's setup (RTSP {response.Status}).");
    }

    /// <summary>Asks the host for a key frame (after loss, the next frame decodes cleanly).</summary>
    public void RequestKeyFrame()
    {
        var now = Environment.TickCount64;
        if (now - Interlocked.Read(ref _lastIdrRequest) < 200)
            return;
        Interlocked.Exchange(ref _lastIdrRequest, now);
        Send(RequestIdr, [0, 0]);
    }

    private void Send(ushort type, byte[] body)
    {
        lock (_cipher)
            _control.Send(_cipher.Seal(type, body));
    }

    private async Task PingLoopAsync()
    {
        uint n = 0;
        var tick = 0;
        while (!_stop.IsCancellationRequested && _control.IsConnected)
        {
            Send(Ping, [4, 0, 0, 0, 0, 0, 0, 0]);
            if (tick++ % 5 == 0)
            {
                // From the socket the video arrives on: the host streams to where this comes from.
                var ping = _pingPayload is null ? "PING"u8.ToArray()
                    : Encoding.ASCII.GetBytes(_pingPayload).Concat(BitConverter.GetBytes(n++)).ToArray();
                try { await _video.SendAsync(ping, _videoEnd); } catch (SocketException) { }
            }
            try { await Task.Delay(100, _stop.Token); } catch (OperationCanceledException) { }
        }
    }

    private async Task ControlLoopAsync()
    {
        try
        {
            await foreach (var (_, data) in _control.Received.ReadAllAsync(_stop.Token))
                if (_cipher.Open(data) is { } message)
                    ControlMessage?.Invoke(message.Type, message.Body);
        }
        catch (OperationCanceledException) { }
        catch (TimeoutException) { }
        _frames.Writer.TryComplete();
    }

    private async Task VideoLoopAsync()
    {
        while (!_stop.IsCancellationRequested)
        {
            UdpReceiveResult received;
            try
            {
                received = await _video.ReceiveAsync(_stop.Token);
            }
            catch (OperationCanceledException)
            {
                break;
            }
            catch (SocketException)
            {
                continue;
            }
            if (PacketFilter is { } filter && !filter(received.Buffer))
                continue;
            if (Video.Add(received.Buffer) is not { } frame)
                continue;
            if (frame.AfterLoss && !frame.IsKeyFrame)
                RequestKeyFrame();
            _frames.Writer.TryWrite(frame);
        }
        _frames.Writer.TryComplete();
    }

    public async ValueTask DisposeAsync()
    {
        _stop.Cancel();
        await _control.DisposeAsync();
        foreach (var loop in _loops)
            await loop.ConfigureAwait(false);
        _video.Dispose();
        _cipher.Dispose();
        _stop.Dispose();
    }
}

/// <summary>The session description the client sends, and the values it reads from the host's.</summary>
internal static class Sdp
{
    /// <summary>The encryption the host offers (bit 1 control, 2 video, 4 audio); null when it says nothing.</summary>
    public static int? EncryptionSupported(string describe) =>
        describe.Split('\n').Select(l => l.Trim()).FirstOrDefault(l => l.Contains("x-ss-general.encryptionSupported:")) is { } line
        && int.TryParse(line[(line.LastIndexOf(':') + 1)..].Trim(), out var bits) ? bits : null;

    public static int ServerPort(RtspResponse setup) =>
        int.Parse((setup.Header("Transport") ?? throw new HostException("The host gave no stream port."))
            .Split("server_port=")[1].Split(';', '-')[0]);

    /// <summary>
    /// The ANNOUNCE body: the stream's size, rate and bitrate, H.264, SDR, stereo, FEC on. Of the
    /// encryption offered, only the control channel's is taken (video and audio stay plain).
    /// </summary>
    public static string Announce(StreamSettings s, int? supported, string clientAddress)
    {
        var lines = new List<string>
        {
            "v=0", $"o=android 0 14 IN IPv4 {clientAddress}", "s=NVIDIA Streaming Client",
            $"a=x-nv-video[0].clientViewportWd:{s.Width}", $"a=x-nv-video[0].clientViewportHt:{s.Height}",
            $"a=x-nv-video[0].maxFPS:{s.Fps}", "a=x-nv-video[0].packetSize:1392", "a=x-nv-video[0].rateControlMode:4",
            "a=x-nv-video[0].timeoutLengthMs:7000", "a=x-nv-video[0].framesWithInvalidRefThreshold:0",
            $"a=x-nv-video[0].initialBitrateKbps:{s.BitrateKbps}", $"a=x-nv-video[0].initialPeakBitrateKbps:{s.BitrateKbps}",
            $"a=x-nv-vqos[0].bw.minimumBitrateKbps:{s.BitrateKbps}", $"a=x-nv-vqos[0].bw.maximumBitrateKbps:{s.BitrateKbps}",
            $"a=x-ml-video.configuredBitrateKbps:{s.BitrateKbps}", "a=x-nv-vqos[0].fec.enable:1",
            "a=x-nv-vqos[0].videoQualityScoreUpdateTime:5000", "a=x-nv-vqos[0].qosTrafficType:0", "a=x-nv-aqos.qosTrafficType:0",
            "a=x-nv-general.featureFlags:135", "a=x-nv-general.useReliableUdp:13", "a=x-nv-vqos[0].fec.minRequiredFecPackets:2",
            "a=x-nv-vqos[0].drc.enable:0", "a=x-nv-general.enableRecoveryMode:0", "a=x-nv-video[0].videoEncoderSlicesPerFrame:1",
            "a=x-nv-clientSupportHevc:0", "a=x-nv-vqos[0].bitStreamFormat:0", "a=x-nv-video[0].dynamicRangeMode:0",
            "a=x-nv-video[0].maxNumReferenceFrames:1", "a=x-nv-video[0].clientRefreshRateX100:0",
            "a=x-nv-audio.surround.numChannels:2", "a=x-nv-audio.surround.channelMask:3", "a=x-nv-audio.surround.enable:0",
            "a=x-nv-audio.surround.AudioQuality:0", "a=x-nv-aqos.packetDuration:5", "a=x-nv-video[0].encoderCscMode:2",
            "a=x-ss-video[0].chromaSamplingType:0",
        };
        if (supported is { } bits)
            lines.Add($"a=x-ss-general.encryptionEnabled:{bits & 0x01}");
        lines.Add("t=0 0");
        lines.Add("m=video 47998");
        return string.Join("\r\n", lines) + "\r\n";
    }
}
