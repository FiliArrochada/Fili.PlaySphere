using System;
using System.IO;

namespace Fili.PlaySphere.Services;

/// <summary>
/// The player's quick-save slot: one core snapshot per ROM, <c>&lt;rom&gt;.state</c> beside the
/// battery saves. Fail-soft like them: with no writable filesystem a save reports false.
/// </summary>
public sealed class SaveStateStore
{
    private readonly string _directory;

    /// <summary>The app-data saves folder.</summary>
    public SaveStateStore() : this(Path.Combine(AppConfig.ConfigDirectory, "saves"))
    {
    }

    public SaveStateStore(string directory) => _directory = directory;

    public string PathFor(string romName)
    {
        var safe = Path.GetFileNameWithoutExtension(romName);
        foreach (var c in Path.GetInvalidFileNameChars())
            safe = safe.Replace(c, '_');
        return Path.Combine(_directory, safe + ".state");
    }

    public bool Exists(string romName)
    {
        try
        {
            return File.Exists(PathFor(romName));
        }
        catch
        {
            return false;
        }
    }

    public byte[]? Load(string romName)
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

    public bool Save(string romName, byte[] state)
    {
        try
        {
            Directory.CreateDirectory(_directory);
            // Written beside and moved over, so a crash mid-write never leaves half a state.
            var path = PathFor(romName);
            var partial = path + ".partial";
            File.WriteAllBytes(partial, state);
            File.Move(partial, path, overwrite: true);
            return true;
        }
        catch
        {
            return false;
        }
    }
}
