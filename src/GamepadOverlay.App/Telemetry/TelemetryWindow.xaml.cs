using System.ComponentModel;
using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Threading;
using GamepadOverlay.App.Controls;
using GamepadOverlay.Core;
using GamepadOverlay.Core.Appearance;
using GamepadOverlay.Core.Telemetry;

namespace GamepadOverlay.App.Telemetry;

public partial class TelemetryWindow : Window
{
    private const double TickMilliseconds = 33.0;

    private readonly TelemetryService _service;
    private TelemetrySettings _working;
    private readonly DispatcherTimer _renderTimer;
    private readonly DispatcherTimer _persistTimer;
    private readonly Stopwatch _clock = Stopwatch.StartNew();
    private readonly List<SessionFileInfo> _savedSessions = new();

    private SessionDocument? _lastStoppedDocument;
    private double _lastTickSeconds;
    private double _nextObservationRefresh;
    private bool _loading = true;
    private bool _closed;
    private bool _syncingSeek;
    private bool _sessionsLoading;
    private int _analyticsGeneration;
    private int _observationGeneration;
    private bool _observationsBusy;
    private Brush _connectedBrush = Brushes.Gray;
    private Brush _mutedBrush = Brushes.Gray;
    private int _lastThrottle = int.MinValue;
    private int _lastBrake = int.MinValue;
    private int _lastSteering = int.MinValue;
    private GamepadButtons _lastButtons = (GamepadButtons)0xFFFF;
    private bool _hasButtonCache;
    private int _lastGraphCount = -1;
    private double _lastGraphEnd = double.NaN;
    private double _lastGraphWindow = -1.0;
    private bool _lastGraphPlayback;

    public TelemetryWindow(TelemetryService service, TelemetrySettings settings)
    {
        ArgumentNullException.ThrowIfNull(service);
        _service = service;
        _working = settings?.Clone() ?? new TelemetrySettings();
        _working.Normalize();

        InitializeComponent();

        LoadSettingsIntoControls();
        ApplyDashboardTheme();
        ApplyWindowGeometry();
        ApplyDensity();
        ApplyGraphOptions();

        _persistTimer = new DispatcherTimer(DispatcherPriority.Background)
        {
            Interval = TimeSpan.FromMilliseconds(450),
        };
        _persistTimer.Tick += OnPersistTick;

        _renderTimer = new DispatcherTimer(DispatcherPriority.Render)
        {
            Interval = TimeSpan.FromMilliseconds(TickMilliseconds),
        };
        _renderTimer.Tick += OnRenderTick;

        _service.RecordingStateChanged += OnRecordingStateChanged;
        Loaded += OnWindowLoaded;
        Closing += OnWindowClosing;
        Closed += OnWindowClosed;

        _clock.Restart();
        _lastTickSeconds = 0.0;
        _loading = false;

        UpdateRecorderUi();
        UpdatePlaybackUi();
        UpdateLiveStatus();
        UpdateLiveValues();
        UpdateGraphs();
    }

    /// <summary>Raised when dashboard settings changed and should be persisted.</summary>
    public event Action<TelemetrySettings>? SettingsChanged;

    /// <summary>Returns the current working settings, including window geometry.</summary>
    public TelemetrySettings ExportSettings()
    {
        if (!_closed)
        {
            CaptureWindowGeometry();
        }

        return _working.Clone();
    }

    /// <summary>
    /// Applies the functional settings exposed by the main Settings window.
    /// Dashboard-owned values (colors, opacity, signals, density, recording
    /// length and window geometry) are intentionally preserved: they may be
    /// newer than the clone the Settings window started with.
    /// </summary>
    public void ApplyExternalSettings(TelemetrySettings settings)
    {
        if (_closed || settings is null)
        {
            return;
        }

        _working.CollectionEnabled = settings.CollectionEnabled;
        _working.HistorySeconds = settings.HistorySeconds;
        _working.SampleIntervalMilliseconds = settings.SampleIntervalMilliseconds;
        _working.AutoSaveSessions = settings.AutoSaveSessions;
        _working.Normalize();

        _loading = true;
        try
        {
            SettingsCollectionCheck.IsChecked = _working.CollectionEnabled;
            SettingsHistorySlider.Value = _working.HistorySeconds;
            HistorySlider.Value = _working.HistorySeconds;
            HistoryValueText.Text = $"{_working.HistorySeconds:0}s";
            SettingsSampleSlider.Value = _working.SampleIntervalMilliseconds;
            SettingsAutoSaveCheck.IsChecked = _working.AutoSaveSessions;
            UpdateSettingValueLabels();
        }
        finally
        {
            _loading = false;
        }

        _service.ApplySettings(_working);
        UpdateRecorderUi();
        UpdateLiveStatus();
    }

    /// <summary>Restores and focuses the window when it already exists.</summary>
    public void BringToFront()
    {
        if (WindowState == WindowState.Minimized)
        {
            WindowState = WindowState.Normal;
        }

        Show();
        Activate();
        Topmost = true;
        Topmost = false;
        Focus();
    }

    private void OnWindowLoaded(object sender, RoutedEventArgs e)
    {
        _clock.Restart();
        _lastTickSeconds = 0.0;
        _renderTimer.Start();
        _ = RefreshSessionListAsync();
        _ = RefreshAnalyticsAsync();
        _ = RefreshObservationsAsync(showStatus: false);
    }

    private void OnRenderTick(object? sender, EventArgs e)
    {
        if (_closed)
        {
            return;
        }

        double now = _clock.Elapsed.TotalSeconds;
        double delta = Math.Clamp(now - _lastTickSeconds, 0.0, 0.25);
        _lastTickSeconds = now;

        SessionPlayer player = _service.Player;
        if (player.IsPlaying)
        {
            player.Advance(TimeSpan.FromSeconds(delta));
            UpdatePlaybackProgress();
        }

        UpdateLiveStatus();
        UpdateLiveValues();
        UpdateGraphs();
        UpdateRecorderUi();
        UpdatePlaybackProgress();

        if (IsTabActive("Observations") && now >= _nextObservationRefresh)
        {
            _nextObservationRefresh = now + 1.0;
            _ = RefreshObservationsAsync(showStatus: false);
        }
    }

    private void OnPersistTick(object? sender, EventArgs e)
    {
        _persistTimer.Stop();
        if (!_closed)
        {
            SettingsChanged?.Invoke(_working.Clone());
        }
    }

    private void RequestSettingsPersist()
    {
        if (_loading)
        {
            return;
        }

        _service.ApplySettings(_working);
        _persistTimer.Stop();
        _persistTimer.Start();
    }

    private void FlushSettingsPersist()
    {
        _persistTimer.Stop();
        if (!_closed)
        {
            SettingsChanged?.Invoke(_working.Clone());
        }
    }

    private void OnWindowClosing(object? sender, CancelEventArgs e)
    {
        _renderTimer.Stop();
        CaptureWindowGeometry();
        FlushSettingsPersist();
    }

    private void OnWindowClosed(object? sender, EventArgs e)
    {
        _closed = true;
        _renderTimer.Stop();
        _persistTimer.Stop();
        _service.RecordingStateChanged -= OnRecordingStateChanged;
    }

    private void OnCloseClick(object sender, RoutedEventArgs e) => Close();

    // ---------------------------------------------------------------- geometry

    private void ApplyWindowGeometry()
    {
        Rect workArea = SystemParameters.WorkArea;
        double maxWidth = Math.Max(TelemetrySettings.MinDashboardWidth, workArea.Width - 24.0);
        double maxHeight = Math.Max(TelemetrySettings.MinDashboardHeight, workArea.Height - 24.0);
        double width = Math.Clamp(_working.DashboardWidth, MinWidth, maxWidth);
        double height = Math.Clamp(_working.DashboardHeight, MinHeight, maxHeight);

        Width = width;
        Height = height;

        if (_working.HasDashboardPosition)
        {
            WindowStartupLocation = WindowStartupLocation.Manual;
            (double left, double top) = ScreenPlacement.Clamp(
                _working.DashboardX,
                _working.DashboardY,
                width,
                height);
            Left = left;
            Top = top;
        }
        else
        {
            WindowStartupLocation = WindowStartupLocation.CenterScreen;
        }

        Opacity = Math.Clamp(
            _working.DashboardOpacity,
            TelemetrySettings.MinDashboardOpacity,
            TelemetrySettings.MaxDashboardOpacity);
    }

    private void CaptureWindowGeometry()
    {
        Rect bounds = WindowState == WindowState.Normal
            ? new Rect(Left, Top, ActualWidth > 0 ? ActualWidth : Width, ActualHeight > 0 ? ActualHeight : Height)
            : RestoreBounds;

        if (bounds.Width <= 0 || bounds.Height <= 0 ||
            !double.IsFinite(bounds.X) || !double.IsFinite(bounds.Y))
        {
            return;
        }

        double width = Math.Clamp(
            bounds.Width,
            TelemetrySettings.MinDashboardWidth,
            TelemetrySettings.MaxDashboardWidth);
        double height = Math.Clamp(
            bounds.Height,
            TelemetrySettings.MinDashboardHeight,
            TelemetrySettings.MaxDashboardHeight);
        (double left, double top) = ScreenPlacement.Clamp(bounds.X, bounds.Y, width, height);

        _working.HasDashboardPosition = true;
        _working.DashboardX = (int)Math.Round(left);
        _working.DashboardY = (int)Math.Round(top);
        _working.DashboardWidth = width;
        _working.DashboardHeight = height;
    }

    private void OnResetWindowClick(object sender, RoutedEventArgs e)
    {
        _working.HasDashboardPosition = false;
        _working.DashboardWidth = TelemetrySettings.DefaultDashboardWidth;
        _working.DashboardHeight = TelemetrySettings.DefaultDashboardHeight;

        Rect workArea = SystemParameters.WorkArea;
        Width = Math.Clamp(TelemetrySettings.DefaultDashboardWidth, MinWidth, workArea.Width - 24.0);
        Height = Math.Clamp(TelemetrySettings.DefaultDashboardHeight, MinHeight, workArea.Height - 24.0);
        Left = workArea.Left + Math.Max(0.0, (workArea.Width - Width) / 2.0);
        Top = workArea.Top + Math.Max(0.0, (workArea.Height - Height) / 2.0);
        WindowStartupLocation = WindowStartupLocation.Manual;

        RequestSettingsPersist();
    }

    // ------------------------------------------------------------------ theme

    private void LoadSettingsIntoControls()
    {
        ThrottleCheck.IsChecked = _working.ShowThrottle;
        BrakeCheck.IsChecked = _working.ShowBrake;
        CombinedCheck.IsChecked = _working.ShowCombined;
        SteeringCheck.IsChecked = _working.ShowSteering;

        HistorySlider.Value = _working.HistorySeconds;
        HistoryValueText.Text = $"{_working.HistorySeconds:0}s";

        SettingsCollectionCheck.IsChecked = _working.CollectionEnabled;
        SettingsHistorySlider.Value = _working.HistorySeconds;
        SettingsSampleSlider.Value = _working.SampleIntervalMilliseconds;
        SettingsMaxMinutesSlider.Value = _working.MaxRecordingMinutes;
        SettingsAutoSaveCheck.IsChecked = _working.AutoSaveSessions;
        SettingsOpacitySlider.Value = _working.DashboardOpacity;
        SettingsDensitySlider.Value = _working.LayoutDensity;

        SettingsThrottleCheck.IsChecked = _working.ShowThrottle;
        SettingsBrakeCheck.IsChecked = _working.ShowBrake;
        SettingsCombinedCheck.IsChecked = _working.ShowCombined;
        SettingsSteeringCheck.IsChecked = _working.ShowSteering;

        BackgroundColorField.Value = _working.BackgroundColor;
        SurfaceColorField.Value = _working.SurfaceColor;
        TextColorField.Value = _working.TextColor;
        MutedColorField.Value = _working.MutedTextColor;
        GridColorField.Value = _working.GridColor;
        ThrottleColorField.Value = _working.ThrottleColor;
        BrakeColorField.Value = _working.BrakeColor;
        SteeringColorField.Value = _working.SteeringColor;
        CombinedColorField.Value = _working.CombinedColor;

        SpeedCombo.SelectedIndex = 2;
        UpdateSettingValueLabels();
    }

    private void UpdateSettingValueLabels()
    {
        SettingsHistoryValueText.Text = $"{_working.HistorySeconds:0}s";
        SettingsSampleValueText.Text = $"{_working.SampleIntervalMilliseconds:0} ms";
        SettingsMaxMinutesText.Text = $"{_working.MaxRecordingMinutes} min";
        SettingsOpacityValueText.Text = $"{_working.DashboardOpacity:0.00}";
        SettingsDensityValueText.Text = $"{_working.LayoutDensity:0.00}×";
    }

    private void ApplyDashboardTheme()
    {
        Resources["TelemetryBackground"] = AppearanceVisuals.CreateBrush(_working.BackgroundColor);
        Resources["TelemetrySurface"] = AppearanceVisuals.CreateBrush(_working.SurfaceColor);
        Resources["TelemetryText"] = AppearanceVisuals.CreateBrush(_working.TextColor);
        Resources["TelemetryMuted"] = AppearanceVisuals.CreateBrush(_working.MutedTextColor);
        Resources["TelemetryGrid"] = AppearanceVisuals.CreateBrush(_working.GridColor);

        RgbaColor borderColor = _working.GridColor.A < 0x40
            ? new RgbaColor(
                _working.GridColor.R,
                _working.GridColor.G,
                _working.GridColor.B,
                0x40)
            : _working.GridColor;
        Resources["TelemetryBorder"] = AppearanceVisuals.CreateBrush(borderColor);

        Resources["TelemetryThrottle"] = AppearanceVisuals.CreateBrush(_working.ThrottleColor);
        Resources["TelemetryBrake"] = AppearanceVisuals.CreateBrush(_working.BrakeColor);
        Resources["TelemetrySteering"] = AppearanceVisuals.CreateBrush(_working.SteeringColor);
        Resources["TelemetryCombined"] = AppearanceVisuals.CreateBrush(_working.CombinedColor);

        _connectedBrush = AppearanceVisuals.CreateBrush(_working.ThrottleColor);
        _mutedBrush = AppearanceVisuals.CreateBrush(_working.MutedTextColor);
        ApplyGraphPalette();
    }

    private void ApplyGraphPalette()
    {
        Color text = AppearanceVisuals.ToColor(_working.TextColor);
        Color muted = AppearanceVisuals.ToColor(_working.MutedTextColor);
        Color grid = AppearanceVisuals.ToColor(_working.GridColor);
        PedalGraph.SetPalette(
            text,
            muted,
            grid,
            AppearanceVisuals.ToColor(_working.ThrottleColor),
            AppearanceVisuals.ToColor(_working.BrakeColor),
            AppearanceVisuals.ToColor(_working.SteeringColor),
            AppearanceVisuals.ToColor(_working.CombinedColor));
        SteeringGraph.SetPalette(
            text,
            muted,
            grid,
            AppearanceVisuals.ToColor(_working.ThrottleColor),
            AppearanceVisuals.ToColor(_working.BrakeColor),
            AppearanceVisuals.ToColor(_working.SteeringColor),
            AppearanceVisuals.ToColor(_working.CombinedColor));
    }

    private void ApplyDensity()
    {
        double density = Math.Clamp(
            _working.LayoutDensity,
            TelemetrySettings.MinLayoutDensity,
            TelemetrySettings.MaxLayoutDensity);
        FontSize = 13.0 * density;
        PedalGraph.Height = 218.0 * density;
        SteeringGraph.Height = 150.0 * density;
    }

    private void ApplyGraphOptions()
    {
        PedalGraph.ShowThrottle = _working.ShowThrottle;
        PedalGraph.ShowBrake = _working.ShowBrake;
        PedalGraph.ShowCombined = _working.ShowCombined;
        SteeringGraph.ShowSteering = _working.ShowSteering;
        PedalGraph.InvalidateVisual();
        SteeringGraph.InvalidateVisual();
    }

    // -------------------------------------------------------------- live view

    private void UpdateLiveStatus()
    {
        bool playback = _service.Player.Session is not null;
        PlaybackBanner.Visibility = playback ? Visibility.Visible : Visibility.Collapsed;

        if (playback)
        {
            SessionDocument session = _service.Player.Session!;
            PlaybackBannerText.Text =
                $"Playback · {session.Name ?? "session"} · {_service.Player.PositionSeconds:0.0}s";
        }

        bool collecting = _working.CollectionEnabled;
        CollectionStatusText.Text = collecting
            ? $"Collecting · ~{1000.0 / Math.Max(1.0, _working.SampleIntervalMilliseconds):0} Hz · {_service.History.Count} samples"
            : "Telemetry collection is disabled";

        TelemetrySample? sample = CurrentDisplaySample();
        bool connected = sample?.Connected == true;

        ConnectionDot.Fill = connected ? _connectedBrush : _mutedBrush;

        if (!collecting)
        {
            ConnectionText.Text = "Telemetry collection is disabled";
            ConnectionDetailText.Text = "Enable it in Settings to collect controller input.";
        }
        else if (playback)
        {
            ConnectionText.Text = sample is null ? "Playback ready" : "Playback";
            ConnectionDetailText.Text = sample is null
                ? "Press Play in Sessions to drive the graphs."
                : $"Controller {sample.Value.ControllerIndex + 1} · t={sample.Value.TimeSeconds:0.0}s";
        }
        else if (sample is null)
        {
            ConnectionText.Text = "Waiting for controller input";
            ConnectionDetailText.Text = "Samples appear as soon as a controller is read.";
        }
        else if (!connected)
        {
            ConnectionText.Text = "No controller connected";
            ConnectionDetailText.Text = "The compact overlay is still available.";
        }
        else
        {
            ConnectionText.Text = $"Controller {sample.Value.ControllerIndex + 1} connected";
            ConnectionDetailText.Text = _working.CollectionEnabled
                ? "Live input"
                : string.Empty;
        }
    }

    private void UpdateLiveValues()
    {
        TelemetrySample? sample = CurrentDisplaySample();
        if (sample is null)
        {
            if (_lastThrottle != int.MinValue)
            {
                ThrottleValueText.Text = "—";
                BrakeValueText.Text = "—";
                SteeringValueText.Text = "—";
                ButtonsValueText.Text = "—";
                _lastThrottle = int.MinValue;
                _lastBrake = int.MinValue;
                _lastSteering = int.MinValue;
                _hasButtonCache = false;
            }

            return;
        }

        TelemetrySample value = sample.Value;
        int throttle = (int)Math.Round(value.ThrottlePercent);
        int brake = (int)Math.Round(value.BrakePercent);
        int steering = (int)Math.Round(value.SteeringPercent);

        if (throttle != _lastThrottle)
        {
            _lastThrottle = throttle;
            ThrottleValueText.Text = $"{value.ThrottlePercent:0}%";
        }

        if (brake != _lastBrake)
        {
            _lastBrake = brake;
            BrakeValueText.Text = $"{value.BrakePercent:0}%";
        }

        if (steering != _lastSteering)
        {
            _lastSteering = steering;
            SteeringValueText.Text = FormatSignedPercent(value.SteeringPercent);
        }

        if (!_hasButtonCache || value.Buttons != _lastButtons)
        {
            _hasButtonCache = true;
            _lastButtons = value.Buttons;
            ButtonsValueText.Text = FormatButtons(value.Buttons);
        }
    }

    private TelemetrySample? CurrentDisplaySample()
    {
        if (_service.Player.Session is not null)
        {
            return _service.Player.CurrentSample;
        }

        return _service.Latest;
    }

    private void UpdateGraphs(bool force = false)
    {
        double window = _working.HistorySeconds;
        TelemetrySample[] samples;
        double endTime;

        SessionDocument? session = _service.Player.Session;
        bool playback = session is not null;
        if (session is not null)
        {
            double origin = session.Samples.Count > 0 ? session.Samples[0].TimeSeconds : 0.0;
            endTime = origin + _service.Player.PositionSeconds;
            samples = CollectPlaybackWindow(session, endTime, window);
            if (samples.Length == 0 && session.Samples.Count > 0)
            {
                endTime = session.Samples[0].TimeSeconds + window * 0.25;
                samples = CollectPlaybackWindow(session, endTime, window);
            }
        }
        else
        {
            samples = _service.History.Snapshot(window + 1.0);
            endTime = samples.Length > 0 ? samples[^1].TimeSeconds : 0.0;
        }

        if (!force &&
            playback == _lastGraphPlayback &&
            samples.Length == _lastGraphCount &&
            Math.Abs(endTime - _lastGraphEnd) < 0.000001 &&
            Math.Abs(window - _lastGraphWindow) < 0.000001)
        {
            return;
        }

        _lastGraphPlayback = playback;
        _lastGraphCount = samples.Length;
        _lastGraphEnd = endTime;
        _lastGraphWindow = window;

        PedalGraph.Playback = playback;
        SteeringGraph.Playback = playback;
        PedalGraph.SetSamples(samples, window, endTime);
        SteeringGraph.SetSamples(samples, window, endTime);
    }

    private static TelemetrySample[] CollectPlaybackWindow(
        SessionDocument session,
        double endTime,
        double windowSeconds)
    {
        List<SessionSample> source = session.Samples;
        if (source.Count == 0)
        {
            return [];
        }

        double startTime = endTime - windowSeconds;
        int start = LowerBound(source, startTime);
        int end = UpperBound(source, endTime);
        if (end <= start)
        {
            return [];
        }

        var result = new TelemetrySample[end - start];
        for (int i = 0; i < result.Length; i++)
        {
            result[i] = source[start + i].ToSample();
        }

        return result;
    }

    private static int LowerBound(List<SessionSample> samples, double time)
    {
        int low = 0;
        int high = samples.Count;
        while (low < high)
        {
            int middle = low + (high - low) / 2;
            if (samples[middle].TimeSeconds < time)
            {
                low = middle + 1;
            }
            else
            {
                high = middle;
            }
        }

        return low;
    }

    private static int UpperBound(List<SessionSample> samples, double time)
    {
        int low = 0;
        int high = samples.Count;
        while (low < high)
        {
            int middle = low + (high - low) / 2;
            if (samples[middle].TimeSeconds <= time)
            {
                low = middle + 1;
            }
            else
            {
                high = middle;
            }
        }

        return low;
    }

    private static string FormatSignedPercent(double value) =>
        value switch
        {
            > 0.5 => $"+{value:0}%",
            < -0.5 => $"-{Math.Abs(value):0}%",
            _ => "0%",
        };

    private static string FormatButtons(GamepadButtons buttons)
    {
        if (buttons == GamepadButtons.None)
        {
            return "None";
        }

        var parts = new List<string>(8);
        AppendButton(parts, buttons, GamepadButtons.A, "A");
        AppendButton(parts, buttons, GamepadButtons.B, "B");
        AppendButton(parts, buttons, GamepadButtons.X, "X");
        AppendButton(parts, buttons, GamepadButtons.Y, "Y");
        AppendButton(parts, buttons, GamepadButtons.LeftShoulder, "LB");
        AppendButton(parts, buttons, GamepadButtons.RightShoulder, "RB");
        AppendButton(parts, buttons, GamepadButtons.Back, "Back");
        AppendButton(parts, buttons, GamepadButtons.Start, "Start");
        AppendButton(parts, buttons, GamepadButtons.LeftThumb, "LS");
        AppendButton(parts, buttons, GamepadButtons.RightThumb, "RS");
        AppendButton(parts, buttons, GamepadButtons.DPadUp, "D↑");
        AppendButton(parts, buttons, GamepadButtons.DPadDown, "D↓");
        AppendButton(parts, buttons, GamepadButtons.DPadLeft, "D←");
        AppendButton(parts, buttons, GamepadButtons.DPadRight, "D→");

        return parts.Count == 0 ? "None" : string.Join("  ", parts);
    }

    private static void AppendButton(
        List<string> parts,
        GamepadButtons buttons,
        GamepadButtons flag,
        string label)
    {
        if (buttons.HasFlag(flag))
        {
            parts.Add(label);
        }
    }

    private static string FormatDuration(double seconds)
    {
        if (!double.IsFinite(seconds) || seconds <= 0.0)
        {
            return "0.0 s";
        }

        if (seconds < 60.0)
        {
            return $"{seconds:0.0} s";
        }

        int minutes = (int)(seconds / 60.0);
        double remainder = seconds - minutes * 60.0;
        return minutes < 60
            ? $"{minutes}:{remainder:00.0}"
            : $"{minutes / 60}:{minutes % 60:00}:{remainder:00.0}";
    }

    // --------------------------------------------------------------- signals

    private void OnSignalCheckChanged(object sender, RoutedEventArgs e)
    {
        if (_loading)
        {
            return;
        }

        _working.ShowThrottle = ThrottleCheck.IsChecked == true;
        _working.ShowBrake = BrakeCheck.IsChecked == true;
        _working.ShowCombined = CombinedCheck.IsChecked == true;
        _working.ShowSteering = SteeringCheck.IsChecked == true;

        SyncSignalChecks(fromLive: true);
        ApplyGraphOptions();
        RequestSettingsPersist();
    }

    private void OnVisibleSignalsChanged(object sender, RoutedEventArgs e)
    {
        if (_loading)
        {
            return;
        }

        _working.ShowThrottle = SettingsThrottleCheck.IsChecked == true;
        _working.ShowBrake = SettingsBrakeCheck.IsChecked == true;
        _working.ShowCombined = SettingsCombinedCheck.IsChecked == true;
        _working.ShowSteering = SettingsSteeringCheck.IsChecked == true;

        SyncSignalChecks(fromLive: false);
        ApplyGraphOptions();
        RequestSettingsPersist();
    }

    private void SyncSignalChecks(bool fromLive)
    {
        if (fromLive)
        {
            SettingsThrottleCheck.IsChecked = _working.ShowThrottle;
            SettingsBrakeCheck.IsChecked = _working.ShowBrake;
            SettingsCombinedCheck.IsChecked = _working.ShowCombined;
            SettingsSteeringCheck.IsChecked = _working.ShowSteering;
        }
        else
        {
            ThrottleCheck.IsChecked = _working.ShowThrottle;
            BrakeCheck.IsChecked = _working.ShowBrake;
            CombinedCheck.IsChecked = _working.ShowCombined;
            SteeringCheck.IsChecked = _working.ShowSteering;
        }
    }

    private void OnLiveHistoryChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
    {
        if (_loading)
        {
            return;
        }

        _working.HistorySeconds = Math.Round(HistorySlider.Value);
        HistoryValueText.Text = $"{_working.HistorySeconds:0}s";
        SettingsHistorySlider.Value = _working.HistorySeconds;
        UpdateSettingValueLabels();
        RequestSettingsPersist();
    }

    private void OnSettingsHistoryChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
    {
        if (_loading)
        {
            return;
        }

        _working.HistorySeconds = Math.Round(SettingsHistorySlider.Value);
        HistorySlider.Value = _working.HistorySeconds;
        HistoryValueText.Text = $"{_working.HistorySeconds:0}s";
        UpdateSettingValueLabels();
        RequestSettingsPersist();
    }

    private void OnSettingsSampleChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
    {
        if (_loading)
        {
            return;
        }

        _working.SampleIntervalMilliseconds = Math.Round(SettingsSampleSlider.Value);
        UpdateSettingValueLabels();
        RequestSettingsPersist();
    }

    private void OnSettingsMaxMinutesChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
    {
        if (_loading)
        {
            return;
        }

        _working.MaxRecordingMinutes = (int)Math.Round(SettingsMaxMinutesSlider.Value);
        UpdateSettingValueLabels();
        _service.ApplySettings(_working);
        RequestSettingsPersist();
    }

    private void OnSettingsOpacityChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
    {
        if (_loading)
        {
            return;
        }

        _working.DashboardOpacity = Math.Clamp(
            SettingsOpacitySlider.Value,
            TelemetrySettings.MinDashboardOpacity,
            TelemetrySettings.MaxDashboardOpacity);
        Opacity = _working.DashboardOpacity;
        UpdateSettingValueLabels();
        RequestSettingsPersist();
    }

    private void OnSettingsDensityChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
    {
        if (_loading)
        {
            return;
        }

        _working.LayoutDensity = Math.Clamp(
            SettingsDensitySlider.Value,
            TelemetrySettings.MinLayoutDensity,
            TelemetrySettings.MaxLayoutDensity);
        ApplyDensity();
        UpdateSettingValueLabels();
        RequestSettingsPersist();
    }

    private void OnCollectionSettingChanged(object sender, RoutedEventArgs e)
    {
        if (_loading)
        {
            return;
        }

        _working.CollectionEnabled = SettingsCollectionCheck.IsChecked == true;
        RequestSettingsPersist();
        UpdateRecorderUi();
        UpdateLiveStatus();
    }

    private void OnAutoSaveSettingChanged(object sender, RoutedEventArgs e)
    {
        if (_loading)
        {
            return;
        }

        _working.AutoSaveSessions = SettingsAutoSaveCheck.IsChecked == true;
        RequestSettingsPersist();
        UpdateRecorderUi();
    }

    private void OnColorChanged(object? sender, EventArgs e)
    {
        if (_loading || sender is not ColorField field || field.HasError)
        {
            return;
        }

        if (ReferenceEquals(field, BackgroundColorField))
        {
            _working.BackgroundColor = field.Value;
        }
        else if (ReferenceEquals(field, SurfaceColorField))
        {
            _working.SurfaceColor = field.Value;
        }
        else if (ReferenceEquals(field, TextColorField))
        {
            _working.TextColor = field.Value;
        }
        else if (ReferenceEquals(field, MutedColorField))
        {
            _working.MutedTextColor = field.Value;
        }
        else if (ReferenceEquals(field, GridColorField))
        {
            _working.GridColor = field.Value;
        }
        else if (ReferenceEquals(field, ThrottleColorField))
        {
            _working.ThrottleColor = field.Value;
        }
        else if (ReferenceEquals(field, BrakeColorField))
        {
            _working.BrakeColor = field.Value;
        }
        else if (ReferenceEquals(field, SteeringColorField))
        {
            _working.SteeringColor = field.Value;
        }
        else if (ReferenceEquals(field, CombinedColorField))
        {
            _working.CombinedColor = field.Value;
        }

        ApplyDashboardTheme();
        RequestSettingsPersist();
    }

    private bool IsTabActive(string header) =>
        MainTabs.SelectedItem is TabItem item &&
        string.Equals(item.Header?.ToString(), header, StringComparison.Ordinal);

    private void OnTabSelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (_loading)
        {
            return;
        }

        if (IsTabActive("Sessions"))
        {
            _ = RefreshSessionListAsync();
        }
        else if (IsTabActive("Analytics"))
        {
            _ = RefreshAnalyticsAsync();
        }
        else if (IsTabActive("Observations"))
        {
            _nextObservationRefresh = _clock.Elapsed.TotalSeconds + 1.0;
            _ = RefreshObservationsAsync(showStatus: true);
        }
    }
}
