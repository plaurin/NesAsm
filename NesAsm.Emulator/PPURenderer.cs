namespace NesAsm.Emulator;

public class PPURenderer
{
    private readonly PPUInstance _ppu;

    private readonly byte[][] _nametables = [ new byte[256 * 240], new byte[256 * 240], new byte[256 * 240], new byte[256 * 240] ];
    private readonly byte[][] _chrTables = [ new byte[128 * 128], new byte[128 * 128] ];
    private byte[][] _palettes = [new byte[4], new byte[4], new byte[4], new byte[4], new byte[4], new byte[4], new byte[4], new byte[4], new byte[4]];

    public PPURenderer(PPUInstance ppu)
    {
        _ppu = ppu;
    }

    private int BackgroundPatternTableIndex => ((_ppu.PpuCtrl & 0x10) != 0) ? 1 : 0;
    private int SpritePatternTableIndex => ((_ppu.PpuCtrl & 0x08) != 0) ? 1 : 0;

    public byte[][] DrawNametables()
    {
        DrawBackgroundPixels(0);
        DrawBackgroundPixels(1);
        DrawBackgroundPixels(2);
        DrawBackgroundPixels(3);

        return _nametables;
    }

    private void DrawBackgroundPixels(byte nametableIndex)
    {
        LoadPaletteColors();

        (int nametableX, int nametableY) GetNametablePosition(int screenX, int screenY) => (screenX / 8, screenY / 8);
        (int patternX, int patternY) GetPatternTablePosition(int screenX, int screenY) => (screenX % 8, screenY % 8);
        (int attributeX, int attributeY) GetAttributeTablePosition(int nametableX, int nametableY) => (nametableX / 4, nametableY / 4);
        byte GetPatternIndex(int nametableIndex, int nametableX, int nametableY) => _ppu.GetVram((ushort)(0x2000 + nametableIndex * 0x400 + nametableY * 32 + nametableX));
        byte GetAttributeTable(int tableIndex, int x, int y) => _ppu.GetVram((ushort)(0x23C0 + tableIndex * 0x400 + y * 8 + x));
        byte GetBackgroundPaletteColor(int paletteIndex, int colorIndex) => _palettes[paletteIndex][colorIndex];

        for (int y = 0; y < 240; y++)
            for (int x = 0; x < 256; x++)
            {
                var (nametableX, nametableY) = GetNametablePosition(x, y);

                var patternIndex = GetPatternIndex(nametableIndex, nametableX, nametableY);
                var (patternX, patternY) = GetPatternTablePosition(x, y);
                var colorIndex = GetPatternTableColorIndex(BackgroundPatternTableIndex, (patternIndex % 16) * 8 + patternX, (patternIndex / 16) * 8 + patternY);

                if (colorIndex != 0)
                {
                    var (attributeX, attributeY) = GetAttributeTablePosition(nametableX, nametableY);
                    var attributeValue = GetAttributeTable(nametableIndex, attributeX, attributeY);

                    // Decode Attribute Data
                    var bitIndex = (nametableX % 2) * 0x04 + (nametableY % 2) * 0x10 + 1;
                    var bitIndex2 = (0x03 << ((nametableX / 2 % 2) * 2 + (nametableY / 2 % 2) * 4));
                    var bitIndex3 = (nametableX / 2 % 2) * 2 + (nametableY / 2 % 2) * 4;
                    var bit0 = attributeValue & bitIndex;
                    var bit1 = attributeValue & (bitIndex << 1);
                    var r = attributeValue >> bitIndex3 & 0x03;
                    var paletteIndex = r;

                    _nametables[nametableIndex][x + y * 256] = GetBackgroundPaletteColor(paletteIndex, colorIndex);
                }
                else
                {
                    _nametables[nametableIndex][x + y * 256] = _ppu.BackgroundColorIndex;
                }
            }
    }

    private byte GetPatternTableColorIndex(int tableIndex, int x, int y)
    {
        var tx = (x / 8) * 0x10;
        var ty = (y / 8) * 0x100;
        var plane0 = _ppu.GetVram((ushort)(tableIndex * 0x1000 + tx + ty + y % 8));
        var plane1 = _ppu.GetVram((ushort)(tableIndex * 0x1000 + tx + ty + y % 8 + 8));
        var bit0 = plane0 >> (7 - x % 8) & 1;
        var bit1 = plane1 >> (7 - x % 8) & 1;
        return (byte)(bit0 | bit1 << 1);
    }

    public byte[][] DrawCHR(int paletteIndex, bool isTallSprite)
    {
        LoadPaletteColors();

        for (int tableIndex = 0; tableIndex <= 1; tableIndex++)
        {
            for (int patternIndex = 0; patternIndex < 256; patternIndex++)
            {
                var offsetX = isTallSprite ? ((patternIndex / 2 ) % 16) * 8 : (patternIndex % 16 * 8);
                var offsetY = isTallSprite ? ((patternIndex / 32) * 16 + (patternIndex % 2) * 8) : (patternIndex / 16 * 8);

                for (int x = 0; x < 8; x++)
                    for (int y = 0; y < 8; y++)
                    {
                        var colorIndex = GetPatternTableColorIndex(tableIndex, (patternIndex % 16 * 8) + x, (patternIndex / 16 * 8) + y);
                        var bufferIndex = offsetX + x + (offsetY + y) * 128;
                        _chrTables[tableIndex][bufferIndex] = colorIndex == 0 ? (byte)0x0F : _palettes[paletteIndex][colorIndex];
                    }
            }
        }

        return _chrTables;
    }

    private void LoadPaletteColors()
    {
        for (int paletteIndex = 0; paletteIndex < 8; paletteIndex++)
            for (int colorIndex = 0; colorIndex < 4; colorIndex++)
            {
                _palettes[paletteIndex][colorIndex] = _ppu.GetVram((ushort)(0x3F00 + paletteIndex * 4 + colorIndex));
            }

        _palettes[8][0] = 0x0F;
        _palettes[8][1] = 0x00;
        _palettes[8][2] = 0x10;
        _palettes[8][3] = 0x20;
    }
}