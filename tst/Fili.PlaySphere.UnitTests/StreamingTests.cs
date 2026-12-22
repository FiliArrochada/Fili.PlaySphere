using System.Buffers.Binary;
using System.Net;
using System.Net.Sockets;
using System.Security.Cryptography;
using System.Text;
using Fili.PlaySphere.Streaming;
using Xunit;

namespace Fili.PlaySphere.UnitTests;

/// <summary>
/// The Sunshine client's wire formats, each checked against bytes built here independently: the
/// control stream's encryption, the RTSP dialect, the ENet handshake and acknowledgements, and the
/// pairing key. The live run against a real host is in docs/built.md.
/// </summary>
public sealed class StreamingTests
{
    private static readonly byte[] Key = Convert.FromHexString("EDF04A215C4FBEA20934120C8480D855");

    private static byte[] Nonce(uint seq, char first)
    {
        var nonce = new byte[12];
        BinaryPrimitives.WriteUInt32LittleEndian(nonce, seq);
        nonce[10] = (byte)first;
        nonce[11] = (byte)'C';
        return nonce;
    }

    [Fact]
    public void AControlMessageIsFramedAndSealedForTheHost()
    {
        using var cipher = new ControlCipher(Key);
        cipher.Seal(0x0302, [0, 0]);
        var packet = cipher.Seal(0x0307, [0]);

        Assert.Equal([0x01, 0x00], packet[..2]);
        Assert.Equal(packet.Length - 4, BinaryPrimitives.ReadUInt16LittleEndian(packet.AsSpan(2)));
        Assert.Equal(1u, BinaryPrimitives.ReadUInt32LittleEndian(packet.AsSpan(4)));
        var plain = new byte[packet.Length - 24];
        using var gcm = new AesGcm(Key, 16);
        gcm.Decrypt(Nonce(1, 'C'), packet.AsSpan(24), packet.AsSpan(8, 16), plain);
        Assert.Equal(Convert.FromHexString("0703010000"), plain);
    }

    [Fact]
    public void AControlMessageFromTheHostOpensAndATamperedOneDoesNot()
    {
        var plain = Convert.FromHexString("0E01030001AABB");
        var packet = new byte[24 + plain.Length];
        BinaryPrimitives.WriteUInt16LittleEndian(packet, 1);
        BinaryPrimitives.WriteUInt16LittleEndian(packet.AsSpan(2), (ushort)(packet.Length - 4));
        BinaryPrimitives.WriteUInt32LittleEndian(packet.AsSpan(4), 7);
        using (var gcm = new AesGcm(Key, 16))
            gcm.Encrypt(Nonce(7, 'H'), plain, packet.AsSpan(24), packet.AsSpan(8, 16));
        using var cipher = new ControlCipher(Key);

        var message = cipher.Open(packet);

        Assert.NotNull(message);
        Assert.Equal(0x010e, message.Value.Type);
        Assert.Equal(Convert.FromHexString("01AABB"), message.Value.Body);
        packet[^1] ^= 1;
        Assert.Null(cipher.Open(packet));
    }

    [Fact]
    public async Task AnRtspRequestSpeaksTheHostsDialect()
    {
        using var listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start();
        var port = ((IPEndPoint)listener.LocalEndpoint).Port;
        var server = Task.Run(async () =>
        {
            using var socket = await listener.AcceptTcpClientAsync();
            var stream = socket.GetStream();
            var buffer = new byte[4096];
            var read = await stream.ReadAsync(buffer);
            await stream.WriteAsync("RTSP/1.0 200 OK\r\nCSeq: 1\r\nsession: DEADBEEFCAFE;timeout = 90\r\ntransport: server_port=47999\r\n\r\n"u8.ToArray());
            return Encoding.ASCII.GetString(buffer, 0, read);
        });
        var client = new RtspClient("127.0.0.1", port, "10.1.2.3");

        var response = await client.SendAsync("ANNOUNCE", "streamid=control/13/0", "v=0\r\n");
        var request = await server;

        var lines = request.Split("\r\n");
        Assert.Equal("ANNOUNCE streamid=control/13/0 RTSP/1.0", lines[0]);
        Assert.Equal("CSeq: 1", lines[1]);
        Assert.Contains("Host: 10.1.2.3", lines);
        var blank = Array.IndexOf(lines, "");
        Assert.Equal("Content-length: 5", lines[blank - 1]);
        Assert.EndsWith("\r\n\r\nv=0\r\n", request);
        Assert.Equal(200, response.Status);
        Assert.Equal("server_port=47999", response.Header("Transport"));
        Assert.Equal("DEADBEEFCAFE", client.Session);
    }

    [Fact]
    public async Task AnEnetPeerConnectsReceivesInOrderAndAcknowledges()
    {
        using var host = new UdpClient(new IPEndPoint(IPAddress.Loopback, 0));
        var hostEnd = (IPEndPoint)host.Client.LocalEndPoint!;
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(10));

        var connecting = EnetPeer.ConnectAsync(hostEnd, 2118633871, 0x30, TimeSpan.FromSeconds(5), timeout.Token);
        var connect = await host.ReceiveAsync(timeout.Token);
        var d = connect.Buffer;
        Assert.Equal(0x8FFF, BinaryPrimitives.ReadUInt16BigEndian(d));
        Assert.Equal(0x82, d[4]);
        Assert.Equal(0xFF, d[5]);
        Assert.Equal(2118633871u, BinaryPrimitives.ReadUInt32BigEndian(d.AsSpan(4 + 44)));

        var verify = new byte[4 + 44];
        BinaryPrimitives.WriteUInt16BigEndian(verify, 0x8000);
        verify[4] = 0x83;
        verify[5] = 0xFF;
        BinaryPrimitives.WriteUInt16BigEndian(verify.AsSpan(6), 1);
        BinaryPrimitives.WriteUInt16BigEndian(verify.AsSpan(8), 5); // the host's id for this peer
        d.AsSpan(4 + 40, 4).CopyTo(verify.AsSpan(4 + 40));
        await host.SendAsync(verify, connect.RemoteEndPoint, timeout.Token);
        await using var peer = await connecting;

        // Seq 2 arrives before seq 1: delivered in order, each acknowledged with its sent time.
        foreach (var (seq, text, sentTime) in new[] { (2, "second", 0x2222), (1, "first", 0x1111) })
        {
            var payload = Encoding.ASCII.GetBytes(text);
            var datagram = new byte[4 + 6 + payload.Length];
            BinaryPrimitives.WriteUInt16BigEndian(datagram, 0x8000);
            BinaryPrimitives.WriteUInt16BigEndian(datagram.AsSpan(2), (ushort)sentTime);
            datagram[4] = 0x86;
            BinaryPrimitives.WriteUInt16BigEndian(datagram.AsSpan(6), (ushort)seq);
            BinaryPrimitives.WriteUInt16BigEndian(datagram.AsSpan(8), (ushort)payload.Length);
            payload.CopyTo(datagram, 10);
            await host.SendAsync(datagram, connect.RemoteEndPoint, timeout.Token);
        }

        Assert.Equal("first", Encoding.ASCII.GetString((await peer.Received.ReadAsync(timeout.Token)).Data));
        Assert.Equal("second", Encoding.ASCII.GetString((await peer.Received.ReadAsync(timeout.Token)).Data));
        var acked = new HashSet<(int Seq, int SentTime)>();
        while (!acked.Contains((1, 0x1111)) || !acked.Contains((2, 0x2222)))
        {
            var reply = (await host.ReceiveAsync(timeout.Token)).Buffer;
            Assert.Equal(5, BinaryPrimitives.ReadUInt16BigEndian(reply) & 0xFFF);
            for (var at = 4; at + 8 <= reply.Length && reply[at] == 0x01; at += 8)
                if (reply[at + 1] == 0)
                    acked.Add((BinaryPrimitives.ReadUInt16BigEndian(reply.AsSpan(at + 4)), BinaryPrimitives.ReadUInt16BigEndian(reply.AsSpan(at + 6))));
        }
    }

    [Fact]
    public void ThePairingKeyIsTheSaltedPinsHashCutTo16Bytes()
    {
        var salt = Convert.FromHexString("00112233445566778899AABBCCDDEEFF");
        var expected = SHA256.HashData(salt.Concat("7622"u8.ToArray()).ToArray())[..16];

        var key = PairingCrypto.DeriveKey(salt, "7622");

        Assert.Equal(expected, key);
        var block = RandomNumberGenerator.GetBytes(32);
        var sealedBlock = PairingCrypto.Encrypt(key, block);
        Assert.Equal(32, sealedBlock.Length);
        Assert.Equal(block, PairingCrypto.Decrypt(key, sealedBlock));
    }
}
