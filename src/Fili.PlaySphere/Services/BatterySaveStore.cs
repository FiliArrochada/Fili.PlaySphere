using System;
using System.IO;

namespace Fili.PlaySphere.Services;

/// <summary>
/// Persists battery-backed cartridge RAM (.sav) per ROM in the app-data
/// folder. Fail-soft: on platforms without a writable filesystem saves
/// simply stay in memory for the session.
/// </summary>
public static class BatterySaveStore
{
    private static string SaveDirectory => Path.Combine(AppConfig.ConfigDirectory, "saves");

    private static string PathFor(string romName)
    {
        var safe = Path.GetFileNameWithoutExtension(romName);
        foreach (var c in Path.GetInvalidFileNameChars())
            safe = safe.Replace(c, '_');
        return Path.Combine(SaveDirectory, safe + ".sav");
    }

    public static byte[]? Load(string romName)
    {
        try
        {
            var path = PathFor(romName);
            return File.Exists(path) ? File.ReadAllBytes(path) : null;
        }
        catch
        {
            return null;
        }
    }

    public static void Save(string romName, byte[]? data)
    {
        if (data == null || data.Length == 0)
            return;
        try
        {
            Directory.CreateDirectory(SaveDirectory);
            File.WriteAllBytes(PathFor(romName), data);
        }
        catch
        {
            // No writable filesystem: keep the save in memory only.
        }
    }
}
