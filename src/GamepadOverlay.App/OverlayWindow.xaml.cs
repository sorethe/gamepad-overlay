using System.ComponentModel;
using System.Windows;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Threading;
using GamepadOverlay.App.Interop;
using GamepadOverlay.Core;
using GamepadOverlay.Core.Appearance;

namespace GamepadOverlay.App;

public partial class OverlayWindow : Window
{
    private readonly DispatcherTimer _renderTimer;

    private nint _windowHandle;
    private bool _clickThrough;
    private bool _connected;
    private bool _allowClose;
    private int _index = -1;

    private double _targetThrottle;
    private double _targetBrake;
    private double _targetSteering;
    private double _displayThrottle;
    private double _displayBrake;
    private double _displaySteering;

    public OverlayWindow(AppSettings settings)
    {
        InitializeComponent();

        _clickThrough = settings.ClickThrough;
        Focusable = !settings.ClickThrough;

        _renderTimer = new DispatcherTimer(DispatcherPriority.Render)
        {
            Interval = TimeSpan.FromMilliseconds(16),
        };
        _renderTimer.Tick += OnRenderTick;

        SourceInitialized += OnSourceInitialized;
        IsVisibleChanged += OnIsVisibleChanged;
        Closing += OnClosing;

        ApplyAppearance(settings.Appearance.Current);

        if (settings.HasPosition)
        {
            ApplyPosition(settings.PositionX, settings.PositionY);
        }
        else
        {
            ApplyDefaultPosition();
        }

        ShowDisconnectedState();
    }

    public event Action<double, double>? PositionChanged;

    /// <summary>
    /// Applies appearance, window opacity and the scaled window size without
    /// restarting. The existing position is clamped to stay on-screen.
    /// </summary>
    public void ApplyAppearance(OverlayAppearance appearance)
    {
        ArgumentNullException.ThrowIfNull(appearance);

        OverlayAppearance normalized = appearance.Clone();
        normalized.Normalize();
        OverlayWindowMetrics metrics = OverlayLayout.Resolve(normalized).Window;

        Surface.Appearance = normalized;
        Opacity = normalized.OverlayOpacity;
        Width = metrics.Width;
        Height = metrics.Height;
        ClampPosition(metrics.Width, metrics.Height);
    }

    public void ApplyPosition(int x, int y)
    {
        (double left, double top) = ScreenPlacement.Clamp(x, y, Width, Height);
        Left = left;
        Top = top;
        PositionChanged?.Invoke(Left, Top);
    }

    public void ApplyDefaultPosition()
    {
        (double left, double top) = ScreenPlacement.BottomRight(Width, Height);
        (left, top) = ScreenPlacement.Clamp(left, top, Width, Height);
        Left = left;
        Top = top;
    }

    public void SetClickThrough(bool enabled)
    {
        _clickThrough = enabled;
        Focusable = !enabled;

        if (_windowHandle != 0)
        {
            ApplyExtendedStyles();
        }
    }

    public void SetValues(OverlayValues values)
    {
        if (!values.Connected)
        {
            if (_connected)
            {
                _connected = false;
                _index = -1;
                _targetThrottle = 0;
                _targetBrake = 0;
                _targetSteering = 0;
                _displayThrottle = 0;
                _displayBrake = 0;
                _displaySteering = 0;
                _renderTimer.Stop();
                ShowDisconnectedState();
            }

            return;
        }

        if (!_connected)
        {
            _connected = true;
            _index = values.Index;
            ApplyDisplay();
        }

        _index = values.Index;
        _targetThrottle = values.ThrottlePercent;
        _targetBrake = values.BrakePercent;
        _targetSteering = values.SteeringPercent;

        if (!_renderTimer.IsEnabled && IsVisible && HasTargetDifference())
        {
            _renderTimer.Start();
        }
    }

    public void AllowClose() => _allowClose = true;

    private void OnSourceInitialized(object? sender, EventArgs e)
    {
        _windowHandle = new WindowInteropHelper(this).Handle;
        ApplyExtendedStyles();
    }

    private void ApplyExtendedStyles()
    {
        long style = NativeMethods.GetExtendedStyle(_windowHandle);
        style |= NativeMethods.WsExLayered | NativeMethods.WsExToolWindow;

        if (_clickThrough)
        {
            style |= NativeMethods.WsExTransparent | NativeMethods.WsExNoActivate;
        }
        else
        {
            style &= ~(NativeMethods.WsExTransparent | NativeMethods.WsExNoActivate);
        }

        NativeMethods.SetExtendedStyle(_windowHandle, style);
    }

    private void OnIsVisibleChanged(object? sender, DependencyPropertyChangedEventArgs e)
    {
        if (IsVisible)
        {
            ClampCurrentPosition();
            if (_connected && HasTargetDifference())
            {
                _renderTimer.Start();
            }
        }
        else
        {
            _renderTimer.Stop();
        }
    }

    private void OnClosing(object? sender, CancelEventArgs e)
    {
        _renderTimer.Stop();

        if (_allowClose)
        {
            return;
        }

        // Alt+F4 on the overlay hides it instead of killing the tray
        // application. Exit is available from the tray menu.
        e.Cancel = true;
        Hide();
    }

    private void OnMouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (_clickThrough)
        {
            return;
        }

        try
        {
            DragMove();
        }
        catch (InvalidOperationException)
        {
            return;
        }

        ClampCurrentPosition();
        PositionChanged?.Invoke(Left, Top);
    }

    private void ClampCurrentPosition()
    {
        double width = ActualWidth > 0 ? ActualWidth : Width;
        double height = ActualHeight > 0 ? ActualHeight : Height;
        ClampPosition(width, height);
    }

    private void ClampPosition(double width, double height)
    {
        (double left, double top) = ScreenPlacement.Clamp(Left, Top, width, height);

        if (Math.Abs(left - Left) > 0.1 || Math.Abs(top - Top) > 0.1)
        {
            Left = left;
            Top = top;
            PositionChanged?.Invoke(Left, Top);
        }
    }

    private void OnRenderTick(object? sender, EventArgs e)
    {
        if (!_connected || !IsVisible)
        {
            _renderTimer.Stop();
            return;
        }

        _displayThrottle = Approach(_displayThrottle, _targetThrottle);
        _displayBrake = Approach(_displayBrake, _targetBrake);
        _displaySteering = Approach(_displaySteering, _targetSteering);

        ApplyDisplay();

        if (!HasTargetDifference())
        {
            _renderTimer.Stop();
        }
    }

    private void ShowDisconnectedState()
    {
        Surface.Values = OverlayValues.Disconnected;
    }

    private void ApplyDisplay()
    {
        Surface.Values = new OverlayValues(
            Connected: true,
            Index: _index,
            ThrottlePercent: _displayThrottle,
            BrakePercent: _displayBrake,
            SteeringPercent: _displaySteering);
    }

    private bool HasTargetDifference()
        => Math.Abs(_targetThrottle - _displayThrottle) > 0.05
           || Math.Abs(_targetBrake - _displayBrake) > 0.05
           || Math.Abs(_targetSteering - _displaySteering) > 0.05;

    private static double Approach(double current, double target)
    {
        double difference = target - current;
        if (Math.Abs(difference) < 0.05)
        {
            return target;
        }

        return current + difference * 0.4;
    }
}
