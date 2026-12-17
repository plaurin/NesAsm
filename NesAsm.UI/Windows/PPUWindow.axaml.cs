using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Media.Imaging;
using Avalonia.Platform;
using Avalonia.Threading;
using NesAsm.Emulator;
using SkiaSharp;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace NesAsm.UI.Windows;

public partial class PPUWindow : Window
{
    private const int NametableWidth = 256;
    private const int NametableHeight = 240;
    private const int ChrWidth = 128;
    private const int ChrHeight = 128;

    private NesRunner? _runner;

    private readonly SKBitmap _bitmapNametable;
    private readonly SKBitmap _bitmapChr;
    private readonly SKCanvas _canvasNametable;
    private readonly SKCanvas _canvasChr;
    private readonly SKPaint _scrollBorderPaint;
    private readonly SKPaint _scrollFillPaint;
    private readonly SKPaint _attributeGridPaint;
    private readonly SKPaint _tileGridPaint;
    private readonly WriteableBitmap _writeableBitmap0;
    private readonly WriteableBitmap _writeableBitmap1;
    private readonly WriteableBitmap _writeableBitmap2;
    private readonly WriteableBitmap _writeableBitmap3;
    private readonly WriteableBitmap _writeableBitmapChr0;
    private readonly WriteableBitmap _writeableBitmapChr1;
    private readonly ScrollingInfo[] _scrollingLog = new ScrollingInfo[5];
    private int _scrollingLogIndex = 0;

    public PPUWindow()
    {
        InitializeComponent();

        _writeableBitmap0 = new WriteableBitmap(new PixelSize(NametableWidth, NametableHeight), new Vector(96, 96), PixelFormat.Bgra8888, AlphaFormat.Opaque);
        _writeableBitmap1 = new WriteableBitmap(new PixelSize(NametableWidth, NametableHeight), new Vector(96, 96), PixelFormat.Bgra8888, AlphaFormat.Opaque);
        _writeableBitmap2 = new WriteableBitmap(new PixelSize(NametableWidth, NametableHeight), new Vector(96, 96), PixelFormat.Bgra8888, AlphaFormat.Opaque);
        _writeableBitmap3 = new WriteableBitmap(new PixelSize(NametableWidth, NametableHeight), new Vector(96, 96), PixelFormat.Bgra8888, AlphaFormat.Opaque);
        
        _writeableBitmapChr0 = new WriteableBitmap(new PixelSize(ChrWidth, ChrHeight), new Vector(96, 96), PixelFormat.Bgra8888, AlphaFormat.Opaque);
        _writeableBitmapChr1 = new WriteableBitmap(new PixelSize(ChrWidth, ChrHeight), new Vector(96, 96), PixelFormat.Bgra8888, AlphaFormat.Opaque);

        Nametable0.Source = _writeableBitmap0;
        Nametable1.Source = _writeableBitmap1;
        Nametable2.Source = _writeableBitmap2;
        Nametable3.Source = _writeableBitmap3;

        Chr0.Source = _writeableBitmapChr0;
        Chr1.Source = _writeableBitmapChr1;

        Nametable0.PointerMoved += OnNamespacePointerMoved;
        Nametable1.PointerMoved += OnNamespacePointerMoved;
        Nametable2.PointerMoved += OnNamespacePointerMoved;
        Nametable3.PointerMoved += OnNamespacePointerMoved;

        Chr0.PointerMoved += OnChrPointerMoved;
        Chr1.PointerMoved += OnChrPointerMoved;

        _bitmapNametable = new SKBitmap(NametableWidth, NametableHeight);
        _canvasNametable = new SKCanvas(_bitmapNametable);

        _bitmapChr = new SKBitmap(ChrWidth, ChrHeight);
        _canvasChr = new SKCanvas(_bitmapChr);

        _scrollBorderPaint = new SKPaint
        {
            Style = SKPaintStyle.Stroke,
            Color = SKColors.White,
            StrokeWidth = 1,
        };

        _scrollFillPaint = new SKPaint
        {
            Style = SKPaintStyle.Fill,
            Color = SKColors.White.WithAlpha(32),
        };

        _attributeGridPaint = new SKPaint
        {
            Color = SKColors.DeepSkyBlue.WithAlpha(128),
            StrokeWidth = 1,
        };

        _tileGridPaint = new SKPaint
        {
            Color = SKColors.DarkRed.WithAlpha(128),
            StrokeWidth = 1,
            StrokeCap = SKStrokeCap.Square,
            PathEffect = SKPathEffect.CreateDash([0, 2], 0)
        };

        PaletteComboBox.ItemsSource = new List<string> { "Tile 0", "Tile 1", "Tile 2", "Tile 3", "Sprite 0", "Sprite 1", "Sprite 2", "Sprite 3", "Grayscale" };
        PaletteComboBox.SelectedIndex = 0;

        Refresh.Click += (s, e) => { Render(); };

        InitMenu();
    }

    public void SetRunner(NesRunner runner)
    {
        _runner = runner;
        Render();
    }

    public void UpdateFrame()
    {
        if (_runner!.Frame % 8 == 0 || _runner!.IsPaused)
            Render();
    }

    private void InitMenu()
    {
    }

    private void OnNamespacePointerMoved(object? sender, PointerEventArgs e)
    {
        if (sender as Image != null && _runner != null)
        {
            var position = e.GetPosition(sender as Image);

            var nametable = ((Image)sender).Name![^1];
            var nametableIndex = int.Parse(nametable.ToString());
            var patternX = (int)(position.X / 8);
            var patternY = (int)(position.Y / 8);

            Canvas.SetLeft(NametableSelection, (nametableIndex % 2) * NametableWidth + patternX * 8);
            Canvas.SetTop(NametableSelection, (nametableIndex / 2) * NametableHeight + patternY * 8);

            var ppuAddress = 0x2000 + nametableIndex * 0x400 + patternX + patternY * 0x20;

            PPUAddrText.Text = $"{ppuAddress:X4}";
            NametableIndexText.Text = nametableIndex.ToString();
            NametablePositionText.Text = $"{patternX}, {patternY}";

            var tileIndex = _runner.PPU.GetVram((ushort)ppuAddress);

            TileIndexText.Text = $"{tileIndex:X2}";
            TileAddrText.Text = $"{0x1000 + tileIndex * 0x10:X2}";

            var attributeAddress = 0x23C0 + nametableIndex * 0x400 + patternX / 4 + patternY / 4 * 0x08;
            var attributeData = _runner.PPU.GetVram((ushort)attributeAddress);

            AttrAddrText.Text = $"{attributeAddress:X4}";
            AttrDataText.Text = $"{attributeData:X2}";

            var paletteIndex = attributeData;
            if (patternY % 2 == 1) paletteIndex = (byte)(paletteIndex >> 4);
            if (patternX % 2 == 1) paletteIndex = (byte)(paletteIndex >> 2);
            paletteIndex = (byte)(paletteIndex & 0x03);

            PaletteIndexText.Text = paletteIndex.ToString();
            PaletteAddrText.Text = $"{0x3F00 + paletteIndex * 4:X4}";
        }
    }

    private void OnChrPointerMoved(object? sender, PointerEventArgs e)
    {
        if (sender as Image != null && _runner != null)
        {
            var position = e.GetPosition(sender as Image);

            var chrTable = ((Image)sender).Name![^1];
            var chrTableIndex = int.Parse(chrTable.ToString());
            var patternX = (int)(position.X / 16); // double size x2
            var patternY = (int)(position.Y / 16);

            Canvas.SetLeft(ChrSelection, patternX * 16);
            Canvas.SetTop(ChrSelection, (chrTableIndex % 2) * ChrHeight * 2 + patternY * 16);

            var tileIndex = Sprite8x16Check.IsChecked.GetValueOrDefault()
                ? patternX * 2 + patternY % 2 + (patternY / 2) * 32
                : patternX + patternY * 16;

            var tileAddr = chrTableIndex * 0x1000 + tileIndex * 0x10;

            TileInfoText.Text = $"{tileIndex:X2} ${tileAddr:X4}";
        }
    }

    private void Render()
    {
        if (NametablesTab.IsSelected) RenderNametables();
        if (CHRTab.IsSelected) RenderCHR();
    }

    private void RenderNametables()
    {
        UpdateScrollingInfo();

        var buffers = _runner!.PPU.Renderer.DrawNametables();

        RenderNametable(0, buffers[0], _writeableBitmap0);
        RenderNametable(1, buffers[1], _writeableBitmap1);
        RenderNametable(2, buffers[2], _writeableBitmap2);
        RenderNametable(3, buffers[3], _writeableBitmap3);

        Nametable0.InvalidateVisual();
        Nametable1.InvalidateVisual();
        Nametable2.InvalidateVisual();
        Nametable3.InvalidateVisual();

        MirroringText.Text = _runner.Cart.Mirroring switch
        {
            MirroringMode.SingleScreenA => "Mirroring : Single Screen A",
            MirroringMode.SingleScreenB => "Mirroring : Single Screen B",
            MirroringMode.Vertical => "Mirroring : Vertical",
            MirroringMode.Horizontal => "Mirroring : Horizontal",
            _ => throw new NotImplementedException(),
        };
    }

    private void UpdateScrollingInfo()
    {
        byte recordScanlineIndex = 0;
        var record = _runner!.PPU.ScrollRecord[recordScanlineIndex];
        _scrollingLogIndex = 0;

        for (byte y = 0; y < _runner!.PPU.ScrollRecord.Length; y++)
        {
            var scanlineRecord = _runner!.PPU.ScrollRecord[y];

            if (record.NametableIndex != scanlineRecord.NametableIndex || record.ScrollX != scanlineRecord.ScrollX || record.ScrollY != scanlineRecord.ScrollY)
            {
                _scrollingLogIndex = Math.Min(4, _scrollingLogIndex + 1);
                _scrollingLog[_scrollingLogIndex] = new ScrollingInfo(recordScanlineIndex, record.NametableIndex, record.ScrollX, recordScanlineIndex, (byte)(y - recordScanlineIndex));

                record = scanlineRecord;
                recordScanlineIndex = y;
            }
        }

        _scrollingLog[_scrollingLogIndex++] = new ScrollingInfo(recordScanlineIndex, record.NametableIndex, record.ScrollX, (byte)(record.ScrollY + recordScanlineIndex), (byte)(240 - recordScanlineIndex));

        ScrollingList.Items.Clear();
        for (int i = 0; i < _scrollingLogIndex; i++)
        {
            ScrollingList.Items.Add($"[{_scrollingLog[i].Scanline:X2}] N {_scrollingLog[i].NametableIndex:X2} X {_scrollingLog[i].X:X2}, Y {_scrollingLog[i].Y:X2} H {_scrollingLog[i].Height:X2}");
        }

        ScrollingList.InvalidateVisual();
    }

    private record ScrollingInfo(int Scanline, int NametableIndex, byte X, byte Y, byte Height);

    private void RenderCHR()
    {
        var buffers = _runner!.PPU.Renderer.DrawCHR(PaletteComboBox.SelectedIndex, Sprite8x16Check.IsChecked.GetValueOrDefault());

        Render(buffers[0], _writeableBitmapChr0, ChrWidth, ChrHeight);
        Render(buffers[1], _writeableBitmapChr1, ChrWidth, ChrHeight);

        Chr0.InvalidateVisual();
        Chr1.InvalidateVisual();
    }

    private void Render(byte[] buffer, WriteableBitmap writeableBitmap, int width, int height, Action? renderOverlay = null)
    {
        var pixelsPtr = _bitmapNametable.GetPixels();
        unsafe
        {
            byte* ptr = (byte*)pixelsPtr.ToPointer();
            for (int y = 0; y < height; y++)
                for (int x = 0; x < width; x++)
                {
                    var i = x + y * width;
                    ptr[i * 4] = PPU.Colors[buffer[i]].b;
                    ptr[i * 4 + 1] = PPU.Colors[buffer[i]].g;
                    ptr[i * 4 + 2] = PPU.Colors[buffer[i]].r;
                    ptr[i * 4 + 3] = 255;
                }
        }

        renderOverlay?.Invoke();

        using var frameBuffer = writeableBitmap.Lock();
        unsafe
        {
            void* dataStart = (void*)frameBuffer.Address;
            Span<byte> copyBuffer = new(dataStart, width * height * 4 * 4); // assume each pixel is 1 byte in size and my image has 4 channels
            _bitmapNametable.GetPixelSpan().CopyTo(copyBuffer);
        }
    }

    private void RenderNametable(int nametableIndex, byte[] buffer, WriteableBitmap writeableBitmap)
    {
        void RenderOverlay()
        {
            if (ShowTileGridCheck.IsChecked.GetValueOrDefault())
                RenderTileGrid();

            if (ShowAttributeGridCheck.IsChecked.GetValueOrDefault())
                RenderAttributeGrid();

            RenderScrollWindow(nametableIndex);
        }

        Render(buffer, writeableBitmap, NametableWidth, NametableHeight, RenderOverlay);
    }

    private void RenderTileGrid()
    {
        for (var x = 7; x < NametableWidth; x += 8)
            _canvasNametable.DrawLine(x, 0, x, 239, _tileGridPaint);

        for (var y = 7; y < NametableHeight; y += 8)
            _canvasNametable.DrawLine(0, y, 255, y, _tileGridPaint);
    }

    private void RenderAttributeGrid()
    {
        for (var x = 15; x < NametableWidth; x += 16)
            _canvasNametable.DrawLine(x, 0, x, 239, _attributeGridPaint);

        for (var y = 15; y < NametableHeight; y += 16)
            _canvasNametable.DrawLine(0, y, 255, y, _attributeGridPaint);
    }

    private void RenderScrollWindow(int nametableIndex)
    {
        void DrawAdjustedRect(int rectNametableIndex, SKRect rect)
        {
            _canvasNametable.DrawRect(rect, _scrollFillPaint);
            _canvasNametable.DrawRect(rect, _scrollBorderPaint);
        }

        void DrawRect(int rectNametableIndex, SKRect rect)
        {
            if (nametableIndex == rectNametableIndex)
            {
                DrawAdjustedRect(rectNametableIndex, rect);
            }
            else
            {
                nametableIndex += rectNametableIndex;
                var nametableRect = new SKRect(nametableIndex % 2 * NametableWidth, nametableIndex / 2 * NametableHeight, nametableIndex % 2 * NametableWidth + 255, nametableIndex / 2 * NametableHeight + 239);
                nametableRect.Intersect(rect);

                if (!nametableRect.IsEmpty)
                {
                    // Extra -1 on Left and Top to hide line
                    if (nametableIndex % 2 == 1) { nametableRect.Left -= 257; nametableRect.Right -= NametableWidth; }
                    if (nametableIndex / 2 == 1) { nametableRect.Top -= 241; nametableRect.Bottom -= NametableHeight; }

                    DrawAdjustedRect(nametableIndex, nametableRect);
                }
            }
        }

        // TODO Use _scrollingLog
        var recordScanlineIndex = 0;
        var record = _runner!.PPU.ScrollRecord[recordScanlineIndex];

        for (int y = 0; y < _runner!.PPU.ScrollRecord.Length; y++)
        {
            var scanlineRecord = _runner!.PPU.ScrollRecord[y];

            if (record.NametableIndex != scanlineRecord.NametableIndex || record.ScrollX != scanlineRecord.ScrollX || record.ScrollY != scanlineRecord.ScrollY)
            {
                DrawRect(record.NametableIndex, new SKRect(record.ScrollX, recordScanlineIndex, record.ScrollX + 255, y - 1));

                record = scanlineRecord;
                recordScanlineIndex = y;
            }
        }

        DrawRect(record.NametableIndex, new SKRect(record.ScrollX, record.ScrollY + recordScanlineIndex, record.ScrollX + 255, record.ScrollY + 239));
    }

    public void SaveUI(StringBuilder sb)
    {
        sb.AppendLine($"ShowAttributeGrid={ShowAttributeGridCheck.IsChecked}");
        sb.AppendLine($"ShowTileGrid={ShowTileGridCheck.IsChecked}");

        sb.AppendLine($"8x16Sprite={Sprite8x16Check.IsChecked}");
        sb.AppendLine($"ChrPalette={PaletteComboBox.SelectedIndex}");

        var selectedTab = NametablesTab.IsSelected
            ? "Nametables"
            : CHRTab.IsSelected
                ? "CHR"
                : "Other";

        sb.AppendLine($"PPUDebugTab={selectedTab}");
    }

    public void RestoreUI(string[] savedUILines)
    {
        string? ExtractString(string key)
        {
            var keyValue = savedUILines.SingleOrDefault(l => l.StartsWith($"{key}="));
            return keyValue?.Split('=')[1];
        }

        bool ExtractBool(string key)
        {
            var value = ExtractString(key);
            return value != null && bool.Parse(value);
        }

        int ExtractInt(string key)
        {
            var value = ExtractString(key);
            return value != null ? int.Parse(value) : 0;
        }

        // Nametable tab
        if (ExtractBool("ShowAttributeGrid")) ShowAttributeGridCheck.IsChecked = true;
        if (ExtractBool("ShowTileGrid")) ShowTileGridCheck.IsChecked = true;

        // Chr tab
        if (ExtractBool("8x16Sprite")) Sprite8x16Check.IsChecked = true;
        PaletteComboBox.SelectedIndex = ExtractInt("ChrPalette");

        // Active tab
        var activeTab = ExtractString("PPUDebugTab");
        if (activeTab == "Nametables") NametablesTab.IsSelected = true;
        if (activeTab == "CHR") CHRTab.IsSelected = true;
    }
}