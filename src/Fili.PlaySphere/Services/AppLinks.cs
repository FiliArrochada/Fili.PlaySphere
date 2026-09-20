namespace Fili.PlaySphere.Services;

/// <summary>
/// External destinations for the sidebar community/support rows.
/// Fili.PlaySphere has no site of its own yet, so these point at the reference
/// project this sidebar is modelled on (Heroic Games Launcher). Swap them for
/// Fili.PlaySphere URLs as soon as those exist.
/// </summary>
public static class AppLinks
{
    private const string ReferenceRepository =
        "https://github.com/Heroic-Games-Launcher/HeroicGamesLauncher";

    public const string Documentation = ReferenceRepository + "/wiki";
    public const string Community = ReferenceRepository + "/discussions";
    public const string ReportProblem = ReferenceRepository + "/issues";

    /// <summary>Repository home; GitHub surfaces the project sponsor links there.</summary>
    public const string Support = ReferenceRepository;
}
