using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Input;
using Avalonia.Media.Imaging;
using Avalonia.Platform;
using Avalonia.Threading;
using NesAsm.Emulator;
using NesAsm.Example.BoxingRPG;
using NesAsm.Example.FPS;
using NesAsm.Example.JumpMan;
using NesAsm.Example.PPUExamples;
using NesAsm.UI.Windows;
using SkiaSharp;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace NesAsm.UI;
public partial class MainWindow : Window
{
    private readonly List<string> _recentRoms = new();
    private readonly Database _database;
    private readonly SKBitmap _bitmap;
    private byte[]? _screen;
    private WriteableBitmap? _writeableBitmap;
    private readonly DispatcherTimer _timer = new();
    private readonly DispatcherTimer _savedStateTimer = new();
    private readonly TimeSpan _frameDuration = TimeSpan.FromSeconds(1) / 60.0;

    private int _frameNumber;
    private bool _isRendering;
    private readonly SKColor[] _colorPalette;
    private DateTimeOffset _startTime;
    private DateTimeOffset _nextFrameTime;
    private readonly Stopwatch _watch;
    private TimeSpan _lastWatch;
    private int _startFrame;
    private int _fps;
    private int _targetFps = 60;

    private NesRunner? _runner;

    private double FrameSpan => 1000 / _targetFps;

    private CancellationTokenSource _cancellationTokenSource = new();

    private PPUWindow? _ppuWindow;

    public MainWindow()
    {
        InitializeComponent();

        Closed += (s, e) => { if (Application.Current?.ApplicationLifetime is IControlledApplicationLifetime lifetime) lifetime.Shutdown(); };
        Closing += (s, e) => SaveUI();

        var topLevel = TopLevel.GetTopLevel(this);
        topLevel!.KeyDown += OnKeyDown;
        topLevel!.KeyUp += OnKeyUp;

        MainMenu.KeyDown += OnKeyDown;
        ToggleMenu(false);

        _database = new Database(GameDataFolder());

        _bitmap = new SKBitmap(256, 240);

        InitMenu();

        _colorPalette = PPU.Colors.Select(c => new SKColor(c.r, c.g, c.b)).ToArray()!;

        _startTime = DateTimeOffset.Now;
        _nextFrameTime = _startTime;
        _watch = new Stopwatch();
        _watch.Start();

        _timer.Interval = TimeSpan.FromMilliseconds(1);
        _timer.Tick += Timer_Tick;
        _timer.Start();

        _savedStateTimer.Interval = TimeSpan.FromSeconds(2);
        _savedStateTimer.Tick += SavedStateTimer_Tick;

        RestoreUI();

        var cancellationToken = _cancellationTokenSource.Token;

        //RunGame("Jump Man");
        //RunGame("Vertical Scrolling");
        //RunGame("Boxing Game");
        //RunGame("FPS Game");
        //RunGame(_recentRoms.First());
        RunGame("Resume ROM");

        //Task.Run(() => NesApiCSharp.RunOnce(draw: Draw, gameEntryPoint: PPUExemple.Run)).ConfigureAwait(false);
        //Task.Run(() => NesApiCSharp.RunGame(draw: Draw, reset: GameLoopExemple.Reset, nmi: GameLoopExemple.Nmi)).ConfigureAwait(false);
        //Task.Run(() => NesApiCSharp.RunGame(draw: Draw, reset: ImageLoading.Reset, nmi: ImageLoading.Nmi)).ConfigureAwait(false);
    }

    private static string GameDataFolder()
    {
        const string projectFolder = "NesAsm.UI";
        var cur = Directory.GetCurrentDirectory();
        var ind = cur.IndexOf(projectFolder) + projectFolder.Length;
        return Path.Combine(cur[..ind], "GameData");
    }

    private void InitMenu()
    {
        // Recent ROMs
        var recentFilePath = Path.Combine(GameDataFolder(), "RecentRoms.txt");
        if (File.Exists(recentFilePath))
        {
            _recentRoms.AddRange(File.ReadAllLines(recentFilePath));
        }

        foreach (var path in _recentRoms)
        {
            AddRomInMenu(path, RecentRomsMenuItem);
        }

        // Custom ROMs
        var argFilePath = Path.Combine(GameDataFolder(), "args");
        if (File.Exists(argFilePath))
        {
            var customRoms = File.ReadAllLines(argFilePath).Where(p => !string.IsNullOrWhiteSpace(p)).ToList();
            foreach (var path in customRoms)
            {
                AddRomInMenu(path, CustomRomsMenuItem);
            }
        }

        // Mapper 0
        var mapper0Roms = Path.Combine(GameDataFolder(), "mapper0_nrom.txt");
        foreach (var path in File.ReadAllLines(mapper0Roms))
        {
            AddRomInMenu(path, Mapper0RomsMenuItem);
        }

        // Mapper 1
        var mapper1Roms = Path.Combine(GameDataFolder(), "mapper1_mmc1.txt");
        foreach (var path in File.ReadAllLines(mapper1Roms))
        {
            AddRomInMenu(path, Mapper1RomsMenuItem);
        }

        // Speed
        AddSpeedInMenu(60, Speed);
        AddSpeedInMenu(30, Speed);
        AddSpeedInMenu(15, Speed);
        AddSpeedInMenu(6, Speed);

        // Game Menu
        AddItemInMenu(GameMenu, "Resume", () => ToggleMenu(false));
        AddItemInMenu(GameMenu, "Reset", () => { _runner?.Reset(); ToggleMenu(false); });
        AddItemInMenu(GameMenu, "PowerCycle", () => RunGame("Resume ROM", useLastSaveState: false));

        // Debug
        DebugPPUMenuItem.Click += (s, e) => _ppuWindow!.Show();

        AddItemInMenu(StepsMenuItem, "One Frame", () => StepOneFrame());
    }

    private void AddRomInMenu(string romPath, MenuItem menu)
    {
        AddItemInMenu(menu, Path.GetFileName(romPath), () => { RunGame(romPath); });
    }

    private void AddSpeedInMenu(int fps, MenuItem menu)
    {
        AddItemInMenu(menu, $"{fps} FPS", () => { _targetFps = fps; });
    }

    private static void AddItemInMenu(MenuItem menu, string header, Action action)
    {
        var menuItem = new MenuItem { Header = header };
        menuItem.Click += (s, e) => { action(); };

        menu.Items.Add(menuItem);
    }

    private void InitRenderTarget(byte[] target)
    {
        _screen = target;

        _writeableBitmap = new WriteableBitmap(
            new PixelSize(_bitmap.Width, _bitmap.Height),
            new Vector(96, 96),
            PixelFormat.Bgra8888,
            AlphaFormat.Opaque);

        Image.Source = _writeableBitmap;

        _frameNumber = 0;
    }

    private void RunGame(string gameName, bool useLastSaveState = true)
    {
        ToggleMenu(false);

        _cancellationTokenSource.Cancel();
        _cancellationTokenSource = new();
        var cancellationToken = _cancellationTokenSource.Token;

        void RunCSharpGame(string title, Action<CancellationToken?> reset, Action? nmi)
        {
            Title = title;
            InitRenderTarget(PPU.GetScreen());
            Task.Run(() => NesApiCSharp.RunGame(cancellationToken, draw: Draw, reset, nmi), cancellationToken).ConfigureAwait(false);
        }

        switch (gameName)
        {
            case "Jump Man":
                RunCSharpGame("Jump Man", JumpManGame.Reset, JumpManGame.Nmi);
                break;
            case "Vertical Scrolling":
                RunCSharpGame("Vertical Scrolling", VerticalScrolling.Reset, VerticalScrolling.Nmi);
                break;
            case "Boxing Game":
                RunCSharpGame("Boxing Game", BoxingRPGGame.Reset, BoxingRPGGame.Nmi);
                break;
            case "FPS Game":
                RunCSharpGame("FPS Game", FPSGame.Reset, FPSGame.Nmi);
                break;
            case "Resume ROM":
                var lastRomFile = Path.Combine(GameDataFolder(), "RomPath.txt");
                if (!File.Exists(lastRomFile))
                {
                    ToggleMenu(true);
                    return;
                }

                var romPath2 = File.ReadAllText(lastRomFile);

                ChangeGame(romPath2, cancellationToken, useLastSaveState);
                break;
            default:
                ChangeGame(gameName, cancellationToken);
                break;
        }
    }

    private void ChangeGame(string romPath, CancellationToken cancellationToken, bool useLastSaveState = true)
    {
        if (_runner != null)
        {
            File.WriteAllText(Path.Combine(GameDataFolder(), "RomPath.txt"), romPath);
        }

        _runner = new NesRunner(Cart.Create(romPath));
        Title = Path.GetFileName(romPath);

        // Recent Roms
        if (!_recentRoms.Remove(romPath))
        {
            AddRomInMenu(romPath, RecentRomsMenuItem);
        }
        _recentRoms.Insert(0, romPath);

        // Cheats
        _database.ChangeCurrentGame(Path.GetFileNameWithoutExtension(romPath));
        CheatsMenuItem.Items.Clear();
        foreach (var cheat in _database.GetCheats())
        {
            var menuItem = new MenuItem
            { 
                Header = cheat.Description,
                IsChecked = cheat.IsActive,
                ToggleType = MenuItemToggleType.CheckBox,
                StaysOpenOnClick = true
            };

            menuItem.Click += (s, e) =>
            {
                if (s is MenuItem menuItem)
                {
                    _database.ToggleCheat(menuItem.Header?.ToString() ?? "Unknown", menuItem.IsChecked);
                    _runner.RefreshCheats(_database.GetActiveCheatsInfo());
                }
            };

            CheatsMenuItem.Items.Add(menuItem);
        }

        _runner.RefreshCheats(_database.GetActiveCheatsInfo());

        // Resume from Save State
        if (useLastSaveState)
        {
            var saveState = _database.GetLastSaveState();
            if (saveState != null)
                _runner.RestoreState(saveState);
        }

        InitRenderTarget(_runner.GetScreen());
        Task.Run(() => _runner.RunGame(cancellationToken, draw: Draw), cancellationToken).ConfigureAwait(false);

        // Debug Windows
        _ppuWindow?.SetRunner(_runner);
    }

    private void OnKeyDown(object? sender, KeyEventArgs e)
    {
        if (e.PhysicalKey == PhysicalKey.Escape) ToggleMenu();
        if (e.PhysicalKey == PhysicalKey.Tab) ToggleFastForward();
        if (e.PhysicalKey == PhysicalKey.F5) SaveState();
        if (e.PhysicalKey == PhysicalKey.F6) LoadState();
        if (e.PhysicalKey == PhysicalKey.Backspace) ToggleReverse();
        if (e.PhysicalKey == PhysicalKey.R) ToggleRecording();
        if (e.PhysicalKey == PhysicalKey.P) PlayRecording();
        if (e.PhysicalKey == PhysicalKey.F11) StepOneFrame();
        if (e.PhysicalKey == PhysicalKey.L) ToggleLogging();

        if (e.PhysicalKey == PhysicalKey.ArrowLeft) InputManager.SetState(0, true);
        if (e.PhysicalKey == PhysicalKey.ArrowRight) InputManager.SetState(1, true);
        if (e.PhysicalKey == PhysicalKey.ArrowUp) InputManager.SetState(2, true);
        if (e.PhysicalKey == PhysicalKey.ArrowDown) InputManager.SetState(3, true);
        if (e.PhysicalKey == PhysicalKey.Z) InputManager.SetState(4, true);
        if (e.PhysicalKey == PhysicalKey.X) InputManager.SetState(5, true);
        if (e.PhysicalKey == PhysicalKey.A) InputManager.SetState(6, true);
        if (e.PhysicalKey == PhysicalKey.S) InputManager.SetState(7, true);
    }

    private void OnKeyUp(object? sender, KeyEventArgs e)
    {
        if (e.PhysicalKey == PhysicalKey.ArrowLeft) InputManager.SetState(0, false);
        if (e.PhysicalKey == PhysicalKey.ArrowRight) InputManager.SetState(1, false); 
        if (e.PhysicalKey == PhysicalKey.ArrowUp) InputManager.SetState(2, false);
        if (e.PhysicalKey == PhysicalKey.ArrowDown) InputManager.SetState(3, false);
        if (e.PhysicalKey == PhysicalKey.Z) InputManager.SetState(4, false);
        if (e.PhysicalKey == PhysicalKey.X) InputManager.SetState(5, false);
        if (e.PhysicalKey == PhysicalKey.A) InputManager.SetState(6, false);
        if (e.PhysicalKey == PhysicalKey.S) InputManager.SetState(7, false);
    }

    private void ToggleMenu(bool? overrideValue = null)
    {
        MainMenu.IsEnabled = overrideValue ?? !MainMenu.IsEnabled;
        MainMenu.Close();
        if (_runner != null) _runner.IsPaused = MainMenu.IsEnabled;
        PauseOverlay.IsVisible = MainMenu.IsEnabled;
    }

    private void ToggleFastForward() 
    {
        if (_runner != null)
        {
            if (_runner.FastForwardFrameSkip == 0)
                _runner.FastForwardFrameSkip = 8;
            else
                _runner.FastForwardFrameSkip = 0;
        }
    }

    private void ToggleReverse()
    {
        if (_runner != null) _runner.IsReverse = !_runner.IsReverse;
    }

    private void ToggleLogging()
    {
        Logger.IsActive = !Logger.IsActive;
        LogActiveOverlay.IsVisible = Logger.IsActive;
    }

    private void ToggleRecording()
    {
        if (_runner == null) return;
        if (_runner.IsRecording)
            StopRecording();
        else 
            StartRecording();
    }

    private void StartRecording()
    {
        var state = _runner?.GetState();
        if (state != null)
        {
            _runner?.StartRecording();
            _database.StartRecording(state, _runner!.Frame);
        }
    }

    private void StopRecording()
    {
        var startFrameIndex = _database.GetRecordingFrameIndex();
        if (startFrameIndex != null)
        {
            var inputs = _runner!.StopRecording();
            _database.StopRecording(inputs.ToArray(), _runner!.Frame);
        }
    }

    private void PlayRecording()
    {
        var recording = _database.Recordings.First();
        _runner?.PlayRecording(recording.State.ToArray(), recording.Inputs);
    }

    private void StepOneFrame()
    {
        _runner?.StepOneFrame();
    }

    private void SaveState()
    {
        var state = _runner?.GetState();
        if (state != null)
        {
            var (recordingState, recordingInputs) = _runner!.GetRecording(60 * 5);
            _database.SaveGameState(state, _runner!.Frame, recordingState, recordingInputs);

            SavedStateOverlay.IsVisible = true;
            _savedStateTimer.Start();
        }
    }

    private void SavedStateTimer_Tick(object? sender, EventArgs e)
    {
        SavedStateOverlay.IsVisible = false;
        _savedStateTimer.Stop();
    }

    private void LoadState()
    {
        if (_runner != null) _runner.IsPaused = true;
        LoadOverlay.IsVisible = true;

        var rec = _database.GetSaveStateRecording(_database.SaveStates.Last());
        SaveStateView.Execute(_runner!.RomPath, recording: _database.Recordings.ElementAt(0), frameSkip: 0, scale: 1, isOneFrame: true);
        SaveStateView2.Execute(_runner!.RomPath, recording: _database.Recordings.ElementAt(1), frameSkip: 3, scale: 0.5f);
        SaveStateView3.Execute(_runner!.RomPath, saveState: _database.SaveStates.Last(), frameSkip: 3, scale: 0.25f, isOneFrame: true);
        SaveStateView4.Execute(_runner!.RomPath, recording: rec, frameSkip: 3, scale: 2);
    }

    private string GetInputStateString()
    {
        var state = InputManager.State;

        return $"{((state & 0x80) == 0x80 ? "R" : "-")}{((state & 0x40) == 0x40 ? "L" : "-")}{((state & 0x20) == 0x20 ? "D" : "-")}{((state & 0x10) == 0x10 ? "U" : "-")}{((state & 0x08) == 0x08 ? "St" : "--")}{((state & 0x04) == 0x04 ? "Se" : "--")}{((state & 0x02) == 0x02 ? "B" : "-")}{((state & 0x01) == 0x01 ? "A" : "-")}";
    }

    public void Exit()
    {
        _cancellationTokenSource.Cancel();

        if (_runner != null)
        {
            var romPath = _runner.RomPath;
            File.WriteAllText(Path.Combine(GameDataFolder(), "RomPath.txt"), romPath);

            var state = _runner.GetState();
            //File.WriteAllBytes(Path.Combine(GameDataFolder(), "State.bin"), state);
            var (recordingState, recordingInputs) = _runner!.GetRecording(60 * 5);
            _database.SaveLastStateOnExit(state, _runner.Frame, recordingState, recordingInputs);

            File.WriteAllLines(Path.Combine(GameDataFolder(), "RecentRoms.txt"), _recentRoms);

            _database.PersistActiveCheats();
        }

        Close();
    }

    private bool _hasSaved;
    private void SaveUI()
    {
        if (_hasSaved) return;
        _hasSaved = true;

        var sb = new StringBuilder();
        
        sb.AppendLine($"Main={Position.X},{Position.Y}");
        sb.AppendLine($"PPUDebugShow={_ppuWindow!.IsVisible}");
        sb.AppendLine($"PPUDebug={_ppuWindow.Position.X},{_ppuWindow.Position.Y}");

        _ppuWindow.SaveUI(sb);

        File.WriteAllText(Path.Combine(GameDataFolder(), "NesUI.txt"), sb.ToString());
    }

    private void RestoreUI()
    {
        if (!File.Exists(Path.Combine(GameDataFolder(), "NesUI.txt"))) return;

        PixelPoint ExtractPosition(string[] lines, string key)
        {
            var main = lines.Single(l => l.StartsWith($"{key}="));
            var position = main.Split('=')[1].Split(',');
            return new PixelPoint(int.Parse(position[0]), int.Parse(position[1]));
        }

        bool ExtractBool(string[] lines, string key)
        {
            var main = lines.Single(l => l.StartsWith($"{key}="));
            return bool.Parse(main.Split('=')[1]);
        }

        var savedUILines = File.ReadAllLines(Path.Combine(GameDataFolder(), "NesUI.txt"));
        Position = ExtractPosition(savedUILines, "Main");

        _ppuWindow = new PPUWindow
        {
            Position = ExtractPosition(savedUILines, "PPUDebug")
        };
        _ppuWindow.Closing += (sender, e) => { _ppuWindow.Hide(); e.Cancel = true; };

        if (ExtractBool(savedUILines, "PPUDebugShow"))
            _ppuWindow.Show();

        _ppuWindow.RestoreUI(savedUILines);
    }

    bool _canDraw = false;
    bool _running = false;

    void Draw()
    {
        while(!_canDraw)
        {
            // Wait for the next frame timing
            Task.Delay(1).Wait();
            PPU.Log("Waiting can draw");
        }
        //PPU.Log("CanDraw next frame");
        _isRendering = true;

        Dispatcher.UIThread.Post(() => DrawLoop());

        _canDraw = false;

        var frameTime = _watch.Elapsed - _lastWatch;
        if (frameTime.TotalMilliseconds < FrameSpan) Task.Delay((int)(FrameSpan - frameTime.TotalMilliseconds)).Wait();

        while (_isRendering)
        {
            // Wait for the next frame to be ready to draw
            //Task.Delay(1).Wait();
            //PPU.Log("Waiting is rendering");
        }
    }

    private void Timer_Tick(object? sender, EventArgs e)
    {
        if (!_running)
        {
            _running = true;
            //NesApiCSharp.RunGame(draw: Draw, reset: GameLoopExemple.Reset, nmi: GameLoopExemple.Nmi);
            return;
        }

        //NesApiCSharp.RunOnce(Game1.Reset);

        if (_isRendering || _canDraw) return;
        if (DateTimeOffset.Now < _nextFrameTime) return;
        _canDraw = true;
        //DrawLoop();
        _nextFrameTime += _frameDuration;
    }

    private void DrawLoop()
    {
        if (_screen == null || _writeableBitmap == null || _runner == null) return;

        //PPU.Log($"Start to draw UI frame {_frameNumber}");
        var pixelsPtr = _bitmap.GetPixels();
        unsafe
        {
            byte* ptr = (byte*)pixelsPtr.ToPointer();
            for (int y = 0; y < 240; y++)
                for (int x = 0; x < 256; x++)
                {
                    var i = x + y * 256;
                    ptr[i * 4] = PPU.Colors[_screen[i]].b;
                    ptr[i * 4 + 1] = PPU.Colors[_screen[i]].g;
                    ptr[i * 4 + 2] = PPU.Colors[_screen[i]].r;
                    ptr[i * 4 + 3] = 255;
                }
        }

        using (var frameBuffer = _writeableBitmap.Lock())
        {
            unsafe
            {
                void* dataStart = (void*)frameBuffer.Address;
                Span<byte> buffer = new(dataStart, 256 * 240 * 4); // assume each pixel is 1 byte in size and my image has 4 channels
                //_bitmap.Bytes.CopyTo(buffer);
                _bitmap.GetPixelSpan().CopyTo(buffer);
            }
        }

        //PPU.Log($"End draw UI frame {_frameNumber}");

        _ppuWindow?.UpdateFrame();

        Image.InvalidateVisual();
        //Task.Delay(300).Wait();

        _isRendering = false;

        //_x += 1;
        //if (_x > 200) _x = 10;

        var frameTime = _watch.Elapsed - _lastWatch;
        PPU.Log($"Frame time for {_frameNumber} : {frameTime} ({frameTime.TotalMilliseconds - (1000 / 60):0000})");
        _lastWatch = _watch.Elapsed;

        _frameNumber++;

        var inputState = GetInputStateString();
        var recordingState = _runner.IsRecording ? "Recording" : _runner.IsReplaying ? "Replaying" : "";
        var title = $"FPS: {_fps:N0} {inputState} {recordingState}";
        if (FrameCounter.Content == null || (string)FrameCounter.Content != title)
            FrameCounter.Content = title;

        DebugText.Text = $"0x{_runner.PPU.InternalScrollX:X2} x 0x{_runner.PPU.InternalScrollY:X2}";
        DebugText2.Text = $"{_runner.PPU.ScrollRecord[75].ScrollX} x {_runner.PPU.ScrollRecord[75].ScrollY}";

        if (DateTimeOffset.Now.Second != _startTime.Second)
        {
            _fps = _frameNumber - _startFrame;
            _startFrame = _frameNumber;
            _startTime = DateTimeOffset.Now;
        }
    }
}