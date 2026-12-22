using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Fili.PlaySphere.Emulation;
using Fili.PlaySphere.Emulation.GameBoy;

namespace Fili.PlaySphere.Services;

public interface IEmulationService
{
    /// <summary>Metadata for every registered core (shown in Settings).</summary>
    IReadOnlyList<CoreMetadata> Cores { get; }

    /// <summary>All ROM extensions any registered core accepts.</summary>
    IReadOnlyList<string> SupportedExtensions { get; }

    bool CanPlayFile(string fileName);

    /// <summary>Create a fresh core instance able to run the given file.</summary>
    IEmulatorCore CreateCoreForFile(string fileName);
}

/// <summary>
/// Registry of real emulator cores. Currently: the Game Boy / Game Boy Color
/// core. New consoles register a factory here.
/// </summary>
public class EmulationService : IEmulationService
{
    private sealed record CoreRegistration(CoreMetadata Metadata, Func<IEmulatorCore> Factory);

    private readonly List<CoreRegistration> _registrations = new();
    private readonly Localizer _localizer;

    public EmulationService(Localizer localizer)
    {
        _localizer = localizer;
        Register(() => new GameBoyCore());
    }

    private void Register(Func<IEmulatorCore> factory)
    {
        using var probe = factory();
        _registrations.Add(new CoreRegistration(probe.Metadata, factory));
    }

    public IReadOnlyList<CoreMetadata> Cores =>
        _registrations.Select(r => r.Metadata).ToList();

    public IReadOnlyList<string> SupportedExtensions =>
        _registrations.SelectMany(r => r.Metadata.FileExtensions).Distinct().ToList();

    public bool CanPlayFile(string fileName) => FindRegistration(fileName) != null;

    public IEmulatorCore CreateCoreForFile(string fileName)
    {
        var registration = FindRegistration(fileName)
            ?? throw new RomLoadException(
                string.Format(_localizer.Current.Files_NoCoreCanPlay, Path.GetFileName(fileName)));
        return registration.Factory();
    }

    private CoreRegistration? FindRegistration(string fileName)
    {
        var extension = Path.GetExtension(fileName).ToLowerInvariant();
        return _registrations.FirstOrDefault(r => r.Metadata.FileExtensions.Contains(extension));
    }
}
