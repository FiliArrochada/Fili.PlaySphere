using System;

namespace Fili.PlaySphere.Emulation.GameBoy;

/// <summary>
/// Sharp SM83 CPU interpreter (the LR35902 core used by every Game Boy).
/// Step() executes one instruction (or services one interrupt) and returns
/// the elapsed T-cycles at the current CPU clock.
/// </summary>
public sealed class Sm83Cpu
{
    private const byte FlagZ = 0x80;
    private const byte FlagN = 0x40;
    private const byte FlagH = 0x20;
    private const byte FlagC = 0x10;

    private readonly Mmu _mmu;

    public byte A, F, B, C, D, E, H, L;
    public ushort PC, SP;
    public bool Ime;
    public bool Halted;
    private bool _imePending;

    public Sm83Cpu(Mmu mmu) => _mmu = mmu;

    public void Reset(bool colorMode)
    {
        A = colorMode ? (byte)0x11 : (byte)0x01;
        F = 0xB0;
        B = 0x00; C = 0x13;
        D = 0x00; E = 0xD8;
        H = 0x01; L = 0x4D;
        SP = 0xFFFE;
        PC = 0x0100;
        Ime = false;
        Halted = false;
        _imePending = false;
    }

    internal void Save(System.IO.BinaryWriter w)
    {
        w.Write(A); w.Write(F); w.Write(B); w.Write(C); w.Write(D); w.Write(E); w.Write(H); w.Write(L);
        w.Write(PC); w.Write(SP); w.Write(Ime); w.Write(Halted); w.Write(_imePending);
    }

    internal void Load(System.IO.BinaryReader r)
    {
        A = r.ReadByte(); F = r.ReadByte(); B = r.ReadByte(); C = r.ReadByte();
        D = r.ReadByte(); E = r.ReadByte(); H = r.ReadByte(); L = r.ReadByte();
        PC = r.ReadUInt16(); SP = r.ReadUInt16(); Ime = r.ReadBoolean(); Halted = r.ReadBoolean(); _imePending = r.ReadBoolean();
    }

    private ushort BC { get => (ushort)((B << 8) | C); set { B = (byte)(value >> 8); C = (byte)value; } }
    private ushort DE { get => (ushort)((D << 8) | E); set { D = (byte)(value >> 8); E = (byte)value; } }
    private ushort HL { get => (ushort)((H << 8) | L); set { H = (byte)(value >> 8); L = (byte)value; } }
    private ushort AF { get => (ushort)((A << 8) | F); set { A = (byte)(value >> 8); F = (byte)(value & 0xF0); } }

    private bool FZ => (F & FlagZ) != 0;
    private bool FC => (F & FlagC) != 0;
    private bool FH => (F & FlagH) != 0;
    private bool FN => (F & FlagN) != 0;

    private void SetFlags(bool z, bool n, bool h, bool c) =>
        F = (byte)((z ? FlagZ : 0) | (n ? FlagN : 0) | (h ? FlagH : 0) | (c ? FlagC : 0));

    public int Step()
    {
        var pending = (byte)(_mmu.InterruptFlags & _mmu.InterruptEnable & 0x1F);

        if (Halted && pending != 0)
            Halted = false;

        if (Ime && pending != 0)
            return ServiceInterrupt(pending);

        if (Halted)
            return 4;

        if (_imePending)
        {
            Ime = true;
            _imePending = false;
        }

        return Execute(Fetch8());
    }

    private int ServiceInterrupt(byte pending)
    {
        Ime = false;
        for (var bit = 0; bit < 5; bit++)
        {
            if ((pending & (1 << bit)) == 0)
                continue;
            _mmu.InterruptFlags = (byte)(_mmu.InterruptFlags & ~(1 << bit));
            Push16(PC);
            PC = (ushort)(0x40 + bit * 8);
            return 20;
        }
        return 4;
    }

    // ---------------------------------------------------------------- fetch

    private byte Fetch8() => _mmu.Read(PC++);

    private ushort Fetch16()
    {
        var lo = Fetch8();
        var hi = Fetch8();
        return (ushort)(lo | (hi << 8));
    }

    private void Push16(ushort value)
    {
        _mmu.Write(--SP, (byte)(value >> 8));
        _mmu.Write(--SP, (byte)value);
    }

    private ushort Pop16()
    {
        var lo = _mmu.Read(SP++);
        var hi = _mmu.Read(SP++);
        return (ushort)(lo | (hi << 8));
    }

    /// <summary>r8 operand table: B C D E H L (HL) A.</summary>
    private byte GetR8(int index) => index switch
    {
        0 => B, 1 => C, 2 => D, 3 => E, 4 => H, 5 => L,
        6 => _mmu.Read(HL),
        _ => A
    };

    private void SetR8(int index, byte value)
    {
        switch (index)
        {
            case 0: B = value; break;
            case 1: C = value; break;
            case 2: D = value; break;
            case 3: E = value; break;
            case 4: H = value; break;
            case 5: L = value; break;
            case 6: _mmu.Write(HL, value); break;
            default: A = value; break;
        }
    }

    // ------------------------------------------------------------- execute

    private int Execute(byte op)
    {
        // LD r,r' block (0x40-0x7F, except 0x76 = HALT)
        if (op >= 0x40 && op <= 0x7F)
        {
            if (op == 0x76)
            {
                Halted = true;
                return 4;
            }
            var dst = (op >> 3) & 7;
            var src = op & 7;
            SetR8(dst, GetR8(src));
            return dst == 6 || src == 6 ? 8 : 4;
        }

        // ALU A,r block (0x80-0xBF)
        if (op >= 0x80 && op <= 0xBF)
        {
            var operand = GetR8(op & 7);
            Alu((op >> 3) & 7, operand);
            return (op & 7) == 6 ? 8 : 4;
        }

        switch (op)
        {
            case 0x00: return 4; // NOP
            case 0x10: Fetch8(); _mmu.OnStop(); return 4; // STOP (speed switch)

            // ---- 16-bit loads
            case 0x01: BC = Fetch16(); return 12;
            case 0x11: DE = Fetch16(); return 12;
            case 0x21: HL = Fetch16(); return 12;
            case 0x31: SP = Fetch16(); return 12;
            case 0x08: // LD (a16),SP
            {
                var address = Fetch16();
                _mmu.Write(address, (byte)SP);
                _mmu.Write((ushort)(address + 1), (byte)(SP >> 8));
                return 20;
            }
            case 0xF9: SP = HL; return 8;
            case 0xF8: // LD HL,SP+e8
            {
                HL = AddSpSigned();
                return 12;
            }

            // ---- 8-bit indirect loads
            case 0x02: _mmu.Write(BC, A); return 8;
            case 0x12: _mmu.Write(DE, A); return 8;
            case 0x22: _mmu.Write(HL, A); HL++; return 8;
            case 0x32: _mmu.Write(HL, A); HL--; return 8;
            case 0x0A: A = _mmu.Read(BC); return 8;
            case 0x1A: A = _mmu.Read(DE); return 8;
            case 0x2A: A = _mmu.Read(HL); HL++; return 8;
            case 0x3A: A = _mmu.Read(HL); HL--; return 8;

            // ---- LD r,d8
            case 0x06: B = Fetch8(); return 8;
            case 0x0E: C = Fetch8(); return 8;
            case 0x16: D = Fetch8(); return 8;
            case 0x1E: E = Fetch8(); return 8;
            case 0x26: H = Fetch8(); return 8;
            case 0x2E: L = Fetch8(); return 8;
            case 0x36: _mmu.Write(HL, Fetch8()); return 12;
            case 0x3E: A = Fetch8(); return 8;

            // ---- high-page / absolute loads
            case 0xE0: _mmu.Write((ushort)(0xFF00 + Fetch8()), A); return 12;
            case 0xF0: A = _mmu.Read((ushort)(0xFF00 + Fetch8())); return 12;
            case 0xE2: _mmu.Write((ushort)(0xFF00 + C), A); return 8;
            case 0xF2: A = _mmu.Read((ushort)(0xFF00 + C)); return 8;
            case 0xEA: _mmu.Write(Fetch16(), A); return 16;
            case 0xFA: A = _mmu.Read(Fetch16()); return 16;

            // ---- 16-bit inc/dec and ADD HL
            case 0x03: BC++; return 8;
            case 0x13: DE++; return 8;
            case 0x23: HL++; return 8;
            case 0x33: SP++; return 8;
            case 0x0B: BC--; return 8;
            case 0x1B: DE--; return 8;
            case 0x2B: HL--; return 8;
            case 0x3B: SP--; return 8;
            case 0x09: AddHl(BC); return 8;
            case 0x19: AddHl(DE); return 8;
            case 0x29: AddHl(HL); return 8;
            case 0x39: AddHl(SP); return 8;
            case 0xE8: SP = AddSpSigned(); return 16;

            // ---- 8-bit inc/dec
            case 0x04: B = Inc8(B); return 4;
            case 0x0C: C = Inc8(C); return 4;
            case 0x14: D = Inc8(D); return 4;
            case 0x1C: E = Inc8(E); return 4;
            case 0x24: H = Inc8(H); return 4;
            case 0x2C: L = Inc8(L); return 4;
            case 0x34: _mmu.Write(HL, Inc8(_mmu.Read(HL))); return 12;
            case 0x3C: A = Inc8(A); return 4;
            case 0x05: B = Dec8(B); return 4;
            case 0x0D: C = Dec8(C); return 4;
            case 0x15: D = Dec8(D); return 4;
            case 0x1D: E = Dec8(E); return 4;
            case 0x25: H = Dec8(H); return 4;
            case 0x2D: L = Dec8(L); return 4;
            case 0x35: _mmu.Write(HL, Dec8(_mmu.Read(HL))); return 12;
            case 0x3D: A = Dec8(A); return 4;

            // ---- ALU A,d8
            case 0xC6: Alu(0, Fetch8()); return 8;
            case 0xCE: Alu(1, Fetch8()); return 8;
            case 0xD6: Alu(2, Fetch8()); return 8;
            case 0xDE: Alu(3, Fetch8()); return 8;
            case 0xE6: Alu(4, Fetch8()); return 8;
            case 0xEE: Alu(5, Fetch8()); return 8;
            case 0xF6: Alu(6, Fetch8()); return 8;
            case 0xFE: Alu(7, Fetch8()); return 8;

            // ---- accumulator rotates (Z always cleared)
            case 0x07: A = Rlc(A, zFromResult: false); return 4;
            case 0x0F: A = Rrc(A, zFromResult: false); return 4;
            case 0x17: A = Rl(A, zFromResult: false); return 4;
            case 0x1F: A = Rr(A, zFromResult: false); return 4;

            // ---- misc accumulator/flags
            case 0x27: Daa(); return 4;
            case 0x2F: A = (byte)~A; F = (byte)(F | FlagN | FlagH); return 4;
            case 0x37: F = (byte)((F & FlagZ) | FlagC); return 4; // SCF
            case 0x3F: F = (byte)((F & FlagZ) | ((F & FlagC) ^ FlagC)); return 4; // CCF

            // ---- jumps
            case 0xC3: PC = Fetch16(); return 16;
            case 0xE9: PC = HL; return 4;
            case 0xC2: return JpConditional(!FZ);
            case 0xCA: return JpConditional(FZ);
            case 0xD2: return JpConditional(!FC);
            case 0xDA: return JpConditional(FC);
            case 0x18: return Jr(true);
            case 0x20: return Jr(!FZ);
            case 0x28: return Jr(FZ);
            case 0x30: return Jr(!FC);
            case 0x38: return Jr(FC);

            // ---- calls / returns
            case 0xCD: return Call(true);
            case 0xC4: return Call(!FZ);
            case 0xCC: return Call(FZ);
            case 0xD4: return Call(!FC);
            case 0xDC: return Call(FC);
            case 0xC9: PC = Pop16(); return 16;
            case 0xD9: PC = Pop16(); Ime = true; return 16; // RETI
            case 0xC0: return Ret(!FZ);
            case 0xC8: return Ret(FZ);
            case 0xD0: return Ret(!FC);
            case 0xD8: return Ret(FC);

            // ---- RST
            case 0xC7: case 0xCF: case 0xD7: case 0xDF:
            case 0xE7: case 0xEF: case 0xF7: case 0xFF:
                Push16(PC);
                PC = (ushort)(op & 0x38);
                return 16;

            // ---- stack
            case 0xC5: Push16(BC); return 16;
            case 0xD5: Push16(DE); return 16;
            case 0xE5: Push16(HL); return 16;
            case 0xF5: Push16(AF); return 16;
            case 0xC1: BC = Pop16(); return 12;
            case 0xD1: DE = Pop16(); return 12;
            case 0xE1: HL = Pop16(); return 12;
            case 0xF1: AF = Pop16(); return 12;

            // ---- interrupts
            case 0xF3: Ime = false; _imePending = false; return 4;
            case 0xFB: _imePending = true; return 4;

            // ---- CB prefix
            case 0xCB: return ExecuteCb(Fetch8());

            default:
                // Undefined opcodes lock a real CPU; treat as NOP for safety.
                return 4;
        }
    }

    private int ExecuteCb(byte op)
    {
        var reg = op & 7;
        var value = GetR8(reg);

        switch (op >> 6)
        {
            case 0: // rotates/shifts
                value = ((op >> 3) & 7) switch
                {
                    0 => Rlc(value, zFromResult: true),
                    1 => Rrc(value, zFromResult: true),
                    2 => Rl(value, zFromResult: true),
                    3 => Rr(value, zFromResult: true),
                    4 => Sla(value),
                    5 => Sra(value),
                    6 => Swap(value),
                    _ => Srl(value)
                };
                SetR8(reg, value);
                return reg == 6 ? 16 : 8;

            case 1: // BIT b,r
            {
                var bit = (op >> 3) & 7;
                var zero = (value & (1 << bit)) == 0;
                F = (byte)((F & FlagC) | (zero ? FlagZ : 0) | FlagH);
                return reg == 6 ? 12 : 8;
            }

            case 2: // RES b,r
                SetR8(reg, (byte)(value & ~(1 << ((op >> 3) & 7))));
                return reg == 6 ? 16 : 8;

            default: // SET b,r
                SetR8(reg, (byte)(value | (1 << ((op >> 3) & 7))));
                return reg == 6 ? 16 : 8;
        }
    }

    // ------------------------------------------------------------- helpers

    private void Alu(int operation, byte value)
    {
        switch (operation)
        {
            case 0: Add(value, withCarry: false); break;
            case 1: Add(value, withCarry: true); break;
            case 2: A = SubCore(value, withCarry: false); break;
            case 3: A = SubCore(value, withCarry: true); break;
            case 4:
                A &= value;
                SetFlags(A == 0, false, true, false);
                break;
            case 5:
                A ^= value;
                SetFlags(A == 0, false, false, false);
                break;
            case 6:
                A |= value;
                SetFlags(A == 0, false, false, false);
                break;
            default:
                SubCore(value, withCarry: false); // CP: discard result
                break;
        }
    }

    private void Add(byte value, bool withCarry)
    {
        var carry = withCarry && FC ? 1 : 0;
        var result = A + value + carry;
        var halfCarry = (A & 0x0F) + (value & 0x0F) + carry > 0x0F;
        SetFlags((byte)result == 0, false, halfCarry, result > 0xFF);
        A = (byte)result;
    }

    private byte SubCore(byte value, bool withCarry)
    {
        var carry = withCarry && FC ? 1 : 0;
        var result = A - value - carry;
        var halfBorrow = (A & 0x0F) - (value & 0x0F) - carry < 0;
        SetFlags((byte)result == 0, true, halfBorrow, result < 0);
        return (byte)result;
    }

    private byte Inc8(byte value)
    {
        var result = (byte)(value + 1);
        F = (byte)((F & FlagC) | (result == 0 ? FlagZ : 0) | ((value & 0x0F) == 0x0F ? FlagH : 0));
        return result;
    }

    private byte Dec8(byte value)
    {
        var result = (byte)(value - 1);
        F = (byte)((F & FlagC) | (result == 0 ? FlagZ : 0) | FlagN | ((value & 0x0F) == 0 ? FlagH : 0));
        return result;
    }

    private void AddHl(ushort value)
    {
        var result = HL + value;
        var halfCarry = (HL & 0x0FFF) + (value & 0x0FFF) > 0x0FFF;
        F = (byte)((F & FlagZ) | (halfCarry ? FlagH : 0) | (result > 0xFFFF ? FlagC : 0));
        HL = (ushort)result;
    }

    private ushort AddSpSigned()
    {
        var offset = (sbyte)Fetch8();
        var result = (ushort)(SP + offset);
        var halfCarry = (SP & 0x0F) + (offset & 0x0F) > 0x0F;
        var carry = (SP & 0xFF) + (offset & 0xFF) > 0xFF;
        SetFlags(false, false, halfCarry, carry);
        return result;
    }

    private void Daa()
    {
        int a = A;
        if (!FN)
        {
            if (FH || (a & 0x0F) > 0x09)
                a += 0x06;
            if (FC || a > 0x9F)
            {
                a += 0x60;
                F |= FlagC;
            }
        }
        else
        {
            if (FH)
                a -= 0x06;
            if (FC)
                a -= 0x60;
        }
        A = (byte)a;
        F = (byte)((F & (FlagN | FlagC)) | (A == 0 ? FlagZ : 0));
    }

    private byte Rlc(byte value, bool zFromResult)
    {
        var carry = (value & 0x80) != 0;
        var result = (byte)((value << 1) | (carry ? 1 : 0));
        SetFlags(zFromResult && result == 0, false, false, carry);
        return result;
    }

    private byte Rrc(byte value, bool zFromResult)
    {
        var carry = (value & 1) != 0;
        var result = (byte)((value >> 1) | (carry ? 0x80 : 0));
        SetFlags(zFromResult && result == 0, false, false, carry);
        return result;
    }

    private byte Rl(byte value, bool zFromResult)
    {
        var carry = (value & 0x80) != 0;
        var result = (byte)((value << 1) | (FC ? 1 : 0));
        SetFlags(zFromResult && result == 0, false, false, carry);
        return result;
    }

    private byte Rr(byte value, bool zFromResult)
    {
        var carry = (value & 1) != 0;
        var result = (byte)((value >> 1) | (FC ? 0x80 : 0));
        SetFlags(zFromResult && result == 0, false, false, carry);
        return result;
    }

    private byte Sla(byte value)
    {
        var carry = (value & 0x80) != 0;
        var result = (byte)(value << 1);
        SetFlags(result == 0, false, false, carry);
        return result;
    }

    private byte Sra(byte value)
    {
        var carry = (value & 1) != 0;
        var result = (byte)((value >> 1) | (value & 0x80));
        SetFlags(result == 0, false, false, carry);
        return result;
    }

    private byte Swap(byte value)
    {
        var result = (byte)((value << 4) | (value >> 4));
        SetFlags(result == 0, false, false, false);
        return result;
    }

    private byte Srl(byte value)
    {
        var carry = (value & 1) != 0;
        var result = (byte)(value >> 1);
        SetFlags(result == 0, false, false, carry);
        return result;
    }

    private int JpConditional(bool taken)
    {
        var target = Fetch16();
        if (!taken)
            return 12;
        PC = target;
        return 16;
    }

    private int Jr(bool taken)
    {
        var offset = (sbyte)Fetch8();
        if (!taken)
            return 8;
        PC = (ushort)(PC + offset);
        return 12;
    }

    private int Call(bool taken)
    {
        var target = Fetch16();
        if (!taken)
            return 12;
        Push16(PC);
        PC = target;
        return 24;
    }

    private int Ret(bool taken)
    {
        if (!taken)
            return 8;
        PC = Pop16();
        return 20;
    }
}
