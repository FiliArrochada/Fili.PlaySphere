namespace Fili.PlaySphere.Stores;

/// <summary>Small helper so status strings never read "1 games".</summary>
internal static class Plural
{
    public static string Games(int count) => count == 1 ? "1 game" : $"{count} games";

    public static string Of(int count, string singular, string? plural = null) =>
        count == 1 ? $"1 {singular}" : $"{count} {plural ?? singular + "s"}";
}
