using static System.Runtime.InteropServices.JavaScript.JSType;

namespace NesAsm.Emulator;

public class PPUInstance
{
    private const int CyclesPerScanlines = 341;
    private const int TotalScanlines = 262;

    public const ushort PPUCTRL = 0x2000;
    public const ushort PPUMASK = 0x2001;
    public const ushort PPUSTATUS = 0x2002;
    public const ushort OAMADDR = 0x2003;
    public const ushort OAMDATA = 0x2004;
    public const ushort PPUSCROLL = 0x2005;
    public const ushort PPUADDR = 0x2006;
    public const ushort PPUDATA = 0x2007;

    private readonly NesMemory _memory;

    public PPURenderer Renderer { get; init; }

    private readonly byte[] _oam = new byte[256];
    private readonly byte[] _vram = new byte[0x4000];

    private ushort _v;
    private ushort _t;
    private byte _fineX;
    private bool _w; // Scroll Latch

    private byte _ppuCtrl;
    private byte _ppuMask;
    private byte _ppuStatus;
    private byte _oamAddr;
    private byte _ppuScrollX;
    private byte _ppuScrollY;

    private readonly (int NametableIndex, byte ScrollXValue, byte ScrollYValue)[] _scrollRecord = new (int, byte, byte)[240];
    private void UpdateScrollPosition(bool isAddr = false, bool isScroll = false)
    {
        void Update(int line, (int NametableIndex, byte ScrollXValue, byte ScrollYValue) value)
        {
            _scrollRecord[line] = value;
            if (line != 0) Logger.Log($"{ToString(),-20} [{line:X2}] N {value.NametableIndex} X {value.ScrollXValue:X2} Y {value.ScrollYValue:X2} {(isAddr ? "A" : isScroll ? "S" : "C")}");
        }

        if (_scanline < 238)
        {
            if (isAddr)
            {
                // Compensate for nametable adjustments
                var nametable = InternalScrollY > Scanline ? InternalNametable : (InternalNametable + 2) % 4;
                var scrollY = InternalScrollY > Scanline ? InternalScrollY - _scanline : 240 - _scanline + InternalScrollY;
                Update(_scanline + 1, (nametable, InternalScrollX, (byte)(scrollY)));
            }
            else if (isScroll)
                Update(_scanline + 1, (InternalNametable, InternalScrollX, InternalScrollY));
            else // Ctrl
            {
                // Only Nametable can change from a wrtie to PPUCTRL
                Update(_scanline + 1, (InternalNametable, _scrollRecord[_scanline + 1].ScrollXValue, _scrollRecord[_scanline + 1].ScrollYValue));
            }

        }
        else
        {
            var line = _scanline >= 239 ? 0 : _scanline + 1;
            Update(line, (InternalNametable, InternalScrollX, InternalScrollY));
        }
    }

    private ushort _ppuAddr;
    private byte _ppuData;

    private bool _addrLatch;
    private bool _scrollLatch;

    private long _lastCpuCycle;
    private int _scanline;
    private int _scanlineCycle;
    private int _frame;

    public PPUInstance(NesMemory memory)
    {
        _memory = memory;
        
        Renderer = new PPURenderer(this);
    }

    public byte[] GetSaveState()
    {
        var buffer = new List<byte>();

        buffer.AddRange(_vram.AsSpan()[0x2000..0x3000]);
        buffer.AddRange(_oam);
        buffer.AddRange(Palettes);

        buffer.Add(_ppuCtrl);
        buffer.Add(_ppuMask);
        buffer.Add(_ppuStatus);
        buffer.Add(_oamAddr);
        buffer.Add(_ppuScrollX);
        buffer.Add(_ppuScrollY);
        buffer.Add((byte)(_ppuAddr >> 8));
        buffer.Add((byte)(_ppuAddr & 0xFF));
        buffer.Add(_ppuData);
        buffer.Add((byte)(_scanline >> 8));
        buffer.Add((byte)(_scanline & 0xFF));
        buffer.Add((byte)(_scanlineCycle >> 8));
        buffer.Add((byte)(_scanlineCycle & 0xFF));
        buffer.Add((byte)(_frame >> 8));
        buffer.Add((byte)(_frame & 0xFF));

        buffer.Add((byte)(_addrLatch ? 1 : 0));
        buffer.Add((byte)(_scrollLatch ? 1 : 0));
        buffer.AddRange(BitConverter.GetBytes(_lastCpuCycle));
        buffer.Add((byte)(VBlankStart ? 1 : 0));
        buffer.Add((byte)(NmiRequested ? 1 : 0));
        //_scrollXRecord
        buffer.Add((byte)((_sprite0Scanline ?? 0) >> 8));
        buffer.Add((byte)((_sprite0Scanline ?? 0) & 0xFF));
        buffer.Add((byte)((_sprite0ScanlineCycle ?? 0) >> 8));
        buffer.Add((byte)((_sprite0ScanlineCycle ?? 0) & 0xFF));
        buffer.Add(_ppuDataBuffer);

        return buffer.ToArray();
    }

    public void RestoreState(ReadOnlySpan<byte> state)
    {
        state[0..0x1000].CopyTo(_vram.AsSpan(0x2000));
        state[0x1000..0x1100].CopyTo(_oam.AsSpan());
        state[0x1100..0x1120].CopyTo(_vram.AsSpan(0x3F00));

        var index = 0x1120;
        _ppuCtrl = state[index++];
        _ppuMask = state[index++];
        _ppuStatus = state[index++];
        _oamAddr = state[index++];
        _ppuScrollX = state[index++];
        _ppuScrollY = state[index++];
        _ppuAddr = (ushort)(state[index++] << 8 | state[index++]);
        _ppuData = state[index++];
        _scanline = (ushort)(state[index++] << 8 | state[index++]);
        _scanlineCycle = (ushort)(state[index++] << 8 | state[index++]);
        _frame = (ushort)(state[index++] << 8 | state[index++]);

        _addrLatch = state[index++] != 0;
        _scrollLatch = state[index++] != 0;
        _lastCpuCycle = BitConverter.ToInt64(state.Slice(index, 8)); index += 8;
        VBlankStart = state[index++] != 0;
        NmiRequested = state[index++] != 0;
        //_scrollXRecord
        _sprite0Scanline = (ushort)(state[index++] << 8 | state[index++]);
        _sprite0ScanlineCycle = (ushort)(state[index++] << 8 | state[index++]);
        _ppuDataBuffer = state[index++];
    }

    public int Frame => _frame;

    public override string ToString() => $"F:{_frame} S:{_scanline} C:{_scanlineCycle}";

    public bool VBlankStart { get; set; }
    public bool NmiRequested { get; set; }

    public byte BackgroundColorIndex => _vram[0x3F00];
    public ReadOnlySpan<byte> Oam => _oam;
    public byte PpuCtrl => _ppuCtrl;
    public byte PpuMask => _ppuMask;
    public byte ScrollX => _ppuScrollX;
    public byte ScrollY => _ppuScrollY;
    public byte InternalScrollX => (byte)((_t & 0x1F) << 3 | _fineX);
    public byte InternalScrollY
    {
        get
        {
            var coarseY = (_t >> 5) & 0x1F;
            var fineY = (_t >> 12) & 0x07;
            var scrollY = coarseY << 3 | fineY;
            var oldY = ((_t & 0x3E0) >> 2 | _t >> 12);
            if (scrollY != oldY) { }
            return (byte)oldY;
        }
    }

    public byte InternalNametable => (byte)((_t >> 10) & 0x03);

    public (int NametableIndex, byte ScrollX, byte ScrollY)[] ScrollRecord => _scrollRecord;

    public int Scanline => _scanline;
    public int ScanlineCycle => _scanlineCycle;

    private ushort? _sprite0Scanline = null;
    private ushort? _sprite0ScanlineCycle = null;

    public ReadOnlySpan<byte> Palettes => _vram.AsSpan()[0x3F00..0x3F20];

    private byte _ppuDataBuffer = 0x0;

    public byte ReadRegister(ushort address)
    {
        byte result = 0x0;

        switch (address)
        {
            case PPUCTRL:
                return _ppuCtrl;
            case PPUSTATUS:
                result = _ppuStatus;
                _ppuStatus &= 0x3F;
                _addrLatch = false;
                return result;
            case OAMDATA:
                return _oam[_oamAddr];
            case PPUDATA:
                result = _ppuDataBuffer;
                _ppuDataBuffer = GetVram(_ppuAddr);
                if (_ppuAddr >= 0x3F00) result = _ppuDataBuffer;
                _ppuAddr += ((_ppuCtrl & 0x04) != 0) ? (ushort)32 : (ushort)1;
                return result;
        }

        return 0;
    }

    public void WriteRegister(ushort address, byte value)
    {
        switch (address)
        {
            case PPUCTRL:
                _ppuCtrl = value;
                _t = (ushort)(_t & 0xF3FF | (value & 0x03) << 10); // Nametable
                UpdateScrollPosition();
                break;
            case PPUMASK:
                _ppuMask = value;
                break;
            case PPUSTATUS:
                _ppuStatus &= 0x7F;
                break;
            case OAMADDR:
                _oamAddr = value;
                break;
            case OAMDATA:
                _oam[_oamAddr++] = value;
                break;
            case PPUSCROLL:
                if (value != 0) { } // Debug
                if (!_scrollLatch)
                {
                    _ppuScrollX = value;
                    _fineX = (byte)(value & 0x07);
                    _t = (ushort)(_t & 0xFFE0 | value >> 3); // Coarse X
                }
                else
                {
                    _ppuScrollY = value;
                    _t = (ushort)(_t & 0x8FFF | (value & 0x07) << 12); // Fine Y
                    _t = (ushort)(_t & 0xFC1F | (value & 0xF8) << 2); // Coarse Y
                }
                UpdateScrollPosition(isScroll: true);
                _scrollLatch = !_scrollLatch;
                break;
            case PPUADDR:
                if (_addrLatch)
                {
                    _t = (ushort)(_t & 0xFF00 | value);
                    _v = _t;
                }
                else
                    _t = (ushort)(_t & 0x00FF | value << 8);

                UpdateScrollPosition(isAddr: true);
                _ppuAddr = _t;
                _addrLatch = !_addrLatch;
                break;
            case PPUDATA:
                _ppuData = value;
                WriteVRAM(_ppuAddr, _ppuData);
                _ppuAddr += ((_ppuCtrl & 0x04) != 0) ? (ushort)32 : (ushort)1;
                _v = _ppuAddr;
                break;
            default:
                throw new NotImplementedException($"PPU Register write not implemented for address {address:X4}");
        }
    }

    public void WriteOAMDMA(byte value)
    {
        var baseAddress = value << 8;
        for (int i = 0; i < 256; i++)
        {
            var t = _memory.Read((ushort)(baseAddress + i));
            _oam[_oamAddr++] = t;
        }
    }

    public byte GetVram(ushort address)
    {
        if (address >= 0x3F00 && address < 0x3F20) { } // Debug

        if (address >= 0x0 && address <= 0x1FFF)
            return _memory.Cart.ReadChrMemory(address);
        else if (address >= 0x2000 && address <= 0x3EFF)
        {
            var mirroredAddress = GetMirrorVRAMAddress(address);
            return _vram[mirroredAddress];
        }
        else if (address >= 0x3F00 && address <= 0x3FFF)
        {
            int mirroredAddress = address & 0x1F;
            if ((mirroredAddress & 0x03) == 0x00) mirroredAddress = 0x00;
            return _vram[0x3F00 | mirroredAddress];
        }
        else
            throw new InvalidOperationException($"{address:X4} out of range");
    }

    public byte GetVramNametable(ushort address)
    {
        if (address >= 0x2000 && address <= 0x3EFF)
        {
            return _vram[address];
        }
        else
            throw new InvalidOperationException($"{address:X4} out of range");
    }

    public void WriteVRAM(ushort address, byte value)
    {
        if (address == 0x3F10 && address < 0x3F20) { } // Debug

        if (address <= 0x1FFF)
            _memory.Cart.WriteChrMemory(address, value);
        else if (address >= 0x2000 && address <= 0x3EFF)
        {
            var mirroredAddress = GetMirrorVRAMAddress(address);
            _vram[mirroredAddress] = value;
        }
        else if (address >= 0x3F00 && address <= 0x3FFF)
        {
            int mirroredAddress = address & 0x1F;
            if ((mirroredAddress & 0x03) == 0x00 && mirroredAddress >= 0x10) mirroredAddress -= 0x10;
            _vram[0x3F00 | mirroredAddress] = value;
        }
        else
            throw new InvalidOperationException($"{address:X4} out of range");
    }

    private ushort GetMirrorVRAMAddress(ushort address)
    {
        var nametableOffset = address & 0x0FFF;
        var tableIndex = nametableOffset / 0x400;
        var tableOffset = nametableOffset % 0x400;

        return _memory.Cart.Mirroring switch
        {
            MirroringMode.Horizontal => (ushort)((tableIndex / 2) * 0x400 + tableOffset + 0x2000),
            MirroringMode.Vertical => (ushort)((tableIndex % 2) * 0x400 + tableOffset + 0x2000),
            MirroringMode.SingleScreenA => (ushort)(tableOffset + 0x2000),
            MirroringMode.SingleScreenB => (ushort)(tableOffset + 0x2400),
            _ => address
        };
    }

    public void SetSprite0HitAt(ushort scanline, ushort x)
    {
        if (_sprite0Scanline != null) return;
        _sprite0Scanline = (byte)(scanline - 1);
        _sprite0ScanlineCycle = (ushort)(x * 3);
    }

    public void RunToCycle(long cpuCycles)
    {
        for (long i = _lastCpuCycle; i < cpuCycles; i++)
            for (int j = 0; j < 3; j++)
            {
                if (_scanline == 0 && _scanlineCycle == 0)
                {
                    _ppuStatus &= 0x3F;
                    _scrollRecord[_scanline + 1] = _scrollRecord[_scanline];
                }

                _scanlineCycle++;

                if (_scanlineCycle >= CyclesPerScanlines)
                {
                    _scanlineCycle = 0;
                    _scanline++;

                    if (_scanline < 239)
                        _scrollRecord[_scanline + 1] = _scrollRecord[_scanline];

                    if (_scanline == TotalScanlines)
                    {
                        _frame++;
                        _scanline = 0;
                    }
                }

                if (_scanline == 241 && _scanlineCycle == 0)
                {
                    _sprite0Scanline = null;

                    VBlankStart = true;
                    _ppuStatus |= 0x80;
                    if ((_ppuCtrl & 0x80) != 0)
                    {
                        NmiRequested = true;
                    }
                }

                if (_scanline == 261) _v = _t;

                if (_sprite0Scanline.HasValue && _sprite0ScanlineCycle.HasValue &&_scanline == _sprite0Scanline.Value && _scanlineCycle >= _sprite0ScanlineCycle.Value)
                {
                    _ppuStatus |= 0x40;
                }
            }

        _lastCpuCycle = cpuCycles;
    }
}
