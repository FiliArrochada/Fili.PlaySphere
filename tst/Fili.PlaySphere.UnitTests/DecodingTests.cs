using Fili.PlaySphere.Streaming.Decoding;
using Xunit;

namespace Fili.PlaySphere.UnitTests;

/// <summary>
/// The stream's decoder (D10): the FFmpeg lookup, the YUV to BGRA conversion, and a real decode
/// when this machine has an FFmpeg (in PLAYSPHERE_FFMPEG, on PATH or from winget).
/// </summary>
public sealed class DecodingTests
{
    /// <summary>
    /// A 64x64 solid red keyframe, Rec. 709 limited range: the stream's SPS, PPS and IDR slice,
    /// made with FFmpeg's color source and without the encoder's SEI.
    /// </summary>
    internal static readonly byte[] RedKeyFrame =
    [
        0x00, 0x00, 0x00, 0x01, 0x67, 0x42, 0xc0, 0x0a, 0xd9, 0x04, 0x26, 0xc0, 0x5a, 0x81, 0x01, 0x00,
        0xa0, 0x00, 0x00, 0x03, 0x00, 0x20, 0x00, 0x00, 0x06, 0x41, 0xe2, 0x44, 0xc9, 0x00, 0x00, 0x00,
        0x01, 0x68, 0xcb, 0x83, 0xcb, 0x20, 0x00, 0x00, 0x01, 0x65, 0x88, 0x84, 0x0a, 0xf1, 0x18, 0xa0,
        0x00, 0x25, 0xbf, 0x1c, 0x00, 0x04, 0x25, 0x63, 0x80, 0x00, 0x97, 0x84, 0x9c, 0x9c, 0x9d, 0x75,
        0xd7, 0x5d, 0x75, 0xd7, 0x5d, 0x75, 0xd7, 0x5e,
    ];

    [Fact]
    public void LimitedRangeYuvBecomesTheRightColours()
    {
        // One 2x2 block per picture: white, black and Rec. 709 red (Y 63, U 102, V 240).
        AssertPixel(Convert(PixelFormats.Yuv420P, 235, 128, 128), 255, 255, 255);
        AssertPixel(Convert(PixelFormats.Yuv420P, 16, 128, 128), 0, 0, 0);
        AssertPixel(Convert(PixelFormats.Yuv420P, 63, 102, 240), 255, 0, 0);
        AssertPixel(Convert(PixelFormats.Nv12, 63, 102, 240), 255, 0, 0);
    }

    [Fact]
    public void FullRangeYuvIsNotStretched()
    {
        AssertPixel(Convert(PixelFormats.Yuvj420P, 128, 128, 128), 128, 128, 128);
        AssertPixel(Convert(PixelFormats.Yuvj420P, 255, 128, 128), 255, 255, 255);
    }

    [Fact]
    public void AnUnknownPixelFormatIsRefused() =>
        Assert.Throws<NotSupportedException>(() => Convert(99, 16, 128, 128));

    [Fact]
    public void TheLookupTriesTheGivenFolderFirstAndSaysWhereItLooked()
    {
        var root = Directory.CreateTempSubdirectory("playsphere-ffmpeg-");
        try
        {
            var given = root.CreateSubdirectory("given").FullName;
            var onPath = root.CreateSubdirectory("path").FullName;
            var missing = Path.Combine(root.FullName, "missing");
            // A file that only looks like the codec: without avutil beside it nothing is loaded.
            File.WriteAllBytes(Path.Combine(given, Ffmpeg.FileNames("avcodec", [62]).Single()), [0]);

            var lookup = Ffmpeg.Find(given, [onPath, missing, given], () => null);

            Assert.Null(lookup.Libraries);
            var expected = new List<string> { given, onPath, missing };
            if (!OperatingSystem.IsWindows())
                expected.Add("the system's libraries");
            Assert.Equal(expected, lookup.Searched);
        }
        finally
        {
            root.Delete(recursive: true);
        }
    }

    [Fact]
    public void LibraryNamesFollowTheOperatingSystem()
    {
        var expected = OperatingSystem.IsWindows() ? new[] { "avcodec-62.dll", "avcodec-61.dll" }
            : OperatingSystem.IsMacOS() ? new[] { "libavcodec.62.dylib", "libavcodec.61.dylib" }
            : new[] { "libavcodec.so.62", "libavcodec.so.61" };
        Assert.Equal(expected, Ffmpeg.FileNames("avcodec", [62, 61]));
    }

    [Fact]
    public void AKeyFrameDecodesToItsPicture()
    {
        var lookup = Ffmpeg.Find(Environment.GetEnvironmentVariable("PLAYSPHERE_FFMPEG"));
        if (lookup.Libraries is not { } ffmpeg)
        {
            Assert.Skip("No FFmpeg on this machine: set PLAYSPHERE_FFMPEG to a folder holding its shared libraries.");
            return;
        }
        using var decoder = new H264Decoder(ffmpeg);

        var picture = decoder.Decode(RedKeyFrame);

        Assert.NotNull(picture);
        Assert.Equal((64, 64), (picture.Width, picture.Height));
        AssertPixel(picture.Bgra.AsSpan(32 * 64 * 4 + 32 * 4, 4).ToArray(), 255, 0, 0, tolerance: 8);
    }

    private static byte[] Convert(int format, byte y, byte u, byte v)
    {
        byte[][] planes = format == PixelFormats.Nv12
            ? [[y, y, y, y], [u, v]]
            : [[y, y, y, y], [u], [v]];
        int[] strides = format == PixelFormats.Nv12 ? [2, 2] : [2, 1, 1];
        var bgra = Yuv.ToBgra(2, 2, format, planes, strides);
        Assert.Equal(bgra[..4], bgra[12..16]);
        return bgra[..4];
    }

    private static void AssertPixel(byte[] bgra, int r, int g, int b, int tolerance = 1)
    {
        Assert.InRange(bgra[2], r - tolerance, r + tolerance);
        Assert.InRange(bgra[1], g - tolerance, g + tolerance);
        Assert.InRange(bgra[0], b - tolerance, b + tolerance);
        Assert.Equal(255, bgra[3]);
    }
}
