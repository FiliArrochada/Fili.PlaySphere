using System.Buffers.Binary;
using System.Diagnostics;
using System.Net;
using System.Net.Sockets;
using System.Threading.Channels;

namespace Fili.PlaySphere.Streaming;

/// <summary>
/// A client end of ENet 1.3's wire protocol, just enough for a host's control stream: one peer,
/// the connect handshake, acknowledgements, retransmission, keep-alive pings, and reliable
/// packets (fragmented ones included) in order on every channel. Integers on the wire are
/// big-endian except the connect id, which is opaque. No checksums or compression: no host uses
/// them. Written from ENet's MIT-licensed protocol definition.
/// </summary>
public sealed class EnetPeer : IAsyncDisposable
{
    private const byte Acknowledge = 1, Connect = 2, VerifyConnect = 3, Disconnect = 4, Ping = 5,
        SendReliable = 6, SendUnreliable = 7, SendFragment = 8, SendUnsequenced = 9,
        BandwidthLimit = 10, ThrottleConfigure = 11, SendUnreliableFragment = 12;
    private const byte FlagAcknowledge = 0x80;
    private const byte PeerLevel = 0xFF;
    private const int Mtu = 1392;

    private static readonly int[] CommandSizes = [0, 8, 48, 44, 8, 4, 6, 8, 24, 8, 12, 16, 24];

    private readonly UdpClient _udp;
    private readonly IPEndPoint _host;
    private readonly Stopwatch _clock = Stopwatch.StartNew();
    private readonly object _gate = new();
    private readonly List<InFlight> _inFlight = new();
    private readonly List<(byte Channel, ushort Seq, ushort SentTime)> _pendingAcks = new();
    private readonly Channel<(byte Channel, byte[] Data)> _received = System.Threading.Channels.Channel.CreateUnbounded<(byte, byte[])>();
    private readonly CancellationTokenSource _stop = new();
    private readonly TaskCompletionSource _connected = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private readonly byte[] _connectId = System.Security.Cryptography.RandomNumberGenerator.GetBytes(4);
    private readonly ushort[] _outgoingSeq = new ushort[256];
    private readonly ushort[] _incomingSeq = new ushort[256];
    private readonly Dictionary<(byte, ushort), byte[]> _waiting = new();
    private readonly Dictionary<(byte, ushort), Fragments> _fragments = new();

    private ushort _peerLevelSeq;
    private ushort _hostPeerId = 0xFFF;
    private int _outgoingSession;
    private long _lastSend;
    private Task? _receiveLoop, _serviceLoop;

    private EnetPeer(IPEndPoint host)
    {
        _host = host;
        _udp = new UdpClient(host.AddressFamily);
        _udp.Connect(host);
    }

    /// <summary>Packets the host sent, as (channel, payload), in order per channel.</summary>
    public ChannelReader<(byte Channel, byte[] Data)> Received => _received.Reader;

    public bool IsConnected => _connected.Task.IsCompletedSuccessfully && !_stop.IsCancellationRequested;

    /// <summary>Connects to <paramref name="host"/>; <paramref name="data"/> is the connect command's application value.</summary>
    public static async Task<EnetPeer> ConnectAsync(IPEndPoint host, uint data, int channels, TimeSpan timeout, CancellationToken cancel = default)
    {
        var peer = new EnetPeer(host);
        peer._receiveLoop = Task.Run(peer.ReceiveLoopAsync);
        peer._serviceLoop = Task.Run(peer.ServiceLoopAsync);

        var connect = new byte[48];
        connect[0] = Connect | FlagAcknowledge;
        connect[1] = PeerLevel;
        lock (peer._gate)
            BinaryPrimitives.WriteUInt16BigEndian(connect.AsSpan(2), ++peer._peerLevelSeq);
        BinaryPrimitives.WriteUInt16BigEndian(connect.AsSpan(4), 0); // our peer id
        connect[6] = 0xFF; // session ids: let the host choose
        connect[7] = 0xFF;
        BinaryPrimitives.WriteUInt32BigEndian(connect.AsSpan(8), Mtu);
        BinaryPrimitives.WriteUInt32BigEndian(connect.AsSpan(12), 65536);
        BinaryPrimitives.WriteUInt32BigEndian(connect.AsSpan(16), (uint)channels);
        BinaryPrimitives.WriteUInt32BigEndian(connect.AsSpan(28), 5000); // throttle interval
        BinaryPrimitives.WriteUInt32BigEndian(connect.AsSpan(32), 2);    // acceleration
        BinaryPrimitives.WriteUInt32BigEndian(connect.AsSpan(36), 2);    // deceleration
        peer._connectId.CopyTo(connect, 40);
        BinaryPrimitives.WriteUInt32BigEndian(connect.AsSpan(44), data);
        peer.SendReliableCommand(connect, PeerLevel);

        using var limit = CancellationTokenSource.CreateLinkedTokenSource(cancel);
        limit.CancelAfter(timeout);
        try
        {
            await peer._connected.Task.WaitAsync(limit.Token);
        }
        catch
        {
            await peer.DisposeAsync();
            throw;
        }
        return peer;
    }

    /// <summary>Sends <paramref name="payload"/> reliably on <paramref name="channel"/>.</summary>
    public void Send(byte[] payload, byte channel = 0)
    {
        if (payload.Length > Mtu - 4 - 24)
            throw new ArgumentException("Control messages are small; fragmenting a send is not supported.", nameof(payload));
        var command = new byte[6 + payload.Length];
        command[0] = SendReliable | FlagAcknowledge;
        command[1] = channel;
        lock (_gate)
            BinaryPrimitives.WriteUInt16BigEndian(command.AsSpan(2), ++_outgoingSeq[channel]);
        BinaryPrimitives.WriteUInt16BigEndian(command.AsSpan(4), (ushort)payload.Length);
        payload.CopyTo(command, 6);
        SendReliableCommand(command, channel);
    }

    private void SendReliableCommand(byte[] command, byte channel)
    {
        var seq = BinaryPrimitives.ReadUInt16BigEndian(command.AsSpan(2));
        lock (_gate)
            _inFlight.Add(new InFlight(channel, seq, command) { FirstSent = Now, SentAt = Now, Timeout = 200 });
        Transmit([command]);
    }

    private long Now => _clock.ElapsedMilliseconds;

    private void Transmit(IReadOnlyList<byte[]> commands)
    {
        var length = 4 + commands.Sum(c => c.Length);
        var datagram = new byte[length];
        ushort peerWord;
        lock (_gate)
            peerWord = (ushort)(_hostPeerId | (_hostPeerId == 0xFFF ? 0 : _outgoingSession << 12) | 0x8000);
        BinaryPrimitives.WriteUInt16BigEndian(datagram, peerWord);
        BinaryPrimitives.WriteUInt16BigEndian(datagram.AsSpan(2), (ushort)Now);
        var offset = 4;
        foreach (var command in commands)
        {
            command.CopyTo(datagram, offset);
            offset += command.Length;
        }
        _lastSend = Now;
        try
        {
            _udp.Send(datagram, datagram.Length);
        }
        catch (SocketException)
        {
            // the host is gone; the service loop times the peer out
        }
    }

    private async Task ReceiveLoopAsync()
    {
        while (!_stop.IsCancellationRequested)
        {
            UdpReceiveResult result;
            try
            {
                result = await _udp.ReceiveAsync(_stop.Token);
            }
            catch (OperationCanceledException)
            {
                return;
            }
            catch (SocketException)
            {
                continue; // a port-unreachable from an earlier send
            }
            Handle(result.Buffer);
        }
    }

    private void Handle(byte[] datagram)
    {
        if (datagram.Length < 2)
            return;
        var peerWord = BinaryPrimitives.ReadUInt16BigEndian(datagram);
        var hasSentTime = (peerWord & 0x8000) != 0;
        if ((peerWord & 0x4000) != 0)
            return; // compressed: no host uses it
        var offset = hasSentTime ? 4 : 2;
        ushort sentTime = hasSentTime && datagram.Length >= 4 ? BinaryPrimitives.ReadUInt16BigEndian(datagram.AsSpan(2)) : (ushort)0;

        while (offset + 4 <= datagram.Length)
        {
            var number = datagram[offset] & 0x0F;
            if (number == 0 || number >= CommandSizes.Length)
                break;
            var size = CommandSizes[number];
            if (offset + size > datagram.Length)
                break;
            var command = datagram.AsSpan(offset, size);
            var payloadLength = number switch
            {
                SendReliable => BinaryPrimitives.ReadUInt16BigEndian(command[4..]),
                SendUnreliable or SendUnsequenced => BinaryPrimitives.ReadUInt16BigEndian(command[6..]),
                SendFragment or SendUnreliableFragment => BinaryPrimitives.ReadUInt16BigEndian(command[6..]),
                _ => 0,
            };
            if (offset + size + payloadLength > datagram.Length)
                break;
            var payload = datagram.AsSpan(offset + size, payloadLength).ToArray();
            var channel = command[1];
            var seq = BinaryPrimitives.ReadUInt16BigEndian(command[2..]);
            var wantsAck = (datagram[offset] & FlagAcknowledge) != 0;

            switch (number)
            {
                case Acknowledge:
                    var acked = BinaryPrimitives.ReadUInt16BigEndian(command[4..]);
                    lock (_gate)
                        _inFlight.RemoveAll(f => f.Channel == channel && f.Seq == acked);
                    break;
                case VerifyConnect:
                    lock (_gate)
                    {
                        if (!command.Slice(40, 4).SequenceEqual(_connectId))
                            break;
                        _hostPeerId = (ushort)(BinaryPrimitives.ReadUInt16BigEndian(command[4..]) & 0xFFF);
                        _outgoingSession = command[7] & 3;
                        _inFlight.RemoveAll(f => f.Channel == PeerLevel && f.Seq == 1);
                    }
                    _connected.TrySetResult();
                    break;
                case Disconnect:
                    _stop.Cancel();
                    _received.Writer.TryComplete();
                    break;
                case SendReliable:
                    DeliverReliable(channel, seq, payload);
                    break;
                case SendFragment:
                    ReceiveFragment(channel, seq, command, payload);
                    break;
                case SendUnreliable or SendUnsequenced:
                    _received.Writer.TryWrite((channel, payload));
                    break;
            }
            if (wantsAck && hasSentTime)
                lock (_gate)
                    _pendingAcks.Add((channel, seq, sentTime));
            offset += size + payloadLength;
        }
        FlushAcks();
    }

    private void DeliverReliable(byte channel, ushort seq, byte[] payload)
    {
        lock (_gate)
        {
            var ahead = (ushort)(seq - _incomingSeq[channel]);
            if (ahead == 0 || ahead >= 4096)
                return; // a duplicate: acked, not delivered again
            _waiting[(channel, seq)] = payload;
            while (_waiting.Remove((channel, (ushort)(_incomingSeq[channel] + 1)), out var next))
            {
                _incomingSeq[channel]++;
                if (next.Length > 0)
                    _received.Writer.TryWrite((channel, next));
            }
        }
    }

    private void ReceiveFragment(byte channel, ushort seq, ReadOnlySpan<byte> command, byte[] payload)
    {
        var start = BinaryPrimitives.ReadUInt16BigEndian(command[4..]);
        var count = BinaryPrimitives.ReadUInt32BigEndian(command[8..]);
        var number = BinaryPrimitives.ReadUInt32BigEndian(command[12..]);
        var total = BinaryPrimitives.ReadUInt32BigEndian(command[16..]);
        var at = BinaryPrimitives.ReadUInt32BigEndian(command[20..]);
        if (number >= count || at >= total || at + payload.Length > total || total > 1 << 20)
            return;
        byte[]? whole = null;
        lock (_gate)
        {
            if (!_fragments.TryGetValue((channel, start), out var parts))
                _fragments[(channel, start)] = parts = new Fragments(new byte[total], count);
            if (parts.Seen.Add(number))
                payload.CopyTo(parts.Buffer, at);
            if (parts.Seen.Count == count)
            {
                _fragments.Remove((channel, start));
                whole = parts.Buffer;
            }
        }
        // Each fragment holds its own reliable seq: the one that completes the packet carries it,
        // the others are empty placeholders, so ordering on the channel still holds.
        DeliverReliable(channel, seq, whole ?? []);
    }

    private void FlushAcks()
    {
        List<byte[]> acks;
        lock (_gate)
        {
            if (_pendingAcks.Count == 0)
                return;
            acks = _pendingAcks.Select(a =>
            {
                var ack = new byte[8];
                ack[0] = Acknowledge;
                ack[1] = a.Channel;
                BinaryPrimitives.WriteUInt16BigEndian(ack.AsSpan(2), a.Seq);
                BinaryPrimitives.WriteUInt16BigEndian(ack.AsSpan(4), a.Seq);
                BinaryPrimitives.WriteUInt16BigEndian(ack.AsSpan(6), a.SentTime);
                return ack;
            }).ToList();
            _pendingAcks.Clear();
        }
        foreach (var batch in acks.Chunk(100))
            Transmit(batch);
    }

    private async Task ServiceLoopAsync()
    {
        while (!_stop.IsCancellationRequested)
        {
            try
            {
                await Task.Delay(20, _stop.Token);
            }
            catch (OperationCanceledException)
            {
                return;
            }
            var now = Now;
            List<byte[]> resend = new();
            var timedOut = false;
            lock (_gate)
            {
                foreach (var f in _inFlight)
                {
                    if (now - f.SentAt < f.Timeout)
                        continue;
                    if (now - f.FirstSent > 30000)
                        timedOut = true;
                    f.SentAt = now;
                    f.Timeout = Math.Min(f.Timeout * 2, 6000);
                    resend.Add(f.Command);
                }
            }
            if (timedOut)
            {
                _stop.Cancel();
                _received.Writer.TryComplete(new TimeoutException("The host stopped answering."));
                _connected.TrySetException(new TimeoutException("The host did not answer the connect."));
                return;
            }
            foreach (var command in resend)
                Transmit([command]);
            if (IsConnected && now - _lastSend >= 500)
            {
                var ping = new byte[4];
                ping[0] = Ping | FlagAcknowledge;
                ping[1] = PeerLevel;
                lock (_gate)
                    BinaryPrimitives.WriteUInt16BigEndian(ping.AsSpan(2), ++_peerLevelSeq);
                SendReliableCommand(ping, PeerLevel);
            }
        }
    }

    public async ValueTask DisposeAsync()
    {
        if (IsConnected)
        {
            var bye = new byte[8];
            bye[0] = Disconnect | 0x40; // unsequenced: no answer awaited
            bye[1] = PeerLevel;
            Transmit([bye]);
        }
        _stop.Cancel();
        _received.Writer.TryComplete();
        foreach (var loop in new[] { _receiveLoop, _serviceLoop })
            if (loop is not null)
                await loop.ConfigureAwait(false);
        _udp.Dispose();
        _stop.Dispose();
    }

    private sealed class InFlight(byte channel, ushort seq, byte[] command)
    {
        public byte Channel { get; } = channel;
        public ushort Seq { get; } = seq;
        public byte[] Command { get; } = command;
        public long FirstSent { get; init; }
        public long SentAt { get; set; }
        public long Timeout { get; set; }
    }

    private sealed record Fragments(byte[] Buffer, uint Count)
    {
        public HashSet<uint> Seen { get; } = new();
    }
}
