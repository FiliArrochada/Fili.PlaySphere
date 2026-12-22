using System;
using System.Runtime.Versioning;
using System.Security.Cryptography;

namespace Fili.PlaySphere.Stores;

/// <summary>Encrypts the saved store sessions for the person signed in to the computer.</summary>
public interface ISessionProtector
{
    byte[] Protect(byte[] data);

    /// <summary>Decrypts what <see cref="Protect"/> wrote; throws when it cannot.</summary>
    byte[] Unprotect(byte[] data);
}

public static class SessionProtector
{
    /// <summary>
    /// The protector this platform has: DPAPI on Windows. Elsewhere none yet, and the sessions
    /// stay plain JSON (the macOS Keychain and libsecret are open work).
    /// </summary>
    public static ISessionProtector? ForThisPlatform() =>
        OperatingSystem.IsWindows() ? new DpapiSessionProtector() : null;
}

/// <summary>
/// Windows DPAPI, current-user scope: only this Windows account on this machine can decrypt,
/// and the key follows the account's password, so another user or a copied file reads nothing.
/// </summary>
[SupportedOSPlatform("windows")]
public sealed class DpapiSessionProtector : ISessionProtector
{
    // Ties the ciphertext to this app's purpose: another app's DPAPI blob will not decrypt as ours.
    private static readonly byte[] Entropy = "FiliPlaySphere.store-sessions.v1"u8.ToArray();

    public byte[] Protect(byte[] data) => ProtectedData.Protect(data, Entropy, DataProtectionScope.CurrentUser);

    public byte[] Unprotect(byte[] data) => ProtectedData.Unprotect(data, Entropy, DataProtectionScope.CurrentUser);
}
