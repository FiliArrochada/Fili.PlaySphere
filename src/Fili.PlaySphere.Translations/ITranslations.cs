using Fili.PlaySphere.Translations.Interfaces;

namespace Fili.PlaySphere.Translations;

/// <summary>
/// One language: every string a person reads, plus enough to identify itself.
/// </summary>
/// <remarks>
/// Strongly typed rather than resource files, so the compiler enforces completeness: adding a
/// member to <see cref="IMessages"/> breaks every language that has not translated it, which is
/// exactly when you want to find out. A missing <c>.resx</c> entry is found by a person seeing a
/// blank label.
/// </remarks>
public interface ITranslations : IMessages
{
    /// <summary>ISO 639-2 code, e.g. <c>eng</c>, <c>por</c>.</summary>
    string Iso6392 { get; }

    /// <summary>The language's name in that language, for the picker.</summary>
    string DisplayName { get; }

    /// <summary>The culture whose rules numbers and upper-casing follow, e.g. <c>en-GB</c>.</summary>
    string CultureName { get; }
}
