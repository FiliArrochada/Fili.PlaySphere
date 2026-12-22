using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace Fili.PlaySphere.Stores;

/// <summary>
/// A real integration with an external store. Backends read local
/// installations / CLI configuration and launch games; interactive
/// authentication happens outside the app (e.g. `legendary auth`),
/// exactly as it does for Heroic.
/// </summary>
public interface IStoreBackend
{
    /// <summary>Canonical store id this backend serves (steam/epic/gog/amazon).</summary>
    string StoreId { get; }

    string BackendName { get; }

    /// <summary>
    /// Check whether the backend is usable on this machine. Implementations must
    /// stay offline here — no network calls, no token refresh.
    /// </summary>
    Task<BackendProbe> ProbeAsync();

    /// <summary>
    /// Entitlements/installs known to the backend.
    /// With <paramref name="includeAccountLibrary"/> false the backend must only
    /// report what is on this machine: no network access and no use of a stored
    /// account session. Local imports rely on this.
    /// </summary>
    Task<IReadOnlyList<BackendGame>> GetGamesAsync(bool includeAccountLibrary = true);

    /// <summary>Launch a game through the store's runtime.</summary>
    Task<LaunchResult> LaunchAsync(BackendGame game);
}

/// <summary>Result of probing a backend on this machine.</summary>
public sealed record BackendProbe(bool Available, string? AccountName, string Detail);

/// <summary>A game as reported by a real backend.</summary>
public sealed record BackendGame
{
    public required string Id { get; init; }
    public required string Title { get; init; }
    public bool Installed { get; init; }
    public double SizeMb { get; init; }
    public string? InstallPath { get; init; }
    public string? Developer { get; init; }
    public DateTime? LastPlayed { get; init; }

    /// <summary>Backend-specific launch payload (exe path, app name, …).</summary>
    public string? LaunchTarget { get; init; }

    /// <summary>Command-line arguments for an executable <see cref="LaunchTarget"/> (a DOSBox game's config, …).</summary>
    public string? LaunchArguments { get; init; }

    /// <summary>The folder the executable starts in; its own folder when null.</summary>
    public string? WorkingDirectory { get; init; }

    /// <summary>
    /// Store artwork URL (or local file path) for this game, when the backend
    /// knows one: Steam library art from the CDN, Epic keyImages from
    /// legendary metadata, or an image sitting in the install folder.
    /// </summary>
    public string? CoverImageUrl { get; init; }

    /// <summary>True when the entry came from a plain folder import rather than the store.</summary>
    public bool IsOffline { get; init; }
}

public sealed record LaunchResult(bool Success, string Message);

/// <summary>Backends that can import games from arbitrary folders on disk.</summary>
public interface ISupportsOfflineFolders
{
    /// <summary>Folders scanned for offline installs; mutable and owned by the caller.</summary>
    IList<string> OfflineFolders { get; }
}

/// <summary>Backends that can sign in to the store itself (OAuth).</summary>
public interface ISupportsSignIn
{
    IStoreAuthenticator Authenticator { get; }
}
