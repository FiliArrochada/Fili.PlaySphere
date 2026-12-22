using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Avalonia.Controls;
using Avalonia.Platform.Storage;

namespace Fili.PlaySphere.Services;

public sealed record PickedFile(string FileName, byte[] Data);

/// <summary>
/// Outcome of a folder pick. Cancelling is not an error, so it is reported
/// separately from "a folder was chosen but has no usable local path".
/// </summary>
public sealed record PickedFolder(string? Path, bool Cancelled)
{
    public static PickedFolder Cancel() => new(null, true);
    public static PickedFolder NotLocal() => new(null, false);
    public static PickedFolder At(string path) => new(path, false);

    public bool IsUsable => !Cancelled && !string.IsNullOrEmpty(Path);
}

public interface IFilePickerService
{
    /// <summary>Open a ROM file via the platform picker; null when cancelled.</summary>
    Task<PickedFile?> PickRomAsync(IReadOnlyList<string> extensions);

    /// <summary>Pick a folder (game library / offline installs).</summary>
    Task<PickedFolder> PickFolderAsync(string title);
}

/// <summary>
/// Wraps Avalonia's StorageProvider (works on desktop, mobile and browser).
/// The shell view hands over its TopLevel once the visual tree exists.
/// </summary>
public class FilePickerService : IFilePickerService
{
    private readonly Localizer _localizer;

    public FilePickerService(Localizer localizer) => _localizer = localizer;

    public TopLevel? TopLevel { get; set; }

    public async Task<PickedFile?> PickRomAsync(IReadOnlyList<string> extensions)
    {
        var provider = TopLevel?.StorageProvider;
        if (provider == null || !provider.CanOpen)
            return null;

        var t = _localizer.Current;
        var patterns = extensions.Select(e => "*" + e).ToList();
        var all = FilePickerFileTypes.All;
        var files = await provider.OpenFilePickerAsync(new FilePickerOpenOptions
        {
            Title = t.Files_OpenRom,
            AllowMultiple = false,
            FileTypeFilter = new[]
            {
                new FilePickerFileType(t.Files_GameRoms) { Patterns = patterns },
                // Avalonia's own "All" filter, under the UI language's name.
                new FilePickerFileType(t.Common_All)
                {
                    Patterns = all.Patterns,
                    MimeTypes = all.MimeTypes,
                    AppleUniformTypeIdentifiers = all.AppleUniformTypeIdentifiers,
                }
            }
        });

        if (files.Count == 0)
            return null;

        var file = files[0];
        await using var stream = await file.OpenReadAsync();
        using var memory = new MemoryStream();
        await stream.CopyToAsync(memory);
        return new PickedFile(file.Name, memory.ToArray());
    }

    public async Task<PickedFolder> PickFolderAsync(string title)
    {
        var provider = TopLevel?.StorageProvider;
        if (provider == null)
            return PickedFolder.NotLocal();

        var folders = await provider.OpenFolderPickerAsync(new FolderPickerOpenOptions
        {
            Title = title,
            AllowMultiple = false
        });

        // No selection means the user dismissed the dialog — not a failure.
        if (folders.Count == 0)
            return PickedFolder.Cancel();

        // A local path is required to scan the tree; sandboxed URIs can't be walked.
        var path = folders[0].TryGetLocalPath();
        return string.IsNullOrEmpty(path) ? PickedFolder.NotLocal() : PickedFolder.At(path);
    }
}
