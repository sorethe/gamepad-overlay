using System.ComponentModel;
using System.Windows;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Threading;
using GamepadOverlay.App.Interop;
using GamepadOverlay.Core;

namespace GamepadOverlay.App;

public partial class OverlayWindow : Window
{
    private static readonly Brush NormalValueBrush = CreateBrush(Color.FromRgb(0xF2, 0xFF, 0xFF));
    private static readonly Brush DisconnectedValueBrush = CreateBrush(Color.FromRgb(0xFB, 0xBF, 0x24));

    private readonly DispatcherTimer _renderTimer;

    private nint _windowHandle;
    private bool _clickThrough;
    private bool _connected;
    private bool _allowClose;

    private double _targetThrottle;
    private double _targetBrake;
    private double _targetSteering;
    private double _displayThrottle;
    private double _displayBrake;
    private double _displaySteering;

    private int _lastThrottle = int.MinValue;
    private int _lastBrake = int.MinValue;
    private int _lastSteering = int.MinValue;

    public OverlayWindow(AppSettings settings)
    {
        InitializeComponent();

        Width = settings.OverlayWidth;
        Height = settings.OverlayHeight;
        Opacity = settings.Opacity;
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

    public void ApplySize(double width, double height)
    {
        Width = width;
        Height = height;
        (double left, double top) = ScreenPlacement.Clamp(Left, Top, width, height);
        Left = left;
        Top = top;
        PositionChanged?.Invoke(Left, Top);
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
            ShowConnectedState();
        }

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

        ApplyDisplay(forceText: false);

        if (!HasTargetDifference())
        {
            _renderTimer.Stop();
        }
    }

    private void ShowDisconnectedState()
    {
        _lastThrottle = int.MinValue;
        _lastBrake = int.MinValue;
        _lastSteering = int.MinValue;

        ThrottleBar.Value = 0;
        BrakeBar.Value = 0;
        Steering.Value = 0;
        ThrottleValue.Text = "—";
        BrakeValue.Text = "—";
        SteeringValue.Text = "NO CONTROLLER";
        SteeringValue.Foreground = DisconnectedValueBrush;
    }

    private void ShowConnectedState()
    {
        SteeringValue.Foreground = NormalValueBrush;
        _lastThrottle = int.MinValue;
        _lastBrake = int.MinValue;
        _lastSteering = int.MinValue;
        ApplyDisplay(forceText: true);
    }

    private void ApplyDisplay(bool forceText)
    {
        ThrottleBar.Value = _displayThrottle;
        BrakeBar.Value = _displayBrake;
        Steering.Value = _displaySteering;

        int throttle = (int)Math.Round(_displayThrottle, MidpointRounding.AwayFromZero);
        if (forceText || throttle != _lastThrottle)
        {
            _lastThrottle = throttle;
            ThrottleValue.Text = ValueFormat.Percent(throttle);
        }

        int brake = (int)Math.Round(_displayBrake, MidpointRounding.AwayFromZero);
        if (forceText || brake != _lastBrake)
        {
            _lastBrake = brake;
            BrakeValue.Text = ValueFormat.Percent(brake);
        }

        int steeringMagnitude = (int)Math.Round(Math.Abs(_displaySteering), MidpointRounding.AwayFromZero);
        int steering = _displaySteering < 0 ? -steeringMagnitude : steeringMagnitude;
        if (forceText || steering != _lastSteering)
        {
            _lastSteering = steering;
            SteeringValue.Text = ValueFormat.Steering(_displaySteering);
        }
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

    private static Brush CreateBrush(Color color)
    {
        var brush = new SolidColorBrush(color);
        brush.Freeze();
        return brush;
    }
}
