using System.Globalization;
using System.Net;
using System.Reflection;
using System.Text.RegularExpressions;
using Avalonia.Controls;
using Avalonia.Controls.Templates;
using Avalonia.VisualTree;
using Fili.PlaySphere.Models;
using Fili.PlaySphere.Services;
using Fili.PlaySphere.Translations;
using Fili.PlaySphere.Translations.Languages;
using Xunit;

namespace Fili.PlaySphere.UnitTests;

/// <summary>
/// The translations: every language complete, every key a view binds real, no literal text in a
/// view, and the views following a change of language without a restart.
/// </summary>
public sealed partial class LocalizationTests
{
    /// <summary>
    /// A second language for tests: English upper-cased, so a label that follows the switch is
    /// told from one that does not. Built as a proxy, so it never needs a member list of its own.
    /// </summary>
    public class Shouting : DispatchProxy
    {
        private static readonly English Source = new();

        public static ITranslations Create() => DispatchProxy.Create<ITranslations, Shouting>();

        protected override object? Invoke(MethodInfo? method, object?[]? args)
        {
            var value = method!.Invoke(Source, args);
            return method.Name switch
            {
                "get_Iso6392" => "xxx",
                _ => value is string text ? text.ToUpperInvariant() : value,
            };
        }
    }

    /// <summary>Text a view may write literally: the app's name, a key hint and pad letters.</summary>
    private static readonly HashSet<string> Allowed = new(StringComparer.Ordinal)
    {
        "FILIPLAY", "SPHERE", "FiliPlaySphere", "Ctrl+K", "A", "B", "Start", "Select",
    };

    private static readonly Regex LocalizedKey = new(@"\{loc:Localize\s+([A-Za-z0-9_]+)\}");
    private static readonly Regex Placeholder = new(@"\{(\d+)(?::[^}]*)?\}");
    private static readonly Regex Literal = new(
        @"\s(Text|Content|Header|PlaceholderText|Watermark|ToolTip\.Tip|Title|OnContent|OffContent|AutomationProperties\.Name|AutomationProperties\.HelpText|ActionText|Label|Message|Subtitle)=""([^""{][^""]*)""");

    private static string RepoRoot()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "Fili.PlaySphere.sln")))
            dir = dir.Parent;
        return dir?.FullName ?? throw new InvalidOperationException("Fili.PlaySphere.sln not found above the test output.");
    }

    private static IEnumerable<string> Views() =>
        Directory.EnumerateFiles(Path.Combine(RepoRoot(), "src", "Fili.PlaySphere"), "*.axaml", SearchOption.AllDirectories)
            .Where(f => !f.Split(Path.DirectorySeparatorChar).Any(p => p is "bin" or "obj"));

    private static IEnumerable<PropertyInfo> Keys() =>
        typeof(Fili.PlaySphere.Translations.Interfaces.IMessages).GetProperties().Where(p => p.PropertyType == typeof(string));

    /// <summary>Every compiled language, and the test language, so the checks run on one that is not English.</summary>
    public static TheoryData<string> Languages()
    {
        var data = new TheoryData<string>();
        foreach (var language in LanguageCache.Instances)
            data.Add(language.Iso6392);
        data.Add("xxx");
        return data;
    }

    private static ITranslations Language(string iso) => iso == "xxx" ? Shouting.Create() : LanguageCache.Find(iso)!;

    [Theory]
    [MemberData(nameof(Languages))]
    public void EveryStringIsFilledIn(string iso)
    {
        var language = Language(iso);
        var empty = Keys().Where(k => string.IsNullOrWhiteSpace((string?)k.GetValue(language))).Select(k => k.Name).ToList();
        Assert.True(empty.Count == 0, $"{language.DisplayName} has no text for: {string.Join(", ", empty)}");
    }

    [Theory]
    [MemberData(nameof(Languages))]
    public void EveryLanguageTakesTheSamePlaceholdersAsEnglish(string iso)
    {
        var language = Language(iso);
        var english = new English();
        var wrong = Keys().Where(k =>
                !Placeholders((string)k.GetValue(english)!).SetEquals(Placeholders((string)k.GetValue(language)!)))
            .Select(k => k.Name).ToList();
        Assert.True(wrong.Count == 0, $"{language.DisplayName} differs from English in the placeholders of: {string.Join(", ", wrong)}");
    }

    /// <summary>
    /// UTF-8 read as Windows-1252 and written back turns "…" into "â€¦" and "·" into "Â·": text an
    /// editor or script garbled that way still compiles, so only this sees it.
    /// </summary>
    [Theory]
    [MemberData(nameof(Languages))]
    public void NoStringIsGarbled(string iso)
    {
        var language = Language(iso);
        var garbled = Keys().Where(k =>
            {
                var text = (string)k.GetValue(language)!;
                return text.Contains('\uFFFD') || Regex.IsMatch(text, "[\u00C2\u00C3\u00E2][\u0080-\u00BF\u0152-\u2122]");
            })
            .Select(k => k.Name).ToList();
        Assert.True(garbled.Count == 0, $"{language.DisplayName} has garbled text in: {string.Join(", ", garbled)}");
    }

    [Fact]
    public void PlaceholdersCountFromZeroWithoutAGap()
    {
        var english = new English();
        var gapped = Keys().Where(k =>
        {
            var used = Placeholders((string)k.GetValue(english)!);
            return used.Count > 0 && (used.Min() != 0 || used.Max() != used.Count - 1);
        }).Select(k => k.Name).ToList();
        Assert.True(gapped.Count == 0, $"Placeholders not numbered 0..n-1 in: {string.Join(", ", gapped)}");
    }

    private static HashSet<int> Placeholders(string text) =>
        Placeholder.Matches(text).Select(m => int.Parse(m.Groups[1].Value, System.Globalization.CultureInfo.InvariantCulture)).ToHashSet();

    [Fact]
    public void EveryKeyAViewBindsIsInTheContract()
    {
        var keys = Keys().Select(k => k.Name).ToHashSet(StringComparer.Ordinal);
        var missing = Views()
            .SelectMany(f => LocalizedKey.Matches(File.ReadAllText(f)).Select(m => $"{Path.GetFileName(f)}: {m.Groups[1].Value}"))
            .Where(x => !keys.Contains(x[(x.IndexOf(": ", StringComparison.Ordinal) + 2)..]))
            .Distinct().ToList();
        Assert.True(missing.Count == 0, $"Views bind keys IMessages lacks: {string.Join(", ", missing)}");
    }

    [Fact]
    public void NoViewWritesTextLiterally()
    {
        var literals = Views()
            .SelectMany(f => Literal.Matches(File.ReadAllText(f))
                .Select(m => (File: Path.GetFileName(f), Text: WebUtility.HtmlDecode(m.Groups[2].Value))))
            .Where(x => x.Text.Any(char.IsLetter) && !Allowed.Contains(x.Text))
            .Select(x => $"{x.File}: \"{x.Text}\"").ToList();
        Assert.True(literals.Count == 0, $"Literal text in views (bind {{loc:Localize Key}}):\n{string.Join("\n", literals)}");
    }

    /// <summary>
    /// Run under an OS language the app does not ship, so only the preference can pick the
    /// language. A Brazilian tag gets European Portuguese, the nearest the app has.
    /// </summary>
    [Theory]
    [InlineData("eng", "eng")]
    [InlineData("en", "eng")]
    [InlineData("en-GB", "eng")]
    [InlineData(" EN-us ", "eng")]
    [InlineData("por", "por")]
    [InlineData("pt", "por")]
    [InlineData("pt-PT", "por")]
    [InlineData(" PT-br ", "por")]
    public void ALanguageIsFoundByItsCodeOrTag(string preference, string expected) =>
        UnderOsLanguage("de-DE", () =>
        {
            var localizer = new Localizer();
            localizer.SetLanguage(preference);
            Assert.Equal(expected, localizer.Current.Iso6392);
        });

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("klingon")]
    [InlineData("tlh")]
    public void AnUnknownLanguageFollowsTheOs(string? preference)
    {
        UnderOsLanguage("pt-PT", () =>
        {
            var localizer = new Localizer();
            localizer.SetLanguage(preference);
            Assert.Equal("por", localizer.Current.Iso6392);
        });
        UnderOsLanguage("de-DE", () =>
        {
            var localizer = new Localizer();
            localizer.Use(Shouting.Create());
            localizer.SetLanguage(preference);
            Assert.Equal("eng", localizer.Current.Iso6392);
        });
    }

    private static void UnderOsLanguage(string culture, Action test)
    {
        var before = CultureInfo.CurrentUICulture;
        CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo(culture);
        try
        {
            test();
        }
        finally
        {
            CultureInfo.CurrentUICulture = before;
        }
    }

    private static Game InstalledGame() => new()
    {
        Id = "g", Title = "Sky Pirates", ConsoleId = "gb", ConsoleName = "Game Boy", ReleaseYear = 1995,
        Developer = "", Publisher = "", Genres = new[] { "Puzzle" }, Description = "",
        SizeMb = 1, ColorA = "#000000", ColorB = "#FFFFFF", AddedDate = DateTime.Now,
        InstallState = InstallState.Installed,
    };

    [Fact]
    public Task AnItemTemplateFollowsTheLanguageWithoutARestart() => UiThread.RunAsync(() =>
    {
        var template = (IDataTemplate)Avalonia.Application.Current!.FindResource("GameCardTemplate")!;
        var card = new ContentControl { Content = InstalledGame(), ContentTemplate = template };
        var window = new Window { Content = card, Width = 400, Height = 500 };
        window.Show();

        try
        {
            string Chip() => window.GetVisualDescendants().OfType<ContentControl>()
                .Single(c => c.Classes.Contains("success")).Content as string ?? "";
            string PlayTip() => ToolTip.GetTip(window.GetVisualDescendants().OfType<Button>()
                .Single(b => b.Classes.Contains("fab") && b.IsVisible)) as string ?? "";

            Assert.Equal("Installed", Chip());
            Assert.Equal("Play", PlayTip());

            Localizer.Instance.Use(Shouting.Create());
            Assert.Equal("INSTALLED", Chip());
            Assert.Equal("PLAY", PlayTip());
        }
        finally
        {
            Localizer.Instance.Use(LanguageCache.Default);
            window.Close();
        }
    });
}
