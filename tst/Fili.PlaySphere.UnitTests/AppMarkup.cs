using System.Text.RegularExpressions;

namespace Fili.PlaySphere.UnitTests;

/// <summary>Reads the app's own .axaml sources, for tests that pin how the markup uses the theme.</summary>
internal static partial class AppMarkup
{
    public sealed record Item(string File, string Value);

    private static string RepoRoot()
    {
        var root = AppContext.BaseDirectory;
        while (!File.Exists(Path.Combine(root, "Fili.PlaySphere.sln")))
            root = Path.GetDirectoryName(root) ?? throw new DirectoryNotFoundException("repo root");
        return root;
    }

    private static IEnumerable<(string File, string Text)> Files()
    {
        var root = RepoRoot();
        var sep = Path.DirectorySeparatorChar;
        return Directory.EnumerateFiles(Path.Combine(root, "src"), "*.axaml", SearchOption.AllDirectories)
            .Where(f => !f.Contains($"{sep}obj{sep}") && !f.Contains($"{sep}bin{sep}"))
            .Select(f => (Path.GetRelativePath(root, f), File.ReadAllText(f)));
    }

    /// <summary>Every <c>Selector="…"</c> in the app's styles.</summary>
    public static IEnumerable<Item> Selectors() =>
        from file in Files()
        from Match m in SelectorAttribute().Matches(file.Text)
        select new Item(file.File, m.Groups[1].Value);

    /// <summary>Every class named in a <c>Classes="…"</c> attribute or a <c>Classes.x</c> binding.</summary>
    public static IEnumerable<Item> Classes() =>
        (from file in Files()
         from Match m in ClassesAttribute().Matches(file.Text)
         from cls in m.Groups[1].Value.Split(' ', StringSplitOptions.RemoveEmptyEntries)
         select new Item(file.File, cls))
        .Concat(
            from file in Files()
            from Match m in ConditionalClass().Matches(file.Text)
            select new Item(file.File, m.Groups[1].Value));

    /// <summary>Every file parsed as XML, for tests that look at an element's attributes and children.</summary>
    public static IEnumerable<(string File, System.Xml.Linq.XDocument Document)> Documents() =>
        Files().Select(f => (f.File, System.Xml.Linq.XDocument.Parse(f.Text)));

    [GeneratedRegex("Selector=\"([^\"]*)\"")]
    private static partial Regex SelectorAttribute();

    [GeneratedRegex("\\bClasses=\"([^\"]*)\"")]
    private static partial Regex ClassesAttribute();

    [GeneratedRegex("\\bClasses\\.([\\w-]+)=")]
    private static partial Regex ConditionalClass();
}
