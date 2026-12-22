using System.Buffers.Binary;

namespace Fili.PlaySphere.Streaming;

/// <summary>A whole encoded video frame: the encoder's output (Annex B for H.264).</summary>
/// <param name="Index">The host's frame number.</param>
/// <param name="Type">1 a predicted frame, 2 a key frame (IDR), 5 the first after reference invalidation.</param>
/// <param name="AfterLoss">An earlier frame was lost: until a key frame, this one may not decode cleanly.</param>
/// <param name="Repaired">How many of its packets were rebuilt from parity.</param>
public sealed record VideoFrame(uint Index, byte Type, byte[] Data, bool AfterLoss, int Repaired)
{
    public bool IsKeyFrame => Type is 2 or 5;
}

/// <summary>
/// Turns the host's video datagrams back into frames. Each datagram is one shard: a 16-byte RTP
/// header, a 16-byte header of the host's own (frame index, FEC block and shard numbers), then
/// payload. A frame is up to four FEC blocks, each its data shards followed by parity shards; a
/// lost data shard is rebuilt from any <c>D</c> shards of its block. The frame's first eight bytes
/// are a header (type, length of its last shard), stripped here. Video encryption is not handled:
/// hosts leave it off on a LAN.
/// </summary>
public sealed class VideoDepacketizer
{
    private const int HeaderLength = 32;
    private readonly SortedDictionary<uint, PendingFrame> _pending = new();
    private uint _lastDelivered;
    private bool _delivered;
    private bool _lossSinceLast;

    /// <summary>Frames dropped because too many of their packets never arrived.</summary>
    public int FramesLost { get; private set; }

    /// <summary>Data packets rebuilt from parity so far.</summary>
    public int ShardsRepaired { get; private set; }

    /// <summary>Takes one datagram; returns the frame it completed, if any.</summary>
    public VideoFrame? Add(ReadOnlySpan<byte> datagram)
    {
        if (datagram.Length <= HeaderLength)
            return null;
        var frameIndex = BinaryPrimitives.ReadUInt32LittleEndian(datagram[20..]);
        if (_delivered && (int)(frameIndex - _lastDelivered) <= 0)
            return null; // late or repeated
        var blocks = datagram[27];
        var fec = BinaryPrimitives.ReadUInt32LittleEndian(datagram[28..]);
        int blockIndex = (blocks >> 4) & 3, lastBlock = (blocks >> 6) & 3;
        int shardIndex = (int)((fec >> 12) & 0x3FF), dataShards = (int)(fec >> 22), percent = (int)((fec >> 4) & 0xFF);
        if (dataShards == 0 || blockIndex > lastBlock)
            return null;
        var parityShards = (dataShards * percent + 99) / 100;
        if (shardIndex >= dataShards + parityShards)
            return null;

        if (!_pending.TryGetValue(frameIndex, out var frame))
            _pending[frameIndex] = frame = new PendingFrame(lastBlock + 1);
        var block = frame.Blocks[blockIndex] ??= new PendingBlock(dataShards, parityShards);
        if (block.Shards.Length != dataShards + parityShards)
            return null; // contradicts what the block's other packets said
        var payload = datagram[HeaderLength..];
        frame.ShardSize = Math.Max(frame.ShardSize, payload.Length);
        block.Shards[shardIndex] ??= payload.ToArray();

        if (!frame.Blocks.All(b => b is not null && b.Received >= b.Data))
            return null;
        return Complete(frameIndex, frame);
    }

    private VideoFrame? Complete(uint frameIndex, PendingFrame frame)
    {
        var size = frame.ShardSize;
        var repaired = 0;
        foreach (var block in frame.Blocks)
        {
            for (var i = 0; i < block!.Shards.Length; i++)
                if (block.Shards[i] is { } s && s.Length < size)
                    block.Shards[i] = s.Concat(new byte[size - s.Length]).ToArray(); // an unpadded last shard
            var missing = Enumerable.Range(0, block.Data).Count(i => block.Shards[i] is null);
            if (!GameStreamFec.Reconstruct(block.Shards, block.Data, size))
                return null;
            repaired += missing;
        }

        foreach (var older in _pending.Keys.Where(k => (int)(k - frameIndex) < 0).ToList())
        {
            _pending.Remove(older);
            FramesLost++;
            _lossSinceLast = true;
        }
        _pending.Remove(frameIndex);
        if (_delivered && frameIndex != _lastDelivered + 1)
            _lossSinceLast = true; // a whole frame never showed up
        _lastDelivered = frameIndex;
        _delivered = true;
        ShardsRepaired += repaired;

        var count = frame.Blocks.Sum(b => b!.Data);
        var buffer = new byte[count * size];
        var at = 0;
        foreach (var block in frame.Blocks)
            for (var i = 0; i < block!.Data; i++, at += size)
                block.Shards[i]!.CopyTo(buffer, at);
        if (buffer.Length < 8)
            return null;
        var type = buffer[3];
        var lastLength = BinaryPrimitives.ReadUInt32LittleEndian(buffer.AsSpan(4));
        var length = lastLength > 0 && lastLength <= size ? (count - 1) * size + (int)lastLength : buffer.Length;
        var afterLoss = _lossSinceLast;
        _lossSinceLast = false;
        return new VideoFrame(frameIndex, type, buffer[8..length], afterLoss, repaired);
    }

    private sealed class PendingFrame(int blocks)
    {
        public PendingBlock?[] Blocks { get; } = new PendingBlock?[blocks];
        public int ShardSize { get; set; }
    }

    private sealed class PendingBlock(int data, int parity)
    {
        public int Data { get; } = data;
        public byte[]?[] Shards { get; } = new byte[]?[data + parity];
        public int Received => Shards.Count(s => s is not null);
    }
}
