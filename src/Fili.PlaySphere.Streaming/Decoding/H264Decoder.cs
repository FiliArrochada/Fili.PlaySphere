using System.Runtime.InteropServices;

namespace Fili.PlaySphere.Streaming.Decoding;

/// <summary>A decoded picture as 32-bit BGRA rows, <c>Width * 4</c> bytes each.</summary>
public sealed record DecodedPicture(int Width, int Height, byte[] Bgra);

/// <summary>
/// Decodes the stream's H.264 access units with FFmpeg's software decoder (libavcodec), one
/// packet in, at most one picture out. Pictures come out as BGRA, converted from the decoder's
/// planar YUV here (Rec. 709, the colour the hosts encode with).
/// </summary>
public sealed class H264Decoder : IDisposable
{
    private const int CodecIdH264 = 27;
    private const int Padding = 64; // AV_INPUT_BUFFER_PADDING_SIZE
    private const int AgainError = -11; // AVERROR(EAGAIN)

    // Leading fields of AVPacket and AVFrame, unchanged across FFmpeg's major versions (64-bit).
    private const int PacketData = 24, PacketSize = 32;
    private const int FrameData = 0, FrameLinesize = 64, FrameWidth = 104, FrameHeight = 108, FrameFormat = 116;

    private readonly IntPtr _context, _packet, _frame;
    private readonly SendPacketFn _sendPacket;
    private readonly ReceiveFrameFn _receiveFrame;
    private readonly FrameUnrefFn _frameUnref;
    private readonly Ffmpeg _ffmpeg;
    private bool _disposed;

    public H264Decoder(Ffmpeg ffmpeg)
    {
        _ffmpeg = ffmpeg;
        var codecLib = ffmpeg.CodecLibrary;
        var utilLib = ffmpeg.UtilLibrary;
        var codec = Ffmpeg.Function<FindDecoderFn>(codecLib, "avcodec_find_decoder")(CodecIdH264);
        if (codec == IntPtr.Zero)
            throw new InvalidOperationException("This FFmpeg has no H.264 decoder.");
        _context = Ffmpeg.Function<AllocContextFn>(codecLib, "avcodec_alloc_context3")(codec);
        // Hand each frame out as soon as it is decoded, never held back for reordering.
        Ffmpeg.Function<OptSetFn>(utilLib, "av_opt_set")(_context, "flags", "+low_delay", 1);
        var opened = Ffmpeg.Function<OpenFn>(codecLib, "avcodec_open2")(_context, codec, IntPtr.Zero);
        if (opened < 0)
            throw new InvalidOperationException($"FFmpeg could not open its H.264 decoder ({opened}).");
        _packet = Ffmpeg.Function<AllocFn>(codecLib, "av_packet_alloc")();
        _frame = Ffmpeg.Function<AllocFn>(utilLib, "av_frame_alloc")();
        _sendPacket = Ffmpeg.Function<SendPacketFn>(codecLib, "avcodec_send_packet");
        _receiveFrame = Ffmpeg.Function<ReceiveFrameFn>(codecLib, "avcodec_receive_frame");
        _frameUnref = Ffmpeg.Function<FrameUnrefFn>(utilLib, "av_frame_unref");
    }

    /// <summary>Decodes one access unit; null when it produced no picture (yet).</summary>
    public DecodedPicture? Decode(byte[] accessUnit)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        var buffer = Marshal.AllocHGlobal(accessUnit.Length + Padding);
        try
        {
            Marshal.Copy(accessUnit, 0, buffer, accessUnit.Length);
            Marshal.Copy(new byte[Padding], 0, buffer + accessUnit.Length, Padding);
            Marshal.WriteIntPtr(_packet, PacketData, buffer);
            Marshal.WriteInt32(_packet, PacketSize, accessUnit.Length);
            var sent = _sendPacket(_context, _packet);
            Marshal.WriteIntPtr(_packet, PacketData, IntPtr.Zero);
            Marshal.WriteInt32(_packet, PacketSize, 0);
            if (sent < 0 && sent != AgainError)
                return null; // a broken unit: the next key frame recovers

            DecodedPicture? picture = null;
            while (_receiveFrame(_context, _frame) == 0)
            {
                picture = Convert(_frame);
                _frameUnref(_frame);
            }
            return picture;
        }
        finally
        {
            Marshal.FreeHGlobal(buffer);
        }
    }

    private static DecodedPicture Convert(IntPtr frame)
    {
        var width = Marshal.ReadInt32(frame, FrameWidth);
        var height = Marshal.ReadInt32(frame, FrameHeight);
        var format = Marshal.ReadInt32(frame, FrameFormat);
        var planes = new byte[3][];
        var strides = new int[3];
        for (var p = 0; p < 3; p++)
        {
            strides[p] = Marshal.ReadInt32(frame, FrameLinesize + p * 4);
            var rows = p == 0 ? height : (height + 1) / 2;
            var source = Marshal.ReadIntPtr(frame, FrameData + p * IntPtr.Size);
            if (format == PixelFormats.Nv12 && p == 2)
                break;
            planes[p] = new byte[strides[p] * rows];
            Marshal.Copy(source, planes[p], 0, planes[p].Length);
        }
        return new DecodedPicture(width, height, Yuv.ToBgra(width, height, format, planes, strides));
    }

    public void Dispose()
    {
        if (_disposed)
            return;
        _disposed = true;
        Free("av_frame_free", _ffmpeg.UtilLibrary, _frame);
        Free("av_packet_free", _ffmpeg.CodecLibrary, _packet);
        Free("avcodec_free_context", _ffmpeg.CodecLibrary, _context);
    }

    private static void Free(string name, IntPtr library, IntPtr pointer)
    {
        var holder = Marshal.AllocHGlobal(IntPtr.Size);
        try
        {
            Marshal.WriteIntPtr(holder, pointer);
            Ffmpeg.Function<FreeFn>(library, name)(holder);
        }
        finally
        {
            Marshal.FreeHGlobal(holder);
        }
    }

    [UnmanagedFunctionPointer(CallingConvention.Cdecl)] private delegate IntPtr FindDecoderFn(int id);
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)] private delegate IntPtr AllocContextFn(IntPtr codec);
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)] private delegate int OpenFn(IntPtr context, IntPtr codec, IntPtr options);
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)] private delegate IntPtr AllocFn();
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)] private delegate int SendPacketFn(IntPtr context, IntPtr packet);
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)] private delegate int ReceiveFrameFn(IntPtr context, IntPtr frame);
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)] private delegate void FrameUnrefFn(IntPtr frame);
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)] private delegate void FreeFn(IntPtr pointerToPointer);
    [UnmanagedFunctionPointer(CallingConvention.Cdecl, CharSet = CharSet.Ansi)]
    private delegate int OptSetFn(IntPtr target, string name, string value, int searchFlags);
}

/// <summary>FFmpeg pixel format numbers this client reads (stable across versions).</summary>
internal static class PixelFormats
{
    public const int Yuv420P = 0, Yuvj420P = 12, Nv12 = 23;
}

/// <summary>Planar YUV 4:2:0 to BGRA with Rec. 709 coefficients, limited or full range.</summary>
internal static class Yuv
{
    public static byte[] ToBgra(int width, int height, int format, byte[][] planes, int[] strides)
    {
        var full = format == PixelFormats.Yuvj420P;
        if (format is not (PixelFormats.Yuv420P or PixelFormats.Yuvj420P or PixelFormats.Nv12))
            throw new NotSupportedException($"FFmpeg pixel format {format} is not handled.");
        var bgra = new byte[width * height * 4];
        // Rec. 709: R = Y + 1.5748 V, G = Y - 0.1873 U - 0.4681 V, B = Y + 1.8556 U, scaled for range.
        double yScale = full ? 1.0 : 255.0 / 219.0, cScale = full ? 1.0 : 255.0 / 224.0, yOffset = full ? 0 : 16;
        for (var row = 0; row < height; row++)
        {
            var yRow = row * strides[0];
            var cRow = row / 2 * strides[1];
            var cRowV = format == PixelFormats.Nv12 ? cRow : row / 2 * strides[2];
            var outRow = row * width * 4;
            for (var col = 0; col < width; col++)
            {
                int u, v;
                if (format == PixelFormats.Nv12)
                {
                    u = planes[1][cRow + col / 2 * 2] - 128;
                    v = planes[1][cRow + col / 2 * 2 + 1] - 128;
                }
                else
                {
                    u = planes[1][cRow + col / 2] - 128;
                    v = planes[2][cRowV + col / 2] - 128;
                }
                var y = (planes[0][yRow + col] - yOffset) * yScale;
                var at = outRow + col * 4;
                bgra[at] = Clamp(y + 1.8556 * cScale * u);
                bgra[at + 1] = Clamp(y - (0.1873 * u + 0.4681 * v) * cScale);
                bgra[at + 2] = Clamp(y + 1.5748 * cScale * v);
                bgra[at + 3] = 255;
            }
        }
        return bgra;
    }

    private static byte Clamp(double value) => value <= 0 ? (byte)0 : value >= 255 ? (byte)255 : (byte)(value + 0.5);
}
