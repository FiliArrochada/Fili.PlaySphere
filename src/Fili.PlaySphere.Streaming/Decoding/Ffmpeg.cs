using System.Runtime.InteropServices;

namespace Fili.PlaySphere.Streaming.Decoding;

/// <summary>Where FFmpeg was found, or why it was not.</summary>
/// <param name="Libraries">The loaded libraries; null when none were found.</param>
/// <param name="Searched">Every place looked in, for the message shown when none was found.</param>
public sealed record FfmpegLookup(Ffmpeg? Libraries, IReadOnlyList<string> Searched);

/// <summary>
/// The person's own FFmpeg (D10): the app ships none. libavcodec and libavutil are loaded at run
/// time from wherever FFmpeg is installed, whatever its version, so only functions and the
/// leading fields of <c>AVPacket</c> and <c>AVFrame</c> are used, which have kept their layout
/// across FFmpeg's major versions.
/// </summary>
public sealed class Ffmpeg
{
    /// <summary>libavcodec majors tried, newest first (FFmpeg 4 is 58).</summary>
    internal static readonly int[] CodecMajors = [64, 63, 62, 61, 60, 59, 58];

    /// <summary>libavutil majors tried, newest first (FFmpeg 4 is 56).</summary>
    internal static readonly int[] UtilMajors = [62, 61, 60, 59, 58, 57, 56];

    private readonly IntPtr _codec, _util;

    private Ffmpeg(IntPtr codec, IntPtr util, string location)
    {
        _codec = codec;
        _util = util;
        Location = location;
        var version = Function<VersionFn>(_codec, "avcodec_version")();
        CodecVersion = new Version((int)(version >> 16), (int)((version >> 8) & 0xFF), (int)(version & 0xFF));
    }

    /// <summary>The folder, or the system's loader, it was loaded from.</summary>
    public string Location { get; }

    public Version CodecVersion { get; }

    internal IntPtr CodecLibrary => _codec;

    internal IntPtr UtilLibrary => _util;

    /// <summary>
    /// Looks for FFmpeg: in <paramref name="folder"/> when given, then in the folders on PATH, then
    /// (Windows) in FFmpeg packages winget installed, then (Linux, macOS) through the system's
    /// library loader.
    /// </summary>
    public static FfmpegLookup Find(string? folder = null) => Find(folder, CandidateFolders(), TryLoadFromSystem);

    internal static FfmpegLookup Find(string? folder, IEnumerable<string> candidates, Func<Ffmpeg?> fromSystem)
    {
        var searched = new List<string>();
        foreach (var dir in (folder is null ? candidates : candidates.Prepend(folder)).Distinct(StringComparer.OrdinalIgnoreCase))
        {
            searched.Add(dir);
            if (TryLoadFrom(dir) is { } found)
                return new FfmpegLookup(found, searched);
        }
        if (!OperatingSystem.IsWindows())
        {
            searched.Add("the system's libraries");
            if (fromSystem() is { } system)
                return new FfmpegLookup(system, searched);
        }
        return new FfmpegLookup(null, searched);
    }

    private static IEnumerable<string> CandidateFolders()
    {
        foreach (var dir in (Environment.GetEnvironmentVariable("PATH") ?? "").Split(Path.PathSeparator, StringSplitOptions.RemoveEmptyEntries))
            yield return dir.Trim('"');
        if (!OperatingSystem.IsWindows())
            yield break;
        var winget = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Microsoft", "WinGet", "Packages");
        if (!Directory.Exists(winget))
            yield break;
        foreach (var package in Directory.EnumerateDirectories(winget, "*FFmpeg*"))
            foreach (var bin in SafeDirectories(package, "bin"))
                yield return bin;
    }

    private static IEnumerable<string> SafeDirectories(string root, string name)
    {
        try
        {
            return Directory.EnumerateDirectories(root, name, new EnumerationOptions { RecurseSubdirectories = true, MaxRecursionDepth = 3 }).ToList();
        }
        catch (IOException) { return []; }
        catch (UnauthorizedAccessException) { return []; }
    }

    /// <summary>The file names a library has on this OS, for each major.</summary>
    internal static IEnumerable<string> FileNames(string library, IEnumerable<int> majors) =>
        majors.Select(m => OperatingSystem.IsWindows() ? $"{library}-{m}.dll"
            : OperatingSystem.IsMacOS() ? $"lib{library}.{m}.dylib"
            : $"lib{library}.so.{m}");

    private static Ffmpeg? TryLoadFrom(string dir)
    {
        if (!Directory.Exists(dir))
            return null;
        var util = FileNames("avutil", UtilMajors).Select(n => Path.Combine(dir, n)).FirstOrDefault(File.Exists);
        var codec = FileNames("avcodec", CodecMajors).Select(n => Path.Combine(dir, n)).FirstOrDefault(File.Exists);
        if (util is null || codec is null)
            return null;
        // avutil first: avcodec depends on it, and on Windows a dependency is found beside it.
        if (!NativeLibrary.TryLoad(util, out var utilHandle))
            return null;
        if (!NativeLibrary.TryLoad(codec, typeof(Ffmpeg).Assembly, DllImportSearchPath.UseDllDirectoryForDependencies, out var codecHandle)
            && !NativeLibrary.TryLoad(codec, out codecHandle))
            return null;
        return new Ffmpeg(codecHandle, utilHandle, dir);
    }

    private static Ffmpeg? TryLoadFromSystem()
    {
        foreach (var util in FileNames("avutil", UtilMajors))
        {
            if (!NativeLibrary.TryLoad(util, out var utilHandle))
                continue;
            foreach (var codec in FileNames("avcodec", CodecMajors))
                if (NativeLibrary.TryLoad(codec, out var codecHandle))
                    return new Ffmpeg(codecHandle, utilHandle, "the system's libraries");
            NativeLibrary.Free(utilHandle);
        }
        return null;
    }

    internal static T Function<T>(IntPtr library, string name) where T : Delegate =>
        Marshal.GetDelegateForFunctionPointer<T>(NativeLibrary.GetExport(library, name));

    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate uint VersionFn();
}
