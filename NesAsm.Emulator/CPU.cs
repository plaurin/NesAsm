using NesAsm.Emulator.AddressModes;
using NesAsm.Emulator.Instructions;

namespace NesAsm.Emulator;

public class CPU
{
    private readonly NesMemory _memory;

    private byte _a;
    private byte _x;
    private byte _y;
    private byte _sp;
    private ushort _pc;
    private long _cycles;

    private bool _carry;
    private bool _zero;
    private bool _negative;
    private bool _interrupt;
    private bool _overflow;
    private bool _decimal;
    private bool _bFlags;

    public CPU(NesMemory memory)
    {
        _memory = memory;
        InitInstructions();
    }

    public NesMemory Memory => _memory;
    public Cart Cart => _memory.Cart;

    public byte[] GetSaveState()
    {
        var buffer = new List<byte>
        {
            _a,
            _x,
            _y,
            P,
            (byte)(_pc >> 8),
            (byte)(_pc & 0xFF),
            _sp
        };

        return buffer.ToArray();
    }

    public void RestoreState(ReadOnlySpan<byte> state)
    {
        _a = state[0];
        _x = state[1];
        _y = state[2];
        SetP(state[3]);
        _pc = (ushort)(state[4] << 8 | state[5]);
        _sp = state[6];
    }

    public byte A => _a;
    public byte X => _x;
    public byte Y => _y;
    public byte  P => (byte)(
        (_negative ? 0x80 : 0) +
        (_overflow ? 0x40 : 0) +
        0x20 +
        (_bFlags ? 0x10 : 0) +
        (_decimal ? 0x08 : 0) +
        (_interrupt ? 0x04 : 0) +
        (_zero ? 0x02 : 0) +
        (_carry ? 0x01 : 0));

    public byte SP => _sp;
    public ushort PC => _pc;
    public long Cycles => _cycles;
    public bool Carry => _carry;
    public bool Zero => _zero;
    public bool Negative => _negative;
    public bool Interrupt => _interrupt;
    public bool Overflow => _overflow;
    public bool Decimal => _decimal;

    public void Init()
    {
        _cycles = 7;

        _a = 0;
        _x = 0;
        _y = 0;

        _pc = Cart.ResetAddress;
        _sp = 0xFD;

        _carry = false;
        _zero = false;
        _negative = false;
        _interrupt = true;
        _overflow = false;
        _decimal = false;
        _bFlags = false;
    }

    public void Reset()
    {
        _a = 0;
        _x = 0;
        _y = 0;

        _pc = Cart.ResetAddress;
        _sp = 0xFD;
        SetP(0x24);
    }

    public override string ToString() => $"""
        PC:{_pc:X4} A:{_a:X2} X:{_x:X2} Y:{_y:X2} 
        {(_carry ? "C" : "c")}{(_zero ? "Z" : "z")}{(_negative ? "N" : "n")}{(_interrupt ? "I" : "i")} 
        S:{_sp:X2} [{string.Join(" ", Stack.Select(b => b.ToString("X2")))}]
        """;

    private byte[] Stack => Enumerable.Range(_sp + 1, 0xFF - _sp).Select(x => (byte)x).Select(b => _memory.Peek((ushort)(0x100 + b))).ToArray();

    // ----- Set -----

    public void SetA_NZ(byte value)
    {
        _a = value;
        FlagNZ(_a);
    }

    public void SetX_NZ(byte value)
    {
        _x = value;
        FlagNZ(_x);
    }

    public void SetY_NZ(byte value)
    {
        _y = value;
        FlagNZ(_y);
    }

    private void SetP(byte value)
    {
        _negative = (value & 0x80) == 0x80;
        _overflow = (value & 0x40) == 0x40;
        _decimal = (value & 0x08) == 0x08;
        _interrupt = (value & 0x04) == 0x04;
        _zero = (value & 0x02) == 0x02;
        _carry = (value & 0x01) == 0x01;
    }

    public void SetSP(byte value) => _sp = value;
    public void SetPC(ushort address) => _pc = address;

    public void SetC(bool value) => _carry = value;
    public void SetZ(bool value) => _zero = value;
    public void SetN(bool value) => _negative = value;
    public void SetI(bool value) => _interrupt = value;
    public void SetO(bool value) => _overflow = value;
    public void SetD(bool value) => _decimal = value;

    public void PushStack(ushort address)
    {
        PushStack((byte)(address / 256));
        PushStack((byte)(address % 256));
    }

    public void PushStack(byte value)
    {
        _memory.Write((ushort)(0x100 + _sp), value, shouldRecord: false);
        _sp -= 1;
    }

    public byte PopStack()
    {
        _sp += 1;
        return _memory.Peek((ushort)(0x100 + _sp));
    }

    public void PushFlagsOnStack()
    {
        var value = (byte)(P | 0x10); // B flag alsways 1 when pushed on stack

        PushStack(value);
    }

    public void PullFlagsFromStack()
    {
        var value = PopStack();
        SetP(value);
        //_negative = (value & 0x80) == 0x80;
        //_overflow = (value & 0x40) == 0x40;
        //_decimal = (value & 0x08) == 0x08;
        //_interrupt = (value & 0x04) == 0x04;
        //_zero = (value & 0x02) == 0x02;
        //_carry = (value & 0x01) == 0x01;
    }

    // ----- Instructions init -----

    private readonly Instruction[] _instructionSet = new Instruction[256];
    private void InitInstructions()
    {
        var accumulator = new Accumulator(this);
        var immediate = new Immediate(this);
        var zeroPage = new ZeroPage(this);
        var zeroPageX = new ZeroPageX(this);
        var zeroPageY = new ZeroPageY(this);
        var absolute = new Absolute(this);
        var absoluteX = new AbsoluteX(this);
        var absoluteY = new AbsoluteY(this);
        var indirect = new  Indirect(this);
        var indirectX = new IndirectX(this);
        var indirectY = new IndirectY(this);
        var implied = new Implied();

        void Init(Instruction instruction)
        {
            if (_instructionSet[instruction.Opcode] != null) throw new InvalidOperationException($"Already set {instruction.Opcode}");
            _instructionSet[instruction.Opcode] = instruction;
        }

        // Access
        Init(new LDA(this, 0xA9, immediate, 2));
        Init(new LDA(this, 0xA5, zeroPage, 3));
        Init(new LDA(this, 0xB5, zeroPageX, 4));
        Init(new LDA(this, 0xAD, absolute, 4));
        Init(new LDA(this, 0xBD, absoluteX, 4));
        Init(new LDA(this, 0xB9, absoluteY, 4));
        Init(new LDA(this, 0xA1, indirectX, 6));
        Init(new LDA(this, 0xB1, indirectY, 5));

        Init(new STA(this, 0x85, zeroPage, 3));
        Init(new STA(this, 0x95, zeroPageX, 4));
        Init(new STA(this, 0x8D, absolute, 4));
        Init(new STA(this, 0x9D, absoluteX, 5));
        Init(new STA(this, 0x99, absoluteY, 5));
        Init(new STA(this, 0x81, indirectX, 6));
        Init(new STA(this, 0x91, indirectY, 6));

        Init(new LDX(this, 0xA2, immediate, 2));
        Init(new LDX(this, 0xA6, zeroPage, 3));
        Init(new LDX(this, 0xB6, zeroPageY, 4));
        Init(new LDX(this, 0xAE, absolute, 4));
        Init(new LDX(this, 0xBE, absoluteY, 4));

        Init(new STX(this, 0x86, zeroPage, 3));
        Init(new STX(this, 0x96, zeroPageY, 4));
        Init(new STX(this, 0x8E, absolute, 4));

        Init(new LDY(this, 0xA0, immediate, 2));
        Init(new LDY(this, 0xA4, zeroPage, 3));
        Init(new LDY(this, 0xB4, zeroPageX, 4));
        Init(new LDY(this, 0xAC, absolute, 4));
        Init(new LDY(this, 0xBC, absoluteX, 4));

        Init(new STY(this, 0x84, zeroPage, 3));
        Init(new STY(this, 0x94, zeroPageX, 4));
        Init(new STY(this, 0x8C, absolute, 4));

        // Transfert
        Init(new TAX(this)); // Implied
        Init(new TXA(this)); // Implied
        Init(new TAY(this)); // Implied
        Init(new TYA(this)); // Implied

        // Arithmetic
        Init(new ADC(this, 0x69, immediate, 2));
        Init(new ADC(this, 0x65, zeroPage, 3));
        Init(new ADC(this, 0x75, zeroPageX, 4));
        Init(new ADC(this, 0x6D, absolute, 4));
        Init(new ADC(this, 0x7D, absoluteX, 4));
        Init(new ADC(this, 0x79, absoluteY, 4));
        Init(new ADC(this, 0x61, indirectX, 6));
        Init(new ADC(this, 0x71, indirectY, 5));

        Init(new SBC(this, 0xE9, immediate, 2));
        Init(new SBC(this, 0xE5, zeroPage, 3));
        Init(new SBC(this, 0xF5, zeroPageX, 4));
        Init(new SBC(this, 0xED, absolute, 4));
        Init(new SBC(this, 0xFD, absoluteX, 4));
        Init(new SBC(this, 0xF9, absoluteY, 4));
        Init(new SBC(this, 0xE1, indirectX, 6));
        Init(new SBC(this, 0xF1, indirectY, 5));

        Init(new INC(this, 0xE6, zeroPage, 5));
        Init(new INC(this, 0xF6, zeroPageX, 6));
        Init(new INC(this, 0xEE, absolute, 6));
        Init(new INC(this, 0xFE, absoluteX, 7));

        Init(new DEC(this, 0xC6, zeroPage, 5));
        Init(new DEC(this, 0xD6, zeroPageX, 6));
        Init(new DEC(this, 0xCE, absolute, 6));
        Init(new DEC(this, 0xDE, absoluteX, 7));

        Init(new INX(this)); // Implied
        Init(new DEX(this)); // Implied
        Init(new INY(this)); // Implied
        Init(new DEY(this)); // Implied

        // Shift
        Init(new ASL(this, 0x0A, accumulator, 2));
        Init(new ASL(this, 0x06, zeroPage, 5));
        Init(new ASL(this, 0x16, zeroPageX, 6));
        Init(new ASL(this, 0x0E, absolute, 6));
        Init(new ASL(this, 0x1E, absoluteX, 7));

        Init(new LSR(this, 0x4A, accumulator, 2));
        Init(new LSR(this, 0x46, zeroPage, 5));
        Init(new LSR(this, 0x56, zeroPageX, 6));
        Init(new LSR(this, 0x4E, absolute, 6));
        Init(new LSR(this, 0x5E, absoluteX, 7));

        Init(new ROL(this, 0x2A, accumulator, 2));
        Init(new ROL(this, 0x26, zeroPage, 5));
        Init(new ROL(this, 0x36, zeroPageX, 6));
        Init(new ROL(this, 0x2E, absolute, 6));
        Init(new ROL(this, 0x3E, absoluteX, 7));

        Init(new ROR(this, 0x6A, accumulator, 2));
        Init(new ROR(this, 0x66, zeroPage, 5));
        Init(new ROR(this, 0x76, zeroPageX, 6));
        Init(new ROR(this, 0x6E, absolute, 6));
        Init(new ROR(this, 0x7E, absoluteX, 7));

        // Bitwise
        Init(new AND(this, 0x29, immediate, 2));
        Init(new AND(this, 0x25, zeroPage, 3));
        Init(new AND(this, 0x35, zeroPageX, 4));
        Init(new AND(this, 0x2D, absolute, 4));
        Init(new AND(this, 0x3D, absoluteX, 4));
        Init(new AND(this, 0x39, absoluteY, 4));
        Init(new AND(this, 0x21, indirectX, 6));
        Init(new AND(this, 0x31, indirectY, 5));

        Init(new ORA(this, 0x09, immediate, 2));
        Init(new ORA(this, 0x05, zeroPage, 3));
        Init(new ORA(this, 0x15, zeroPageX, 4));
        Init(new ORA(this, 0x0D, absolute, 4));
        Init(new ORA(this, 0x1D, absoluteX, 4));
        Init(new ORA(this, 0x19, absoluteY, 4));
        Init(new ORA(this, 0x01, indirectX, 6));
        Init(new ORA(this, 0x11, indirectY, 5));

        Init(new EOR(this, 0x49, immediate, 2));
        Init(new EOR(this, 0x45, zeroPage, 3));
        Init(new EOR(this, 0x55, zeroPageX, 4));
        Init(new EOR(this, 0x4D, absolute, 4));
        Init(new EOR(this, 0x5D, absoluteX, 4));
        Init(new EOR(this, 0x59, absoluteY, 4));
        Init(new EOR(this, 0x41, indirectX, 6));
        Init(new EOR(this, 0x51, indirectY, 5));

        Init(new BIT(this, 0x24, zeroPage, 3));
        Init(new BIT(this, 0x2C, absolute, 4));

        // Compare
        Init(new CMP(this, 0xC9, immediate, 2));
        Init(new CMP(this, 0xC5, zeroPage, 3));
        Init(new CMP(this, 0xD5, zeroPageX, 4));
        Init(new CMP(this, 0xCD, absolute, 4));
        Init(new CMP(this, 0xDD, absoluteX, 4));
        Init(new CMP(this, 0xD9, absoluteY, 4));
        Init(new CMP(this, 0xC1, indirectX, 6));
        Init(new CMP(this, 0xD1, indirectY, 5));

        Init(new CPX(this, 0xE0, immediate, 2));
        Init(new CPX(this, 0xE4, zeroPage, 3));
        Init(new CPX(this, 0xEC, absolute, 4));

        Init(new CPY(this, 0xC0, immediate, 2));
        Init(new CPY(this, 0xC4, zeroPage, 3));
        Init(new CPY(this, 0xCC, absolute, 4));

        // Branch
        Init(new BCC(this)); // Relative
        Init(new BCS(this)); // Relative
        Init(new BEQ(this)); // Relative
        Init(new BNE(this)); // Relative
        Init(new BPL(this)); // Relative
        Init(new BMI(this)); // Relative
        Init(new BVC(this)); // Relative
        Init(new BVS(this)); // Relative

        // Jump
        Init(new JMP(this, 0x4C, absolute, 3));
        Init(new JMP(this, 0x6C, indirect, 5));
        
        Init(new JSR(this, 0x20, absolute, 6));

        Init(new RTS(this)); // Implied
        Init(new BRK(this)); // Implied
        Init(new RTI(this)); // Implied

        // Stack
        Init(new PHA(this)); // Implied
        Init(new PLA(this)); // Implied
        Init(new PHP(this)); // Implied
        Init(new PLP(this)); // Implied
        Init(new TXS(this)); // Implied
        Init(new TSX(this)); // Implied

        // Flags
        Init(new CLC(this)); // Implied
        Init(new SEC(this)); // Implied
        Init(new CLI(this)); // Implied
        Init(new SEI(this)); // Implied
        Init(new CLD(this)); // Implied
        Init(new SED(this)); // Implied
        Init(new CLV(this)); // Implied

        // NOP
        Init(new NOP(this, 0xEA, implied, 2));

        // Unofficial NOPs
        Init(new NOP(this, 0x04, zeroPage, 3, isOfficialOpCode: false));
        Init(new NOP(this, 0x44, zeroPage, 3, isOfficialOpCode: false));
        Init(new NOP(this, 0x64, zeroPage, 3, isOfficialOpCode: false));

        Init(new NOP(this, 0x0C, absolute, 4, isOfficialOpCode: false));

        Init(new NOP(this, 0x14, indirectX, 4, isOfficialOpCode: false));
        Init(new NOP(this, 0x34, indirectX, 4, isOfficialOpCode: false));
        Init(new NOP(this, 0x54, indirectX, 4, isOfficialOpCode: false));
        Init(new NOP(this, 0x74, indirectX, 4, isOfficialOpCode: false));
        Init(new NOP(this, 0xD4, indirectX, 4, isOfficialOpCode: false));
        Init(new NOP(this, 0xF4, indirectX, 4, isOfficialOpCode: false));

        Init(new NOP(this, 0x80, immediate, 2, isOfficialOpCode: false));

        Init(new NOP(this, 0x1A, implied, 2, isOfficialOpCode: false));
        Init(new NOP(this, 0x3A, implied, 2, isOfficialOpCode: false));
        Init(new NOP(this, 0x5A, implied, 2, isOfficialOpCode: false));
        Init(new NOP(this, 0x7A, implied, 2, isOfficialOpCode: false));
        Init(new NOP(this, 0xDA, implied, 2, isOfficialOpCode: false));
        Init(new NOP(this, 0xFA, implied, 2, isOfficialOpCode: false));

        Init(new NOP(this, 0x1C, absoluteX, 4, isOfficialOpCode: false));
        Init(new NOP(this, 0x3C, absoluteX, 4, isOfficialOpCode: false));
        Init(new NOP(this, 0x5C, absoluteX, 4, isOfficialOpCode: false));
        Init(new NOP(this, 0x7C, absoluteX, 4, isOfficialOpCode: false));
        Init(new NOP(this, 0xDC, absoluteX, 4, isOfficialOpCode: false));
        Init(new NOP(this, 0xFC, absoluteX, 4, isOfficialOpCode: false));
    }

    // ----- Execution -----

    public Instruction RunNextInstruction()
    {
        var opcode = _memory.Peek(_pc);

        var instruction = _instructionSet[opcode];
        var spentCycles = instruction.Execute();

        _cycles += spentCycles;
        _pc = (ushort)(_pc + instruction.Bytes);

        return instruction;
    }

    public void RunNmi()
    {
        // SetFlag(FLAG_B, false);
        // SetFlag(FLAG_UNUSED, true);
        PushStack(_pc);
        PushFlagsOnStack();
        _interrupt = true;

        SetPC(Cart.NmiAddress);
        _cycles += 7;
    }

    public Instruction GetInstructionAt(ushort address)
    {
        var opcode = _memory.Peek(address);
        var instruction = _instructionSet[opcode];
        return instruction;
    }

    public byte PeekByteArgument() => _memory.PeekByteArgument(_pc);
    public ushort PeekWordArgument() => _memory.PeekWordArgument(_pc);

    public void FlagNZ(byte value)
    {
        _zero = value == 0;
        _negative = (value >> 7) == 1;
    }

    private void FlagNZC(int value)
    {
        _zero = value == 0;
        _negative = (value >> 7) == 1;
        _carry = value > 0xFF;
    }
}
