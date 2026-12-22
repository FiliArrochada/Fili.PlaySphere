using System;

namespace Fili.PlaySphere.Emulation.GameBoy;

/// <summary>
/// Pixel processing unit: scanline renderer for DMG (4 shades) and CGB
/// (colour palettes, VRAM banks, tile attributes). Runs at the base clock.
/// </summary>
public sealed class Ppu
{
    public const int ScreenWidth = 160;
    public const int ScreenHeight = 144;

    private const int CyclesPerLine = 456;
    private const int LinesPerFrame = 154;
    private const int Mode2End = 80;
    private const int Mode3End = 252;

    // Classic DMG green shades, packed 0xAARRGGBB.
    private static readonly uint[] DmgShades =
    {
        0xFFE0F8D0, 0xFF88C070, 0xFF346856, 0xFF081820
    };

    private readonly bool[] _bgPriority = new bool[ScreenWidth];
    private readonly int[] _bgColorIndex = new int[ScreenWidth];

    public byte[] VramBank0 { get; } = new byte[0x2000];
    public byte[] VramBank1 { get; } = new byte[0x2000];
    public byte[] Oam { get; } = new byte[0xA0];
    public uint[] FrameBuffer { get; } = new uint[ScreenWidth * ScreenHeight];

    // LCD registers
    public byte Lcdc { get; private set; }
    public byte Stat { get; private set; }
    public byte Scy { get; set; }
    public byte Scx { get; set; }
    public byte Ly { get; private set; }
    public byte Lyc { get; set; }
    public byte Bgp { get; set; }
    public byte Obp0 { get; set; }
    public byte Obp1 { get; set; }
    public byte Wy { get; set; }
    public byte Wx { get; set; }

    // CGB palette memory
    public byte Vbk { get; set; }
    private byte _bcps, _ocps;
    private readonly byte[] _bgPalette = new byte[64];
    private readonly byte[] _objPalette = new byte[64];

    private bool _colorMode;
    private int _lineCycles;
    private int _windowLine;

    public bool FrameReady { get; private set; }

    public event Action<int>? InterruptRequested; // bit index into IF
    public event Action? HBlankStarted;           // drives CGB HBlank DMA

    public void Reset(bool colorMode)
    {
        _colorMode = colorMode;
        Lcdc = 0x91;
        Stat = 0x85;
        Scy = Scx = 0;
        Ly = 0;
        Lyc = 0;
        Bgp = 0xFC;
        Obp0 = Obp1 = 0xFF;
        Wy = Wx = 0;
        Vbk = 0;
        _bcps = _ocps = 0;
        _lineCycles = 0;
        _windowLine = 0;
        FrameReady = false;
        Array.Clear(VramBank0);
        Array.Clear(VramBank1);
        Array.Clear(Oam);
        Array.Fill(FrameBuffer, DmgShades[0]);
        // Sensible power-on colour palettes (white) so DMG games on CGB show something.
        Array.Fill(_bgPalette, (byte)0xFF);
        Array.Fill(_objPalette, (byte)0xFF);
    }

    // The frame buffer is saved too, so a loaded state shows its picture before the next frame.
    internal void Save(System.IO.BinaryWriter w)
    {
        w.Write(VramBank0); w.Write(VramBank1); w.Write(Oam);
        foreach (var pixel in FrameBuffer) w.Write(pixel);
        w.Write(Lcdc); w.Write(Stat); w.Write(Scy); w.Write(Scx); w.Write(Ly); w.Write(Lyc);
        w.Write(Bgp); w.Write(Obp0); w.Write(Obp1); w.Write(Wy); w.Write(Wx);
        w.Write(Vbk); w.Write(_bcps); w.Write(_ocps); w.Write(_bgPalette); w.Write(_objPalette);
        w.Write(_colorMode); w.Write(_lineCycles); w.Write(_windowLine); w.Write(FrameReady);
    }

    internal void Load(System.IO.BinaryReader r)
    {
        r.ReadBytes(VramBank0.Length).CopyTo(VramBank0, 0);
        r.ReadBytes(VramBank1.Length).CopyTo(VramBank1, 0);
        r.ReadBytes(Oam.Length).CopyTo(Oam, 0);
        for (var i = 0; i < FrameBuffer.Length; i++) FrameBuffer[i] = r.ReadUInt32();
        Lcdc = r.ReadByte(); Stat = r.ReadByte(); Scy = r.ReadByte(); Scx = r.ReadByte(); Ly = r.ReadByte(); Lyc = r.ReadByte();
        Bgp = r.ReadByte(); Obp0 = r.ReadByte(); Obp1 = r.ReadByte(); Wy = r.ReadByte(); Wx = r.ReadByte();
        Vbk = r.ReadByte(); _bcps = r.ReadByte(); _ocps = r.ReadByte();
        r.ReadBytes(_bgPalette.Length).CopyTo(_bgPalette, 0);
        r.ReadBytes(_objPalette.Length).CopyTo(_objPalette, 0);
        _colorMode = r.ReadBoolean(); _lineCycles = r.ReadInt32(); _windowLine = r.ReadInt32(); FrameReady = r.ReadBoolean();
    }

    private bool LcdEnabled => (Lcdc & 0x80) != 0;
    private int Mode => Stat & 0x03;

    private void SetMode(int mode)
    {
        Stat = (byte)((Stat & 0xFC) | mode);
        var statSource = mode switch
        {
            0 => (Stat & 0x08) != 0,
            1 => (Stat & 0x10) != 0,
            2 => (Stat & 0x20) != 0,
            _ => false
        };
        if (statSource)
            InterruptRequested?.Invoke(1);
    }

    /// <summary>Call after RunFrame consumed the ready flag.</summary>
    public void AcknowledgeFrame() => FrameReady = false;

    public void Tick(int cycles)
    {
        if (!LcdEnabled)
        {
            // LCD off: LY fixed at 0, mode 0, screen blank.
            _lineCycles = 0;
            if (Ly != 0)
            {
                Ly = 0;
                UpdateLycFlag();
            }
            return;
        }

        _lineCycles += cycles;
        while (_lineCycles >= CyclesPerLine)
        {
            _lineCycles -= CyclesPerLine;
            AdvanceLine();
        }

        // Mode state machine for visible lines.
        if (Ly < ScreenHeight)
        {
            var newMode = _lineCycles < Mode2End ? 2 : _lineCycles < Mode3End ? 3 : 0;
            if (newMode != Mode)
            {
                if (newMode == 0)
                {
                    RenderScanline();
                    HBlankStarted?.Invoke();
                }
                SetMode(newMode);
            }
        }
    }

    private void AdvanceLine()
    {
        Ly++;
        if (Ly >= LinesPerFrame)
        {
            Ly = 0;
            _windowLine = 0;
            FrameReady = true;
        }
        UpdateLycFlag();

        if (Ly == ScreenHeight)
        {
            SetMode(1);
            InterruptRequested?.Invoke(0); // VBlank
        }
        else if (Ly < ScreenHeight)
        {
            SetMode(2);
        }
    }

    private void UpdateLycFlag()
    {
        if (Ly == Lyc)
        {
            Stat |= 0x04;
            if ((Stat & 0x40) != 0)
                InterruptRequested?.Invoke(1);
        }
        else
        {
            Stat &= 0xFB;
        }
    }

    // ------------------------------------------------------------ registers

    public byte ReadRegister(ushort address) => address switch
    {
        0xFF40 => Lcdc,
        0xFF41 => (byte)(Stat | 0x80),
        0xFF42 => Scy,
        0xFF43 => Scx,
        0xFF44 => Ly,
        0xFF45 => Lyc,
        0xFF47 => Bgp,
        0xFF48 => Obp0,
        0xFF49 => Obp1,
        0xFF4A => Wy,
        0xFF4B => Wx,
        0xFF4F => (byte)(Vbk | 0xFE),
        0xFF68 => _bcps,
        0xFF69 => _bgPalette[_bcps & 0x3F],
        0xFF6A => _ocps,
        0xFF6B => _objPalette[_ocps & 0x3F],
        _ => 0xFF
    };

    public void WriteRegister(ushort address, byte value)
    {
        switch (address)
        {
            case 0xFF40:
                var wasEnabled = LcdEnabled;
                Lcdc = value;
                if (wasEnabled && !LcdEnabled)
                {
                    Ly = 0;
                    _lineCycles = 0;
                    Stat = (byte)(Stat & 0xFC);
                    Array.Fill(FrameBuffer, _colorMode ? 0xFFFFFFFF : DmgShades[0]);
                }
                break;
            case 0xFF41:
                Stat = (byte)((Stat & 0x07) | (value & 0x78));
                break;
            case 0xFF42: Scy = value; break;
            case 0xFF43: Scx = value; break;
            case 0xFF44: break; // LY is read-only
            case 0xFF45: Lyc = value; UpdateLycFlag(); break;
            case 0xFF47: Bgp = value; break;
            case 0xFF48: Obp0 = value; break;
            case 0xFF49: Obp1 = value; break;
            case 0xFF4A: Wy = value; break;
            case 0xFF4B: Wx = value; break;
            case 0xFF4F: Vbk = (byte)(value & 1); break;
            case 0xFF68: _bcps = value; break;
            case 0xFF69:
                _bgPalette[_bcps & 0x3F] = value;
                if ((_bcps & 0x80) != 0)
                    _bcps = (byte)(0x80 | ((_bcps + 1) & 0x3F));
                break;
            case 0xFF6A: _ocps = value; break;
            case 0xFF6B:
                _objPalette[_ocps & 0x3F] = value;
                if ((_ocps & 0x80) != 0)
                    _ocps = (byte)(0x80 | ((_ocps + 1) & 0x3F));
                break;
        }
    }

    public byte ReadVram(ushort address)
    {
        var bank = _colorMode && Vbk == 1 ? VramBank1 : VramBank0;
        return bank[address - 0x8000];
    }

    public void WriteVram(ushort address, byte value)
    {
        var bank = _colorMode && Vbk == 1 ? VramBank1 : VramBank0;
        bank[address - 0x8000] = value;
    }

    // ------------------------------------------------------------ rendering

    private void RenderScanline()
    {
        var y = Ly;
        var rowStart = y * ScreenWidth;

        Array.Clear(_bgPriority);
        Array.Clear(_bgColorIndex);

        // On DMG, LCDC.0 disables the background entirely; on CGB it only
        // demotes background priority.
        var bgVisible = _colorMode || (Lcdc & 0x01) != 0;

        if (bgVisible)
            RenderBackgroundAndWindow(y, rowStart);
        else
            for (var x = 0; x < ScreenWidth; x++)
                FrameBuffer[rowStart + x] = DmgShades[0];

        if ((Lcdc & 0x02) != 0)
            RenderSprites(y, rowStart);
    }

    private void RenderBackgroundAndWindow(int y, int rowStart)
    {
        var windowEnabled = (Lcdc & 0x20) != 0 && Wy <= y && Wx <= 166;
        var windowDrawn = false;
        var signedTiles = (Lcdc & 0x10) == 0;

        for (var x = 0; x < ScreenWidth; x++)
        {
            int mapX, mapY;
            int mapBase;

            var inWindow = windowEnabled && x >= Wx - 7;
            if (inWindow)
            {
                mapBase = (Lcdc & 0x40) != 0 ? 0x1C00 : 0x1800;
                mapX = x - (Wx - 7);
                mapY = _windowLine;
                windowDrawn = true;
            }
            else
            {
                mapBase = (Lcdc & 0x08) != 0 ? 0x1C00 : 0x1800;
                mapX = (x + Scx) & 0xFF;
                mapY = (y + Scy) & 0xFF;
            }

            var tileIndexAddress = mapBase + (mapY / 8) * 32 + mapX / 8;
            int tileId = VramBank0[tileIndexAddress];
            if (signedTiles)
                tileId = 256 + (sbyte)tileId;

            // CGB per-tile attributes live in VRAM bank 1.
            var attributes = _colorMode ? VramBank1[tileIndexAddress] : (byte)0;
            var tileBank = (attributes & 0x08) != 0 ? VramBank1 : VramBank0;
            var flipX = (attributes & 0x20) != 0;
            var flipY = (attributes & 0x40) != 0;
            var priority = (attributes & 0x80) != 0;

            var pixelY = mapY & 7;
            if (flipY)
                pixelY = 7 - pixelY;
            var pixelX = mapX & 7;
            if (flipX)
                pixelX = 7 - pixelX;

            var tileRow = tileId * 16 + pixelY * 2;
            var low = tileBank[tileRow];
            var high = tileBank[tileRow + 1];
            var bit = 7 - pixelX;
            var colorIndex = ((high >> bit) & 1) << 1 | ((low >> bit) & 1);

            _bgColorIndex[x] = colorIndex;
            _bgPriority[x] = priority;

            FrameBuffer[rowStart + x] = _colorMode
                ? CgbColor(_bgPalette, attributes & 0x07, colorIndex)
                : DmgShades[(Bgp >> (colorIndex * 2)) & 3];
        }

        if (windowDrawn)
            _windowLine++;
    }

    private void RenderSprites(int y, int rowStart)
    {
        var height = (Lcdc & 0x04) != 0 ? 16 : 8;

        // Hardware scans OAM in order and keeps the first 10 on this line.
        Span<int> visible = stackalloc int[10];
        var count = 0;
        for (var i = 0; i < 40 && count < 10; i++)
        {
            var spriteY = Oam[i * 4] - 16;
            if (y >= spriteY && y < spriteY + height)
                visible[count++] = i;
        }

        // Draw lowest-priority first so higher priority overwrites.
        // DMG: smaller X wins (ties: earlier OAM entry). CGB: earlier OAM wins.
        Span<int> order = stackalloc int[10];
        visible[..count].CopyTo(order);
        if (!_colorMode)
        {
            for (var i = 1; i < count; i++) // insertion sort by X descending
            {
                var key = order[i];
                var keyX = Oam[key * 4 + 1];
                var j = i - 1;
                while (j >= 0 && (Oam[order[j] * 4 + 1] < keyX ||
                       (Oam[order[j] * 4 + 1] == keyX && order[j] < key)))
                {
                    order[j + 1] = order[j];
                    j--;
                }
                order[j + 1] = key;
            }
        }
        else
        {
            order[..count].Reverse();
        }

        var bgMasterPriority = _colorMode && (Lcdc & 0x01) == 0;

        for (var s = 0; s < count; s++)
        {
            var i = order[s];
            var spriteY = Oam[i * 4] - 16;
            var spriteX = Oam[i * 4 + 1] - 8;
            var tileId = Oam[i * 4 + 2];
            var attributes = Oam[i * 4 + 3];

            var flipX = (attributes & 0x20) != 0;
            var flipY = (attributes & 0x40) != 0;
            var behindBg = (attributes & 0x80) != 0;

            var line = y - spriteY;
            if (flipY)
                line = height - 1 - line;

            if (height == 16)
                tileId = (byte)(tileId & 0xFE);

            var bank = _colorMode && (attributes & 0x08) != 0 ? VramBank1 : VramBank0;
            var tileRow = tileId * 16 + line * 2;
            var low = bank[tileRow];
            var high = bank[tileRow + 1];

            for (var px = 0; px < 8; px++)
            {
                var x = spriteX + px;
                if (x < 0 || x >= ScreenWidth)
                    continue;

                var bit = flipX ? px : 7 - px;
                var colorIndex = ((high >> bit) & 1) << 1 | ((low >> bit) & 1);
                if (colorIndex == 0)
                    continue;

                // Background priority rules.
                if (!bgMasterPriority)
                {
                    if (_colorMode && _bgPriority[x] && _bgColorIndex[x] != 0)
                        continue;
                    if (behindBg && _bgColorIndex[x] != 0)
                        continue;
                }

                FrameBuffer[rowStart + x] = _colorMode
                    ? CgbColor(_objPalette, attributes & 0x07, colorIndex)
                    : DmgShades[(((attributes & 0x10) != 0 ? Obp1 : Obp0) >> (colorIndex * 2)) & 3];
            }
        }
    }

    private static uint CgbColor(byte[] paletteRam, int palette, int colorIndex)
    {
        var offset = palette * 8 + colorIndex * 2;
        var raw = paletteRam[offset] | (paletteRam[offset + 1] << 8);
        var r = raw & 0x1F;
        var g = (raw >> 5) & 0x1F;
        var b = (raw >> 10) & 0x1F;
        return 0xFF000000u
               | (uint)(((r << 3) | (r >> 2)) << 16)
               | (uint)(((g << 3) | (g >> 2)) << 8)
               | (uint)((b << 3) | (b >> 2));
    }
}
