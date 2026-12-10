using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Platform;
using Avalonia.Threading;
using NesAsm.Emulator;
using SkiaSharp;
using System;

namespace NesAsm.UI.Windows;

public partial class PPUWindow : Window
{
    private NesRunner? _runner;

    private readonly SKBitmap _bitmap;
    private readonly SKCanvas _canvas;
    private readonly SKPaint _scrollBorderPaint;
    private readonly SKPaint _scrollFillPaint;
    private readonly SKPaint _attributeGridPaint;
    private readonly SKPaint _tileGridPaint;
    private readonly WriteableBitmap _writeableBitmap1;
    private readonly WriteableBitmap _writeableBitmap2;
    private readonly WriteableBitmap _writeableBitmap3;
    private readonly WriteableBitmap _writeableBitmap0;

    public PPUWindow()
    {
        InitializeComponent();

        _writeableBitmap0 = new WriteableBitmap(new PixelSize(256, 240), new Vector(96, 96), PixelFormat.Bgra8888, AlphaFormat.Opaque);
        _writeableBitmap1 = new WriteableBitmap(new PixelSize(256, 240), new Vector(96, 96), PixelFormat.Bgra8888, AlphaFormat.Opaque);
        _writeableBitmap2 = new WriteableBitmap(new PixelSize(256, 240), new Vector(96, 96), PixelFormat.Bgra8888, AlphaFormat.Opaque);
        _writeableBitmap3 = new WriteableBitmap(new PixelSize(256, 240), new Vector(96, 96), PixelFormat.Bgra8888, AlphaFormat.Opaque);

        Nametable0.Source = _writeableBitmap0;
        Nametable1.Source = _writeableBitmap1;
        Nametable2.Source = _writeableBitmap2;
        Nametable3.Source = _writeableBitmap3;

        Nametable0.PointerMoved += OnImagePointerMoved;
        Nametable1.PointerMoved += OnImagePointerMoved;
        Nametable2.PointerMoved += OnImagePointerMoved;
        Nametable3.PointerMoved += OnImagePointerMoved;

        _bitmap = new SKBitmap(256, 240);
        _canvas = new SKCanvas(_bitmap);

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

        Refresh.Click += (s, e) => { RenderNametables(); };

        InitMenu();
    }

    public void SetRunner(NesRunner runner)
    {
        _runner = runner;
        RenderNametables();
    }

    public void UpdateFrame()
    {
        if (_runner!.Frame % 8 == 0)
            Dispatcher.UIThread.Post(RenderNametables);
    }

    private void OnImagePointerMoved(object? sender, PointerEventArgs e)
    {
        if (sender as Image != null && _runner != null)
        {
            var position = e.GetPosition(sender as Image);

            var nametable = ((Image)sender).Name![^1];
            var nametableIndex = int.Parse(nametable.ToString());
            var patternX = (int)(position.X / 8);
            var patternY = (int)(position.Y / 8);

            NametableSelection.Stroke = Brushes.White;
            Canvas.SetLeft(NametableSelection, (nametableIndex % 2) * 256 + patternX * 8);
            Canvas.SetTop(NametableSelection, (nametableIndex / 2) * 240 + patternY * 8);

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

    private void InitMenu()
    {
    }

    private void RenderNametables()
    {
        var buffers = _runner!.PPU.Renderer.DrawNametables();

        Render(0, buffers[0], _writeableBitmap0);
        Render(1, buffers[1], _writeableBitmap1);
        Render(2, buffers[2], _writeableBitmap2);
        Render(3, buffers[3], _writeableBitmap3);

        MirroringText.Text = _runner.Cart.Mirroring switch
        {
            MirroringMode.SingleScreenA => "Mirroring : Single Screen A",
            MirroringMode.SingleScreenB => "Mirroring : Single Screen B",
            MirroringMode.Vertical => "Mirroring : Vertical",
            MirroringMode.Horizontal => "Mirroring : Horizontal",
            _ => throw new NotImplementedException(),
        };

        Nametable0.InvalidateVisual();
        Nametable1.InvalidateVisual();
        Nametable2.InvalidateVisual();
        Nametable3.InvalidateVisual();
    }

    private void Render(int nametableIndex, byte[] buffer, WriteableBitmap writeableBitmap)
    {
        var pixelsPtr = _bitmap.GetPixels();
        unsafe
        {
            byte* ptr = (byte*)pixelsPtr.ToPointer();
            for (int y = 0; y < 240; y++)
                for (int x = 0; x < 256; x++)
                {
                    var i = x + y * 256;
                    ptr[i * 4] = PPU.Colors[buffer[i]].b;
                    ptr[i * 4 + 1] = PPU.Colors[buffer[i]].g;
                    ptr[i * 4 + 2] = PPU.Colors[buffer[i]].r;
                    ptr[i * 4 + 3] = 255;
                }
        }

        if (ShowTileGridCheck.IsChecked.GetValueOrDefault())
            RenderTileGrid();

        if (ShowAttributeGridCheck.IsChecked.GetValueOrDefault())
            RenderAttributeGrid();

        RenderScrollWindow(nametableIndex);

        using var frameBuffer = writeableBitmap.Lock();
        unsafe
        {
            void* dataStart = (void*)frameBuffer.Address;
            Span<byte> copyBuffer = new(dataStart, 256 * 240 * 4 * 4); // assume each pixel is 1 byte in size and my image has 4 channels
            _bitmap.GetPixelSpan().CopyTo(copyBuffer);
        }
    }

    private void RenderTileGrid()
    {
        for (var x = 7; x < 256; x += 8)
            _canvas.DrawLine(x, 0, x, 239, _tileGridPaint);

        for (var y = 7; y < 240; y += 8)
            _canvas.DrawLine(0, y, 255, y, _tileGridPaint);
    }

    private void RenderAttributeGrid()
    {
        for (var x = 15; x < 256; x += 16)
            _canvas.DrawLine(x, 0, x, 239, _attributeGridPaint);

        for (var y = 15; y < 240; y += 16)
            _canvas.DrawLine(0, y, 255, y, _attributeGridPaint);
    }

    private void RenderScrollWindow(int nametableIndex)
    {
        void DrawRect(int rectNametableIndex, SKRect rect)
        {
            if (nametableIndex == rectNametableIndex)
            {
                _canvas.DrawRect(rect, _scrollFillPaint);
                _canvas.DrawRect(rect, _scrollBorderPaint);
            }
            else
            {
                nametableIndex += rectNametableIndex;
                var nametableRect = new SKRect(nametableIndex % 2 * 256, nametableIndex / 2 * 240, nametableIndex % 2 * 256 + 255, nametableIndex / 2 * 240 + 239);
                nametableRect.Intersect(rect);

                if (!nametableRect.IsEmpty)
                {
                    // Extra -1 on Left and Top to hide line
                    if (nametableIndex % 2 == 1) { nametableRect.Left -= 257; nametableRect.Right -= 256; }
                    if (nametableIndex / 2 == 1) { nametableRect.Top -= 241; nametableRect.Bottom -= 240; }

                    _canvas.DrawRect(nametableRect, _scrollFillPaint);
                    _canvas.DrawRect(nametableRect, _scrollBorderPaint);
                }
            }
        }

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
}