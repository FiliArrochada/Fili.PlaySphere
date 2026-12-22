namespace Fili.PlaySphere.Streaming;

/// <summary>
/// The Reed-Solomon code a game-streaming host puts on its video: GF(2^8) with polynomial 0x11D,
/// systematic, its parity rows the Cauchy values <c>inv((P + i) XOR j)</c>. Every byte position is
/// independent, so a range of each shard can be repaired on its own. Written from the
/// specification of the permissively licensed codes the hosts use (nanors, MIT; fec-rs, BSD-2).
/// </summary>
public static class GameStreamFec
{
    private static readonly byte[] Exp = new byte[510];
    private static readonly int[] Log = new int[256];

    static GameStreamFec()
    {
        var b = 1;
        for (var l = 0; l < 255; l++)
        {
            Exp[l] = Exp[l + 255] = (byte)b;
            Log[b] = l;
            b <<= 1;
            if (b >= 256)
                b = (b - 256) ^ 0x1D;
        }
    }

    private static byte Mul(byte a, byte b) => a == 0 || b == 0 ? (byte)0 : Exp[Log[a] + Log[b]];

    private static byte Inv(byte a) => Exp[(255 - Log[a]) % 255];

    /// <summary>The coefficient of data shard <paramref name="i"/> in parity shard <paramref name="j"/>.</summary>
    private static byte Coefficient(int parity, int j, int i) => Inv((byte)((parity + i) ^ j));

    /// <summary>The <paramref name="parity"/> parity shards of equal-length <paramref name="data"/> shards.</summary>
    public static byte[][] Encode(byte[][] data, int parity)
    {
        var length = data[0].Length;
        var result = new byte[parity][];
        for (var j = 0; j < parity; j++)
        {
            result[j] = new byte[length];
            for (var i = 0; i < data.Length; i++)
            {
                var c = Coefficient(parity, j, i);
                for (var k = 0; k < length; k++)
                    result[j][k] ^= Mul(c, data[i][k]);
            }
        }
        return result;
    }

    /// <summary>
    /// Fills the missing (null) data shards among <paramref name="shards"/> (data first, then
    /// parity, all <paramref name="length"/> bytes) from any <paramref name="dataCount"/> that
    /// arrived. False when too few arrived.
    /// </summary>
    public static bool Reconstruct(byte[]?[] shards, int dataCount, int length)
    {
        var parityCount = shards.Length - dataCount;
        if (Enumerable.Range(0, dataCount).All(i => shards[i] is not null))
            return true;
        var valid = Enumerable.Range(0, shards.Length).Where(i => shards[i] is not null).Take(dataCount).ToArray();
        if (valid.Length < dataCount)
            return false;

        // The rows of the encoding matrix for the shards that arrived, inverted (Gauss-Jordan).
        var a = new byte[dataCount, 2 * dataCount];
        for (var r = 0; r < dataCount; r++)
        {
            for (var c = 0; c < dataCount; c++)
                a[r, c] = valid[r] < dataCount
                    ? (byte)(valid[r] == c ? 1 : 0)
                    : Coefficient(parityCount, valid[r] - dataCount, c);
            a[r, dataCount + r] = 1;
        }
        for (var r = 0; r < dataCount; r++)
        {
            if (a[r, r] == 0)
            {
                var swap = Enumerable.Range(r + 1, dataCount - r - 1).First(s => a[s, r] != 0);
                for (var c = 0; c < 2 * dataCount; c++)
                    (a[r, c], a[swap, c]) = (a[swap, c], a[r, c]);
            }
            var scale = Inv(a[r, r]);
            for (var c = 0; c < 2 * dataCount; c++)
                a[r, c] = Mul(scale, a[r, c]);
            for (var s = 0; s < dataCount; s++)
            {
                if (s == r || a[s, r] == 0)
                    continue;
                var f = a[s, r];
                for (var c = 0; c < 2 * dataCount; c++)
                    a[s, c] ^= Mul(f, a[r, c]);
            }
        }

        for (var m = 0; m < dataCount; m++)
        {
            if (shards[m] is not null)
                continue;
            var rebuilt = new byte[length];
            for (var r = 0; r < dataCount; r++)
            {
                var c = a[m, dataCount + r];
                var source = shards[valid[r]]!;
                for (var k = 0; k < length; k++)
                    rebuilt[k] ^= Mul(c, source[k]);
            }
            shards[m] = rebuilt;
        }
        return true;
    }
}
