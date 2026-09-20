using System;
using System.IO;
using System.Linq;

namespace Fili.PlaySphere.Stores;

/// <summary>
/// Finds artwork that already sits in a game's install folder — GOG installs ship
/// goggame-*.jpg alongside their manifest, and plain folder imports often have a
/// cover/box image. Only files whose name says they are artwork are used: picking
/// an arbitrary image would just as likely surface a screenshot or a splash frame.
/// </summary>
internal static class LocalArtwork
{
    private static readonly string[] Extensions = { ".jpg", ".jpeg", ".png" };

    private static readonly string[] ArtworkNames =
        { "cover", "box", "boxart", "poster", "folder", "capsule", "grid" };

    public static string? Find(string? installPath)
    {
        if (string.IsNullOrWhiteSpace(installPath))
            return null;

        try
        {
            if (!Directory.Exists(installPath))
                return null;

            var images = Directory
                .EnumerateFiles(installPath, "*.*", SearchOption.TopDirectoryOnly)
                .Where(f => Extensions.Contains(Path.GetExtension(f), StringComparer.OrdinalIgnoreCase))
                .ToList();
            if (images.Count == 0)
                return null;

            // GOG's own artwork, e.g. goggame-1207658930.jpg
            var gog = images.FirstOrDefault(f =>
                Path.GetFileName(f).StartsWith("goggame", StringComparison.OrdinalIgnoreCase));
            if (gog != null)
                return gog;

            return images.FirstOrDefault(f => ArtworkNames.Any(n =>
                Path.GetFileNameWithoutExtension(f).Contains(n, StringComparison.OrdinalIgnoreCase)));
        }
        catch
        {
            // Unreadable folder: no artwork, generated placeholder stays.
            return null;
        }
    }
}
