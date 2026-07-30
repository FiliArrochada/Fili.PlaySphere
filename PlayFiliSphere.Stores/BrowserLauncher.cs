using System;
using System.Diagnostics;

namespace PlayFiliSphere.Stores;

/// <summary>Opens a URL in the user's default browser.</summary>
public static class BrowserLauncher
{
    public static bool TryOpen(string url)
    {
        try
        {
            Process.Start(new ProcessStartInfo { FileName = url, UseShellExecute = true });
            return true;
        }
        catch
        {
            return false;
        }
    }
}
