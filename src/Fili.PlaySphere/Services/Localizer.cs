using System.Collections.Generic;
using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using Fili.PlaySphere.Translations;

namespace Fili.PlaySphere.Services;

/// <summary>The language the UI is rendered in.</summary>
/// <remarks>
/// <para>
/// Views bind through <see cref="Instance"/> with <c>{loc:Localize Some_Key}</c>, so changing
/// <see cref="Current"/> raises one property change and every localized binding reads again.
/// That is why the strings hang off an object rather than being static.
/// </para>
/// <para>
/// View models take the <see cref="Localizer"/> from <c>AppServices</c> instead of reading the
/// static instance, so a test can switch language on its own instance without changing it under
/// every other test.
/// </para>
/// </remarks>
public sealed class Localizer : ObservableObject
{
    private ITranslations _current = LanguageCache.Default;

    /// <summary>The one the views bind to, and the app's <c>AppServices</c> hands out.</summary>
    public static Localizer Instance { get; } = new();

    /// <summary>The active language. Observable, so bindings follow it.</summary>
    public ITranslations Current
    {
        get => _current;
        private set => SetProperty(ref _current, value);
    }

    /// <summary>Every language compiled into the build.</summary>
    public IReadOnlyList<ITranslations> Available => LanguageCache.Instances;

    /// <summary>
    /// Switches language from a preference, falling back to the operating system's language and
    /// then to English. Null or empty means "follow the OS".
    /// </summary>
    /// <remarks>
    /// Accepts an ISO 639-2 code (<c>eng</c>) or a BCP-47 tag (<c>en</c>, <c>en-GB</c>), and falls
    /// back rather than failing on an unknown one: the value comes from a setting, not a menu.
    /// </remarks>
    public void SetLanguage(string? preference) =>
        Current = LanguageCache.Find(Normalize(preference))
            ?? LanguageCache.Find(CultureInfo.CurrentUICulture.ThreeLetterISOLanguageName)
            ?? LanguageCache.Default;

    /// <summary>Uses a language outside the compiled set: for tests only.</summary>
    internal void Use(ITranslations language) => Current = language;

    /// <summary>A preference as an ISO 639-2 code; null for none.</summary>
    internal static string? Normalize(string? preference)
    {
        if (string.IsNullOrWhiteSpace(preference))
            return null;

        var trimmed = preference.Trim();
        if (trimmed.Length == 3)
            return trimmed;

        try
        {
            return CultureInfo.GetCultureInfo(trimmed, predefinedOnly: true).ThreeLetterISOLanguageName;
        }
        catch (CultureNotFoundException)
        {
            return trimmed;
        }
    }
}
