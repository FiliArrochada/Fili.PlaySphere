using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Runtime.Versioning;
using System.Threading;
using System.Threading.Tasks;

namespace Fili.PlaySphere.Stores;

/// <summary>One time a game ran: from its first process to the last one seen.</summary>
public sealed record PlaySession(DateTime Started, DateTime Ended)
{
    public TimeSpan Length => Ended - Started;
}

/// <summary>
/// Waits for a game to be played and closed, by watching for processes that run from its install
/// folder. A store client starts the game itself and a launcher hands over to another executable,
/// so the process that was started says nothing; the folder holds for all of them.
/// </summary>
public sealed class GameProcessWatcher
{
    private readonly Func<IEnumerable<string>> _runningExecutables;

    /// <param name="runningExecutables">The paths of the running executables; the system's when null.</param>
    public GameProcessWatcher(Func<IEnumerable<string>>? runningExecutables = null) =>
        _runningExecutables = runningExecutables ?? RunningExecutables;

    /// <summary>How often the processes are looked at.</summary>
    public TimeSpan Interval { get; init; } = TimeSpan.FromSeconds(1);

    /// <summary>How long a game may take to appear: a store client may have to start and sync first.</summary>
    public TimeSpan StartTimeout { get; init; } = TimeSpan.FromMinutes(2);

    /// <summary>How long the folder must stay quiet, so a launcher handing over is not the end.</summary>
    public TimeSpan QuietTime { get; init; } = TimeSpan.FromSeconds(5);

    /// <summary>Returns true once the game ran and closed, false when it never appeared.</summary>
    public async Task<bool> WaitForExitAsync(string installFolder, CancellationToken cancel = default) =>
        await WaitForSessionAsync(installFolder, cancel) is not null;

    /// <summary>
    /// Waits for the game to run and close, and returns the session: from when a process first ran
    /// from its folder to when one was last seen there. Null when the game never appeared.
    /// </summary>
    public async Task<PlaySession?> WaitForSessionAsync(string installFolder, CancellationToken cancel = default)
    {
        var folder = Path.TrimEndingDirectorySeparator(Path.GetFullPath(installFolder)) + Path.DirectorySeparatorChar;
        DateTime? started = null, lastSeen = null;
        var quiet = Stopwatch.StartNew();
        while (true)
        {
            if (_runningExecutables().Any(path => path.StartsWith(folder, StringComparison.OrdinalIgnoreCase)))
            {
                lastSeen = Now();
                started ??= lastSeen;
                quiet.Restart();
            }
            else if (quiet.Elapsed >= (started is null ? StartTimeout : QuietTime))
            {
                return started is { } from ? new PlaySession(from, lastSeen!.Value) : null;
            }
            // Off the caller's thread: the process list is read once a second for the whole game.
            await Task.Delay(Interval, cancel).ConfigureAwait(false);
        }
    }

    /// <summary>The clock; a test sets its own.</summary>
    public Func<DateTime> Now { get; init; } = () => DateTime.Now;

    private static IEnumerable<string> RunningExecutables()
    {
        foreach (var process in Process.GetProcesses())
        {
            using (process)
            {
                string? path = null;
                try
                {
                    path = OperatingSystem.IsWindows() ? WindowsPath(process.Id) : process.MainModule?.FileName;
                }
                catch
                {
                    // Gone already, or a system process this user may not look at.
                }
                if (!string.IsNullOrEmpty(path))
                    yield return path;
            }
        }
    }

    /// <summary>
    /// Asks with the limited right, which also answers for a game running elevated;
    /// <see cref="Process.MainModule"/> is refused there.
    /// </summary>
    [SupportedOSPlatform("windows")]
    private static string? WindowsPath(int processId)
    {
        const uint queryLimitedInformation = 0x1000;
        var handle = OpenProcess(queryLimitedInformation, false, processId);
        if (handle == IntPtr.Zero)
            return null;
        try
        {
            var buffer = new char[32768];
            var length = buffer.Length;
            return QueryFullProcessImageName(handle, 0, buffer, ref length) ? new string(buffer, 0, length) : null;
        }
        finally
        {
            CloseHandle(handle);
        }
    }

    [DllImport("kernel32.dll")]
    private static extern IntPtr OpenProcess(uint access, bool inheritHandle, int processId);

    [DllImport("kernel32.dll", EntryPoint = "QueryFullProcessImageNameW", CharSet = CharSet.Unicode)]
    private static extern bool QueryFullProcessImageName(IntPtr process, uint flags, [Out] char[] path, ref int length);

    [DllImport("kernel32.dll")]
    private static extern bool CloseHandle(IntPtr handle);
}
