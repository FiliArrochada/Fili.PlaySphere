namespace Fili.PlaySphere.Translations.Languages;

/// <summary>European Portuguese.</summary>
/// <remarks>
/// The members live in <c>Portuguese/</c>, one file per area, matching <c>Interfaces/Messages/</c>.
/// This part is the only one that declares the interface it implements.
/// </remarks>
public partial class Portuguese : ITranslations
{
    public string Iso6392 => "por";

    public string DisplayName => "Português";

    public string CultureName => "pt-PT";
}
