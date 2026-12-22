using System;
using System.IO;
using System.Text.Json;
using System.Text.Json.Serialization;
using Fili.PlaySphere.Stores;

namespace Fili.PlaySphere.Services;

/// <summary>The username and password of Sunshine's web UI on this machine.</summary>
public sealed record SunshineLogin(string Username, string Password);

/// <summary>
/// Remembers the Sunshine login, encrypted for the person signed in to the computer. Where the
/// platform has no protector the password is never written: it is asked for each time.
/// </summary>
public sealed class SunshineLoginStore(string directory, ISessionProtector? protector)
{
    private string FilePath => Path.Combine(directory, "sunshine-login.dat");

    public bool CanRemember => protector != null;

    /// <summary>The saved login, or null when there is none or it does not decrypt.</summary>
    public SunshineLogin? Load()
    {
        try
        {
            return protector != null && File.Exists(FilePath)
                ? JsonSerializer.Deserialize(protector.Unprotect(File.ReadAllBytes(FilePath)),
                    SunshineLoginJsonContext.Default.SunshineLogin)
                : null;
        }
        catch
        {
            return null;
        }
    }

    public void Save(SunshineLogin login)
    {
        if (protector == null)
            return;
        try
        {
            Directory.CreateDirectory(directory);
            File.WriteAllBytes(FilePath, protector.Protect(
                JsonSerializer.SerializeToUtf8Bytes(login, SunshineLoginJsonContext.Default.SunshineLogin)));
        }
        catch
        {
            // Not writable: the login is asked for again next time.
        }
    }
}

[JsonSerializable(typeof(SunshineLogin))]
internal partial class SunshineLoginJsonContext : JsonSerializerContext
{
}
