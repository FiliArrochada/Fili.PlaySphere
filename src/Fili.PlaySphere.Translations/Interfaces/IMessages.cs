namespace Fili.PlaySphere.Translations.Interfaces;

/// <summary>
/// Every string a person reads, one member each. The members live in <c>Messages/</c>, one file
/// per area of the app; keys are <c>Area_Thing</c>, named for the page or concept, never the
/// control. A member documented "Takes ..." is a format string; plurals are <c>_One</c> and
/// <c>_Many</c>. Reuse <c>Common_*</c> before adding a key.
/// </summary>
/// <remarks>
/// Not translated: the app's own name, store and product names (Steam, GOG, Game Boy), and data
/// the app shows from elsewhere (game titles, store messages, the demo universe's content).
/// </remarks>
public partial interface IMessages
{
}
