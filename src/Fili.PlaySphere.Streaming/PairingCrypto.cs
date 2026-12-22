using System.Security.Cryptography;

namespace Fili.PlaySphere.Streaming;

/// <summary>
/// The arithmetic of pairing with a PIN. The host and the client derive the same AES key from a
/// salt and the PIN the person types on the host, then each proves it knows the key and owns its
/// certificate. Written from the host side's description (Wolf's protocol docs, MIT) and a
/// permissively licensed host (Moonshine, BSD-2).
/// </summary>
public static class PairingCrypto
{
    /// <summary>The first 16 bytes of SHA-256 over the salt followed by the PIN's ASCII digits.</summary>
    public static byte[] DeriveKey(byte[] salt, string pin)
    {
        var data = new byte[salt.Length + pin.Length];
        salt.CopyTo(data, 0);
        for (var i = 0; i < pin.Length; i++)
            data[salt.Length + i] = (byte)pin[i];
        return SHA256.HashData(data)[..16];
    }

    /// <summary>AES-128 in ECB mode with no padding: every message here is a whole number of blocks.</summary>
    public static byte[] Encrypt(byte[] key, byte[] data)
    {
        using var aes = Aes.Create();
        aes.Key = key;
        return aes.EncryptEcb(data, PaddingMode.None);
    }

    public static byte[] Decrypt(byte[] key, byte[] data)
    {
        using var aes = Aes.Create();
        aes.Key = key;
        return aes.DecryptEcb(data, PaddingMode.None);
    }

    /// <summary>SHA-256 over the parts in order.</summary>
    public static byte[] Hash(params byte[][] parts)
    {
        using var sha = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        foreach (var part in parts)
            sha.AppendData(part);
        return sha.GetHashAndReset();
    }
}
