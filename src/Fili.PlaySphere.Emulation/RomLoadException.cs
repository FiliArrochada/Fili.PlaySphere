using System;

namespace Fili.PlaySphere.Emulation;

/// <summary>Thrown when a ROM image is invalid or uses unsupported hardware.</summary>
public class RomLoadException : Exception
{
    public RomLoadException(string message) : base(message)
    {
    }
}
