using System.Collections.Generic;

namespace Fili.PlaySphere.Emulation;

/// <summary>Describes an emulator core to the frontend.</summary>
public sealed record CoreMetadata
{
    public required string Id { get; init; }
    public required string Name { get; init; }
    public required string Version { get; init; }

    /// <summary>Console systems the core emulates (display names).</summary>
    public required IReadOnlyList<string> Systems { get; init; }

    /// <summary>ROM file extensions the core accepts, lowercase with dot (".gb").</summary>
    public required IReadOnlyList<string> FileExtensions { get; init; }
}
