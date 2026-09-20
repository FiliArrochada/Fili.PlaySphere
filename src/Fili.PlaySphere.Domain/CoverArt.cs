using System;
using System.Linq;
using Avalonia;
using Avalonia.Media;

namespace Fili.PlaySphere.Models;

/// <summary>
/// Generates original placeholder artwork (gradient + initials) so no external
/// or copyrighted imagery is ever required.
/// </summary>
public static class CoverArt
{
    public static IBrush Gradient(string hexA, string hexB)
    {
        return new LinearGradientBrush
        {
            StartPoint = new RelativePoint(0, 0, RelativeUnit.Relative),
            EndPoint = new RelativePoint(1, 1, RelativeUnit.Relative),
            GradientStops =
            {
                new GradientStop(Color.Parse(hexA), 0),
                new GradientStop(Color.Parse(hexB), 1)
            }
        };
    }

    /// <summary>Up to two initials from the significant words of a title.</summary>
    public static string Initials(string title)
    {
        var words = title
            .Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Where(w => w.Length > 1 || char.IsDigit(w[0]))
            .Where(w => !IsMinorWord(w))
            .ToArray();

        if (words.Length == 0)
            return title.Length > 0 ? title[..1].ToUpperInvariant() : "?";
        if (words.Length == 1)
            return words[0][..1].ToUpperInvariant();
        return string.Concat(words[0][0], words[1][0]).ToUpperInvariant();
    }

    private static bool IsMinorWord(string w) =>
        w.Equals("of", StringComparison.OrdinalIgnoreCase) ||
        w.Equals("the", StringComparison.OrdinalIgnoreCase) ||
        w.Equals("and", StringComparison.OrdinalIgnoreCase);
}
