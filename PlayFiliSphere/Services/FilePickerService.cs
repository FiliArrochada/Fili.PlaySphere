using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Avalonia.Controls;
using Avalonia.Platform.Storage;

namespace PlayFiliSphere.Services;

public sealed record PickedFile(string FileName, byte[] Data);

public interface IFilePickerService
{
    /// <summary>Open a ROM file via the platform picker; null when cancelled.</summary>
    Task<PickedFile?> PickRomAsync(IReadOnlyList<string> extensions);
}

/// <summary>
/// Wraps Avalonia's StorageProvider (works on desktop, mobile and browser).
/// The shell view hands over its TopLevel once the visual tree exists.
/// </summary>
public class FilePickerService : IFilePickerService
{
    public TopLevel? TopLevel { get; set; }

    public async Task<PickedFile?> PickRomAsync(IReadOnlyList<string> extensions)
    {
        var provider = TopLevel?.StorageProvider;
        if (provider == null || !provider.CanOpen)
            return null;

        var patterns = extensions.Select(e => "*" + e).ToList();
        var files = await provider.OpenFilePickerAsync(new FilePickerOpenOptions
        {
            Title = "Open ROM",
            AllowMultiple = false,
            FileTypeFilter = new[]
            {
                new FilePickerFileType("Game ROMs") { Patterns = patterns },
                FilePickerFileTypes.All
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
}
