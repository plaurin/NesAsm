namespace NesAsm.Emulator;

public class NesMemory
{
    public byte[] _ram = new byte[0x800];
    private CPU _cpu = null!;
    private PPUInstance _ppu = null!;

    public NesMemory(Cart cart)
    {
        Cart = cart;
    }

    public Cart Cart { get; init; }

    public Dictionary<ushort, HashSet<ushort>> Reads { get; } = [];

    public Dictionary<ushort, HashSet<ushort>> Writes { get; } = [];

    public void SetCPU(CPU cpu) => _cpu = cpu;
    public void SetPPU(PPUInstance ppu) => _ppu = ppu;

    private readonly List<(ushort Address, byte Value, byte? Compare)> _activeCheatsInfo = [];
    public void RefreshCheats(IEnumerable<(ushort Address, byte Value, byte? Compare)> activeCheatsInfo)
    {
        _activeCheatsInfo.Clear();
        _activeCheatsInfo.AddRange(activeCheatsInfo);
    }

    public byte Read(ushort address)
    {
        var value = Peek(address);

        RecordAccess(address, _cpu.PC, Reads);

        return value;
    }

    public byte Peek(ushort address)
    {
        byte result = 0;
        if (address < 0x800)
            result = _ram[address];
        else if (address == 0x4016) // Input player 1
            result = InputManager.ReadBuffer();
        else if (address == 0x4017) // Input player 2
            result = InputManager.ReadBufferPlayer2();
        else if (address >= 0x6000 && address <= 0xFFFF)
            result = Cart.ReadPrgMemory(address);
        else if (address >= 0x2000 && address <= 0x3FFF)
            result = _ppu.ReadRegister(address);
        else
        { }

        for (int i = 0; i < _activeCheatsInfo.Count; i++)
        {
            var (Address, Value, Compare) = _activeCheatsInfo[i];
            if (Address == address)
            {
                if (!Compare.HasValue || result == Compare.Value)
                {
                    return Value;
                }
            }
        }

        return result;
    }

    public byte PeekByteArgument(ushort baseAddress)
    {
        if (baseAddress >= 0x6000 && baseAddress <= 0xFFFF)
            return Cart.ReadByteArgument(baseAddress);
        else if (baseAddress >= 0x0 && baseAddress < 0x800)
            return _ram[baseAddress + 1];

        return 0; // should throw
    }

    public ushort PeekWordArgument(ushort baseAddress)
    {
        if (baseAddress >= 0x6000 && baseAddress <= 0xFFFF)
            return Cart.ReadWordArgument(baseAddress);

        return 0; // should throw
    }

    public void Write(ushort address, byte value, bool? shouldRecord = true)
    {
        if ((address == 0x2000 || address == 0x2005 || address == 0x2006) && _ppu.Scanline < 240)
            Logger.LogAppend($"PC {_cpu.PC:X4} ");

        if (address < 0x800)
            _ram[address] = value;
        else if (address >= 0x2000 && address <= 0x3FFF)
            _ppu.WriteRegister(address, value);
        else if (address == 0x4014) // OAMDMA
            _ppu.WriteOAMDMA(value);
        else if (address >= 0x4000 && address <= 0x4013 || address == 0x4015) { } //APU
        else if (address == 0x4016) // Input player 1
        {
            if ((value & 1) != 0) InputManager.TransfertStateToBuffer();
        }
        else if (address == 0x4017) // Input player 2
        {
            //if ((value & 1) != 0) InputManager.TransfertStateToBuffer();
        }
        else if (address >= 0x6000 && address <= 0xFFFF)
        {
            Cart.WritePrgMemory(address, value);
        }
        else
        {
            throw new NotImplementedException();
        }
        // TODO PPU and others

        if (shouldRecord ?? true)
            RecordAccess(address, _cpu.PC, Writes);
    }

    private static void RecordAccess(ushort address, ushort pc, Dictionary<ushort, HashSet<ushort>> dict)
    {
        if (!dict.TryGetValue(pc, out var hashset))
        {
            hashset = [];
            dict.TryAdd(pc, hashset);
        }
        hashset.Add(address);
    }
}
