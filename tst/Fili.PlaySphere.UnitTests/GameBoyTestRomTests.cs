using Fili.PlaySphere.Emulation.GameBoy;
using Xunit;

namespace Fili.PlaySphere.UnitTests;

/// <summary>
/// The Game Boy core against hardware test ROMs from the mooneye test suite (MIT; TestRoms/mooneye
/// holds its LICENSE). Each ROM reports through the link port: 3 5 8 13 21 34 when every check
/// passed, six 0x42 bytes when one failed. Only ROMs the core passes are vendored, so this is a
/// regression gate; docs/built.md lists the ones still failing and why.
/// </summary>
public class GameBoyTestRomTests
{
    private static readonly string Root = Path.Combine(AppContext.BaseDirectory, "TestRoms", "mooneye");

    public static TheoryData<string> Roms()
    {
        var data = new TheoryData<string>();
        foreach (var path in Directory.GetFiles(Root, "*.gb", SearchOption.AllDirectories).OrderBy(p => p))
            data.Add(Path.GetRelativePath(Root, path).Replace('\\', '/'));
        return data;
    }

    [Fact]
    public void EveryVendoredRomReachesTheTestOutput() =>
        Assert.Equal(44, Directory.GetFiles(Root, "*.gb", SearchOption.AllDirectories).Length);

    [Theory]
    [MemberData(nameof(Roms))]
    public void TheCorePasses(string rom)
    {
        Assert.Equal(Verdict.Pass, Run(Path.Combine(Root, rom)));
    }

    internal enum Verdict { Pass, Fail, Timeout }

    /// <summary>Runs up to 20 emulated seconds; every mooneye ROM finishes in well under one.</summary>
    internal static Verdict Run(string path)
    {
        var machine = new GameBoyMachine();
        machine.LoadCartridge(new Cartridge(File.ReadAllBytes(path)));
        var sent = new List<byte>();
        machine.SerialSent += sent.Add;
        byte[] pass = { 3, 5, 8, 13, 21, 34 };

        for (var frame = 0; frame < 60 * 20; frame++)
        {
            machine.RunFrame();
            if (sent.Count < 6)
                continue;
            var last = sent.Skip(sent.Count - 6).ToArray();
            if (last.SequenceEqual(pass))
                return Verdict.Pass;
            if (last.All(b => b == 0x42))
                return Verdict.Fail;
        }
        return Verdict.Timeout;
    }
}
