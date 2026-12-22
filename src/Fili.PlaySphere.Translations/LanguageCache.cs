using System.Reflection;

namespace Fili.PlaySphere.Translations;

/// <summary>Every language compiled into this assembly, discovered once.</summary>
/// <remarks>
/// Reflection over the assembly rather than a hand-kept list, so adding a language is adding a
/// class and nothing else.
/// </remarks>
public static class LanguageCache
{
    private static readonly IReadOnlyList<ITranslations> Languages = typeof(ITranslations).Assembly
        .GetTypes()
        .Where(t => typeof(ITranslations).IsAssignableFrom(t) && t is { IsClass: true, IsAbstract: false })
        .Select(Create)
        // Deterministic order: reflection does not promise one of its own.
        .OrderBy(t => t.Iso6392, StringComparer.Ordinal)
        .ToArray();

    /// <summary>All available languages, ordered by code.</summary>
    public static IReadOnlyList<ITranslations> Instances => Languages;

    /// <summary>English: the fallback for an operating-system language the build does not carry.</summary>
    public static ITranslations Default => Find("eng") ?? Languages[0];

    /// <summary>The language for an ISO 639-2 code, or null when it is not compiled in.</summary>
    public static ITranslations? Find(string? iso6392) =>
        string.IsNullOrWhiteSpace(iso6392)
            ? null
            : Languages.FirstOrDefault(t => t.Iso6392.Equals(iso6392.Trim(), StringComparison.OrdinalIgnoreCase));

    private static ITranslations Create(Type type) =>
        Activator.CreateInstance(type) as ITranslations
        ?? throw new InvalidOperationException($"{type.FullName} could not be constructed.");
}
