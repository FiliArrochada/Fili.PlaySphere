using System;
using System.Runtime.InteropServices;
using Avalonia;
using Avalonia.Media.Imaging;
using Avalonia.Platform;
using Avalonia.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Fili.PlaySphere.Emulation;
using Fili.PlaySphere.Emulation.GameBoy;
using Fili.PlaySphere.Services;
using Fili.PlaySphere.Services.Gamepad;
using Fili.PlaySphere.Translations;

namespace Fili.PlaySphere.ViewModels;

/// <summary>
/// Live emulation session: drives the core one frame per UI-timer tick and
/// blits the framebuffer into a WriteableBitmap the view presents.
/// </summary>
public partial class PlayerViewModel : PageViewModel
{
    private readonly AppServices _services;
    private readonly IEmulatorCore _core;
    private readonly string _romFileName;
    private readonly DispatcherTimer _frameTimer;
    private readonly int[] _staging;

    private DateTime _fpsWindowStart = DateTime.Now;
    private int _framesInWindow;
    private bool _userPaused;
    private readonly GamepadNavigator _gamepad;
    private IDisposable? _gamepadCapture;
    private readonly SaveStateStore _saveStates;

    /// <param name="saveStates">The quick-save slot's folder; the app-data saves folder when omitted.</param>
    public PlayerViewModel(AppServices services, IEmulatorCore core, string romFileName,
        SaveStateStore? saveStates = null)
    {
        _services = services;
        _core = core;
        _saveStates = saveStates ?? new SaveStateStore();
        HasSavedState = _saveStates.Exists(romFileName);
        _gamepad = services.GamepadNavigator;
        _romFileName = romFileName;

        Screen = new WriteableBitmap(
            new PixelSize(core.VideoWidth, core.VideoHeight),
            new Vector(96, 96),
            PixelFormats.Bgra8888,
            AlphaFormat.Opaque);
        _staging = new int[core.VideoWidth * core.VideoHeight];

        GameTitle = (core as GameBoyCore)?.GameTitle is { Length: > 0 } title
            ? title
            : System.IO.Path.GetFileNameWithoutExtension(romFileName);
        SystemLabel = core is GameBoyCore { IsColorGame: true }
            ? "Game Boy Color"
            : core.Metadata.Systems[0];
        CoreLabel = $"{core.Metadata.Name} v{core.Metadata.Version}";

        _frameTimer = new DispatcherTimer
        {
            Interval = TimeSpan.FromSeconds(1.0 / core.FramesPerSecond)
        };
        _frameTimer.Tick += (_, _) => RunOneFrame();
        _frameTimer.Start();
    }

    public override string Title => GameTitle;

    public WriteableBitmap Screen { get; }
    public string GameTitle { get; }
    public string SystemLabel { get; }
    public string CoreLabel { get; }

    /// <summary>Raised after each frame is blitted; the view invalidates the image.</summary>
    public event Action? FramePresented;

    [ObservableProperty]
    private bool _isPaused;

    private ITranslations T => _services.Localizer.Current;

    private double? _fps;

    /// <summary>The last second's frame rate, read in the UI language; a dash until one is measured.</summary>
    public string FpsText => _fps is { } fps ? string.Format(T.Player_Fps, fps.ToString("0")) : "—";

    [ObservableProperty]
    private bool _showTouchControls = true;

    /// <summary>True when this ROM has a quick save to load.</summary>
    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(LoadStateCommand))]
    private bool _hasSavedState;

    private Func<ITranslations, string>? _stateMessage;

    /// <summary>What the last quick save or load did, shown beside the frame rate.</summary>
    public string StateMessage => _stateMessage?.Invoke(T) ?? "";

    private void ShowStateMessage(Func<ITranslations, string> message)
    {
        _stateMessage = message;
        OnPropertyChanged(nameof(StateMessage));
    }

    public void SetButton(EmulatorButton button, bool pressed) =>
        _core.SetButton(button, pressed);

    [RelayCommand]
    private void TogglePause()
    {
        _userPaused = !_userPaused;
        ApplyPauseState(pausedByNavigation: false);
        if (_userPaused)
            SaveBattery();
    }

    [RelayCommand]
    private void ResetMachine() => _core.Reset();

    [RelayCommand]
    private void SaveState()
    {
        if (_saveStates.Save(_romFileName, _core.SaveState()))
        {
            HasSavedState = true;
            ShowStateMessage(t => t.Player_StateSaved);
        }
        else
        {
            ShowStateMessage(t => t.Player_StateNotSaved);
        }
    }

    [RelayCommand(CanExecute = nameof(HasSavedState))]
    private void LoadState()
    {
        var state = _saveStates.Load(_romFileName);
        if (state != null && _core.LoadState(state))
        {
            // Shown at once, even while paused.
            Blit();
            FramePresented?.Invoke();
            ShowStateMessage(t => t.Player_StateLoaded);
        }
        else
        {
            ShowStateMessage(t => t.Player_StateDoesNotFit);
        }
    }

    [RelayCommand]
    private void ToggleTouchControls() => ShowTouchControls = !ShowTouchControls;

    public override void OnActivated()
    {
        ApplyPauseState(pausedByNavigation: false);
        _gamepadCapture ??= _gamepad.Capture(OnGamepadButton);
    }

    public override void OnDeactivated()
    {
        _gamepadCapture?.Dispose();
        _gamepadCapture = null;
        foreach (var button in Enum.GetValues<EmulatorButton>())
            _core.SetButton(button, false);
        ApplyPauseState(pausedByNavigation: true);
        SaveBattery();
    }

    /// <summary>
    /// The pad drives the console directly while the player is on screen. Face buttons map by
    /// position, as on the original hardware: the bottom one is B, the right one is A. Guide
    /// never arrives here; the navigator keeps it to leave the game.
    /// </summary>
    private void OnGamepadButton(GamepadButton button, bool pressed)
    {
        EmulatorButton? target = button switch
        {
            GamepadButton.DPadUp => EmulatorButton.Up,
            GamepadButton.DPadDown => EmulatorButton.Down,
            GamepadButton.DPadLeft => EmulatorButton.Left,
            GamepadButton.DPadRight => EmulatorButton.Right,
            GamepadButton.East => EmulatorButton.A,
            GamepadButton.South => EmulatorButton.B,
            GamepadButton.Start => EmulatorButton.Start,
            GamepadButton.Back => EmulatorButton.Select,
            _ => null,
        };
        if (target is { } emulatorButton)
            _core.SetButton(emulatorButton, pressed);
    }

    private void ApplyPauseState(bool pausedByNavigation)
    {
        var shouldRun = !_userPaused && !pausedByNavigation;
        if (shouldRun && !_frameTimer.IsEnabled)
            _frameTimer.Start();
        else if (!shouldRun && _frameTimer.IsEnabled)
            _frameTimer.Stop();
        IsPaused = !shouldRun;
    }

    private void RunOneFrame()
    {
        _core.RunFrame();
        Blit();
        FramePresented?.Invoke();

        _framesInWindow++;
        var elapsed = (DateTime.Now - _fpsWindowStart).TotalSeconds;
        if (elapsed >= 1)
        {
            _fps = _framesInWindow / elapsed;
            OnPropertyChanged(nameof(FpsText));
            _framesInWindow = 0;
            _fpsWindowStart = DateTime.Now;
        }
    }

    private void Blit()
    {
        MemoryMarshal.Cast<uint, int>(_core.VideoBuffer).CopyTo(_staging);

        using var framebuffer = Screen.Lock();
        var width = _core.VideoWidth;
        for (var row = 0; row < _core.VideoHeight; row++)
        {
            Marshal.Copy(_staging, row * width,
                framebuffer.Address + row * framebuffer.RowBytes, width);
        }
    }

    private void SaveBattery() => BatterySaveStore.Save(_romFileName, _core.GetBatteryRam());
}
