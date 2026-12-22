using System.Xml;
using System.Xml.Linq;
using Xunit;

namespace Fili.PlaySphere.UnitTests;

/// <summary>
/// Icons first: a button that shows text leads with an icon (a <c>start-icon</c> beside its
/// label), so text-only buttons do not creep back. Exempt are the buttons whose text is itself
/// the choice or the glyph: filter chips, the rating stars, the on-screen pad, icon buttons
/// (initials in an avatar), the clickable cards and rows, a button holding an avatar, and the
/// sidebar's version line.
/// </summary>
public sealed class ButtonIconTests
{
    private static readonly string[] Kinds = ["Button", "SplitButton", "ToggleButton", "RepeatButton", "HyperlinkButton"];
    private static readonly string[] ExemptClasses = ["chip", "star", "pad", "icon", "sidebarWide"];

    private static string RepoRoot()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "Fili.PlaySphere.sln")))
            dir = dir.Parent;
        return dir?.FullName ?? throw new InvalidOperationException("Fili.PlaySphere.sln not found above the test output.");
    }

    internal static IEnumerable<string> TextOnlyButtons(string root)
    {
        foreach (var file in Directory.EnumerateFiles(root, "*.axaml", SearchOption.AllDirectories)
                     .Where(f => !f.Split(Path.DirectorySeparatorChar).Any(p => p is "bin" or "obj")))
        {
            foreach (var button in XDocument.Load(file, LoadOptions.SetLineInfo).Descendants().Where(e => Kinds.Contains(e.Name.LocalName)))
            {
                var classes = ((string?)button.Attribute("Classes") ?? "").Split(' ', StringSplitOptions.RemoveEmptyEntries);
                var showsText = button.Attribute("Content") is not null || button.Descendants().Any(d => d.Name.LocalName == "TextBlock");
                var exempt = classes.Intersect(ExemptClasses).Any()
                             || button.Attribute("Theme") is not null
                             || button.Descendants().Any(d => ((string?)d.Attribute("Classes") ?? "").Split(' ').Contains("avatar"));
                if (showsText && !exempt && !button.Descendants().Any(d => d.Name.LocalName == "PathIcon"))
                    yield return $"{Path.GetRelativePath(root, file)}:{((IXmlLineInfo)button).LineNumber}";
            }
        }
    }

    /// <summary>A button holding an icon is named for a screen reader, which reads no name out of a panel.</summary>
    [Fact]
    public void EveryButtonWithAnIconHasAName()
    {
        var root = Path.Combine(RepoRoot(), "src", "Fili.PlaySphere");
        var unnamed = Directory.EnumerateFiles(root, "*.axaml", SearchOption.AllDirectories)
            .Where(f => !f.Split(Path.DirectorySeparatorChar).Any(p => p is "bin" or "obj"))
            .SelectMany(file => XDocument.Load(file, LoadOptions.SetLineInfo).Descendants()
                .Where(e => Kinds.Contains(e.Name.LocalName)
                            && e.Descendants().Any(d => d.Name.LocalName == "PathIcon")
                            && !e.Attributes().Any(a => a.Name.LocalName == "AutomationProperties.Name"))
                .Select(e => $"{Path.GetRelativePath(root, file)}:{((IXmlLineInfo)e).LineNumber}"))
            .ToList();

        Assert.True(unnamed.Count == 0, "Buttons with an icon and no AutomationProperties.Name:\n" + string.Join("\n", unnamed));
    }

    [Fact]
    public void EveryButtonWithALabelLeadsWithAnIcon()
    {
        var offenders = TextOnlyButtons(Path.Combine(RepoRoot(), "src", "Fili.PlaySphere")).ToList();

        Assert.True(offenders.Count == 0, "Text-only buttons (give each a start-icon):\n" + string.Join("\n", offenders));
    }
}
