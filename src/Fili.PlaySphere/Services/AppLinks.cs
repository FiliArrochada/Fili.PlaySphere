namespace Fili.PlaySphere.Services;

/// <summary>
/// External destinations for the sidebar community/support rows. Support is FiliArrochada's own
/// support page. Documentation, Community and Report a problem belong to the app's GitHub repo
/// (its docs, Discussions and Issues); until that repo exists they are null and the sidebar
/// leaves their rows out, rather than sending people to another project's tracker.
/// </summary>
public static class AppLinks
{
    /// <summary>The app's public GitHub repo; null would leave the three rows out.</summary>
    private static readonly string? Repository = "https://github.com/FiliArrochada/Fili.PlaySphere";

    public static readonly string? Documentation = Repository is null ? null : Repository + "/tree/master/docs";
    public static readonly string? Community = Repository is null ? null : Repository + "/discussions";
    public static readonly string? ReportProblem = Repository is null ? null : Repository + "/issues";

    /// <summary>FiliArrochada's support page, shared by every Fili app.</summary>
    public const string Support = "https://filiarrochada.github.io/support/";
}
