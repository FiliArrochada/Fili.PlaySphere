namespace Fili.PlaySphere.Translations.Languages;

/// <summary>British English.</summary>
/// <remarks>
/// The members live in <c>English/</c>, one file per area, matching <c>Interfaces/Messages/</c>.
/// This part is the only one that declares the interface it implements.
/// </remarks>
public partial class English : ITranslations
{
    public string Iso6392 => "eng";

    public string DisplayName => "English";

    public string CultureName => "en-GB";
}
