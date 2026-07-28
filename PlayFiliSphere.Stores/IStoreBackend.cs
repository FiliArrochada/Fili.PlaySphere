using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace PlayFiliSphere.Stores;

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

    /// <summary>Check whether the backend is usable on this machine.</summary>
    Task<BackendProbe> ProbeAsync();

    /// <summary>Entitlements/installs known to the backend.</summary>
    Task<IReadOnlyList<BackendGame>> GetGamesAsync();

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
}

public sealed record LaunchResult(bool Success, string Message);
