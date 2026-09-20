using System;
using System.IO;
using System.Linq;

namespace Fili.PlaySphere.Stores;

/// <summary>Finds a CLI binary (legendary, nile, gogdl) on the PATH.</summary>
internal static class CliLocator
{
    public static string? Find(string name)
    {
        try
        {
            var path = Environment.GetEnvironmentVariable("PATH") ?? "";
            var extensions = OperatingSystem.IsWindows()
                ? new[] { ".exe", ".cmd", ".bat", "" }
                : new[] { "" };

            return path.Split(Path.PathSeparator, StringSplitOptions.RemoveEmptyEntries)
                .SelectMany(dir => extensions.Select(ext => Path.Combine(dir.Trim(), name + ext)))
                .FirstOrDefault(File.Exists);
        }
        catch
        {
            return null;
        }
    }
}
