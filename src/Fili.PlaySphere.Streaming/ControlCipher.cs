using System.Buffers.Binary;
using System.Security.Cryptography;

namespace Fili.PlaySphere.Streaming;

/// <summary>
/// The control stream's encrypted framing (the host's "V2" scheme): every message travels as
/// type 0x0001, length, a per-direction sequence number, a 16-byte AES-128-GCM tag and the
/// ciphertext of <c>type(2) length(2) body</c>, all little-endian. The key is the session key
/// sent to <c>/launch</c>; the 12-byte nonce is the sequence number, six zero bytes, then
/// 'C','C' from the client or 'H','C' from the host. No associated data.
/// </summary>
public sealed class ControlCipher(byte[] key) : IDisposable
{
    private const ushort Encrypted = 0x0001;
    private readonly AesGcm _gcm = new(key, 16);
    private uint _sendSeq;

    /// <summary>Encrypts one message of <paramref name="type"/> with <paramref name="body"/>.</summary>
    public byte[] Seal(ushort type, ReadOnlySpan<byte> body)
    {
        var plain = new byte[4 + body.Length];
        BinaryPrimitives.WriteUInt16LittleEndian(plain, type);
        BinaryPrimitives.WriteUInt16LittleEndian(plain.AsSpan(2), (ushort)body.Length);
        body.CopyTo(plain.AsSpan(4));

        var seq = _sendSeq++;
        var packet = new byte[24 + plain.Length];
        BinaryPrimitives.WriteUInt16LittleEndian(packet, Encrypted);
        BinaryPrimitives.WriteUInt16LittleEndian(packet.AsSpan(2), (ushort)(packet.Length - 4));
        BinaryPrimitives.WriteUInt32LittleEndian(packet.AsSpan(4), seq);
        _gcm.Encrypt(Nonce(seq, fromHost: false), plain, packet.AsSpan(24), packet.AsSpan(8, 16));
        return packet;
    }

    /// <summary>Decrypts a packet from the host; null when it is not one this cipher can open.</summary>
    public (ushort Type, byte[] Body)? Open(ReadOnlySpan<byte> packet)
    {
        if (packet.Length < 28 || BinaryPrimitives.ReadUInt16LittleEndian(packet) != Encrypted
            || BinaryPrimitives.ReadUInt16LittleEndian(packet[2..]) != packet.Length - 4)
            return null;
        var seq = BinaryPrimitives.ReadUInt32LittleEndian(packet[4..]);
        var plain = new byte[packet.Length - 24];
        try
        {
            _gcm.Decrypt(Nonce(seq, fromHost: true), packet[24..], packet.Slice(8, 16), plain);
        }
        catch (AuthenticationTagMismatchException)
        {
            return null;
        }
        var type = BinaryPrimitives.ReadUInt16LittleEndian(plain);
        return (type, plain[4..]);
    }

    internal static byte[] Nonce(uint seq, bool fromHost)
    {
        var nonce = new byte[12];
        BinaryPrimitives.WriteUInt32LittleEndian(nonce, seq);
        nonce[10] = fromHost ? (byte)'H' : (byte)'C';
        nonce[11] = (byte)'C';
        return nonce;
    }

    public void Dispose() => _gcm.Dispose();
}
