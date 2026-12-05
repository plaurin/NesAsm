using Avalonia;
using Avalonia.Controls;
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

        _bitmap = new SKBitmap(256, 240);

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

    private void InitMenu()
    {
    }

    private void RenderNametables()
    {
        var buffers = _runner!.PPU.Renderer.DrawNametables();

        Render(buffers[0], _writeableBitmap0);
        Render(buffers[1], _writeableBitmap1);
        Render(buffers[2], _writeableBitmap2);
        Render(buffers[3], _writeableBitmap3);

        Nametable0.InvalidateVisual();
    }

    private void Render(byte[] buffer, WriteableBitmap writeableBitmap)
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

        using (var frameBuffer = writeableBitmap.Lock())
        {
            unsafe
            {
                void* dataStart = (void*)frameBuffer.Address;
                Span<byte> copyBuffer = new(dataStart, 256 * 240 * 4 * 4); // assume each pixel is 1 byte in size and my image has 4 channels
                _bitmap.GetPixelSpan().CopyTo(copyBuffer);
            }
        }
    }
}