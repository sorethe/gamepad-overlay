using System.Diagnostics;
using System.Windows;
using GamepadOverlay.App.Telemetry;
using GamepadOverlay.App.Tray;
using GamepadOverlay.App.XInput;
using GamepadOverlay.Core;
using GamepadOverlay.Core.Telemetry;

namespace GamepadOverlay.App;

public partial class App : Application
{
    private AppSettings _settings = new();
    private readonly OverlayModel _model = new();
    private readonly Stopwatch _telemetryClock = new();

    private XInputProvider? _xinputProvider;
    private ControllerPollService? _poller;
    private OverlayWindow? _overlay;
    private TrayIcon? _tray;
    private HotkeyManager? _hotkey;
    private TelemetryService? _telemetryService;
    private TelemetryWindow? _dashboard;

    private bool _applyingSettings;
    private bool _saveErrorShown;
    private bool _exiting;

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        ShutdownMode = ShutdownMode.OnExplicitShutdown;

        _settings = SettingsStore.Load();
        _settings.Normalize();
        _model.DeadzonePercent = _settings.DeadzonePercent;
        _telemetryClock.Start();

        _telemetryService = new TelemetryService();
        _telemetryService.ApplySettings(_settings.Telemetry);
        _telemetryService.RecordingStateChanged += UpdatePolling;

        _xinputProvider = new XInputProvider();

        _overlay = new OverlayWindow(_settings);
        MainWindow = _overlay;
        _overlay.PositionChanged += OnOverlayPositionChanged;
        _overlay.IsVisibleChanged += OnOverlayVisibilityChanged;
        _overlay.Show();
        SyncPositionToSettings();

        _poller = new ControllerPollService(_xinputProvider, Dispatcher)
        {
            PreferredControllerIndex = _settings.ControllerIndex,
        };
        _poller.FrameReceived += OnFrameReceived;

        _tray = new TrayIcon(_overlay.IsVisible, _settings.ClickThrough);
        _tray.ToggleOverlayRequested += ToggleOverlay;
        _tray.SettingsRequested += ShowSettings;
        _tray.TelemetryRequested += ShowTelemetryDashboard;
        _tray.ExitRequested += ExitApplication;
        _tray.AllowDraggingChanged += OnAllowDraggingChanged;

        RegisterStartupHotkey();

        UpdatePolling();
        _tray.UpdateState(_overlay.IsVisible, _settings.ClickThrough);
    }

    private void RegisterStartupHotkey()
    {
        string? error = null;

        try
        {
            if (_overlay is not null)
            {
                _hotkey = new HotkeyManager(_overlay, ToggleOverlay);
                if (!_hotkey.Register(_settings.Hotkey, out string registerError))
                {
                    error = registerError;
                }
            }
        }
        catch (InvalidOperationException ex)
        {
            error = ex.Message;
        }

        if (error is not null)
        {
            MessageBox.Show(
                $"Could not register the global hotkey {HotkeyText.Describe(_settings.Hotkey)}.\n\n" +
                $"{error}\n\nYou can choose another combination in Settings.",
                "GamepadOverlay",
                MessageBoxButton.OK,
                MessageBoxImage.Warning);
        }
    }

    private void OnFrameReceived(ControllerFrame frame)
    {
        if (_exiting || _overlay is null)
        {
            return;
        }

        OverlayValues values = _model.Update(frame);
        _overlay.SetValues(values);
        _telemetryService?.Add(
            TelemetrySample.From(frame, values, _telemetryClock.Elapsed.TotalSeconds));
    }

    /// <summary>
    /// Runs the controller poller while any consumer needs frames: the visible
    /// overlay, an open dashboard, or an active recording. This is what makes
    /// recording and the dashboard work with the overlay hidden.
    /// </summary>
    internal void UpdatePolling()
    {
        if (_exiting)
        {
            _poller?.Stop();
            return;
        }

        bool overlayVisible = _overlay?.IsVisible == true;
        bool dashboardOpen = _dashboard is { IsVisible: true };
        bool recording = _telemetryService?.Recorder.State != RecordingState.Idle;

        if (overlayVisible || dashboardOpen || recording)
        {
            _poller?.Start();
        }
        else
        {
            _poller?.Stop();
        }
    }

    private void OnOverlayVisibilityChanged(object? sender, DependencyPropertyChangedEventArgs e)
    {
        if (_exiting || _overlay is null)
        {
            return;
        }

        UpdatePolling();
        _tray?.UpdateState(_overlay.IsVisible, _settings.ClickThrough);
    }

    private void ToggleOverlay()
    {
        if (_exiting || _overlay is null)
        {
            return;
        }

        if (_overlay.IsVisible)
        {
            _overlay.Hide();
        }
        else
        {
            _overlay.Show();
        }
    }

    private void OnAllowDraggingChanged(bool allowDragging)
    {
        SetClickThrough(!allowDragging);
    }

    private void SetClickThrough(bool enabled)
    {
        if (_overlay is null)
        {
            return;
        }

        _settings.ClickThrough = enabled;
        _overlay.SetClickThrough(enabled);
        _tray?.UpdateState(_overlay.IsVisible, enabled);

        if (!_exiting)
        {
            SaveSettings();
        }
    }

    private void ShowSettings()
    {
        if (_exiting || _overlay is null)
        {
            return;
        }

        SyncPositionToSettings();
        var window = new SettingsWindow(_settings.Clone());
        window.SaveRequested += ApplySettings;

        try
        {
            window.ShowDialog();
        }
        finally
        {
            window.SaveRequested -= ApplySettings;
        }
    }

    private void ShowTelemetryDashboard()
    {
        if (_exiting || _telemetryService is null)
        {
            return;
        }

        if (_dashboard is not null)
        {
            _dashboard.BringToFront();
            UpdatePolling();
            return;
        }

        var window = new TelemetryWindow(_telemetryService, _settings.Telemetry);
        window.SettingsChanged += OnDashboardSettingsChanged;
        window.Closed += OnDashboardClosed;
        _dashboard = window;

        window.Show();
        window.Activate();
        UpdatePolling();
    }

    private void OnDashboardSettingsChanged(TelemetrySettings settings)
    {
        if (_exiting)
        {
            return;
        }

        _settings.Telemetry = settings.Clone();
        _settings.Normalize();
        _telemetryService?.ApplySettings(_settings.Telemetry);
        SaveSettings();
    }

    private void OnDashboardClosed(object? sender, EventArgs e)
    {
        if (sender is TelemetryWindow window)
        {
            window.SettingsChanged -= OnDashboardSettingsChanged;
            window.Closed -= OnDashboardClosed;

            if (ReferenceEquals(_dashboard, window))
            {
                _dashboard = null;
            }

            if (_exiting)
            {
                return;
            }

            _settings.Telemetry = window.ExportSettings();
            _settings.Normalize();
            _telemetryService?.ApplySettings(_settings.Telemetry);
            SaveSettings();
            UpdatePolling();
        }
    }

    private string? ApplySettings(AppSettings requested)
    {
        requested.Normalize();

        if (_overlay is null || _poller is null)
        {
            return "GamepadOverlay is still starting up. Try again in a moment.";
        }

        if (requested.Hotkey != _settings.Hotkey || _hotkey?.IsRegistered != true)
        {
            if (_hotkey is null)
            {
                if (requested.Hotkey != _settings.Hotkey)
                {
                    return "Global hotkey support is unavailable. Restart GamepadOverlay and try again.";
                }
            }
            else if (!_hotkey.Register(requested.Hotkey, out string error))
            {
                // Try to leave the previous hotkey working.
                _hotkey.Register(_settings.Hotkey, out _);
                return $"Could not register {HotkeyText.Describe(requested.Hotkey)}.\n\n{error}";
            }
        }

        _settings = requested;
        _model.DeadzonePercent = _settings.DeadzonePercent;
        _poller.PreferredControllerIndex = _settings.ControllerIndex;
        _telemetryService?.ApplySettings(_settings.Telemetry);
        _dashboard?.ApplyExternalSettings(_settings.Telemetry);

        _applyingSettings = true;
        try
        {
            _overlay.ApplyAppearance(_settings.Appearance.Current);

            if (_settings.HasPosition)
            {
                _overlay.ApplyPosition(_settings.PositionX, _settings.PositionY);
            }
            else
            {
                _overlay.ApplyDefaultPosition();
            }

            _overlay.SetClickThrough(_settings.ClickThrough);
        }
        finally
        {
            _applyingSettings = false;
        }

        SyncPositionToSettings();
        _tray?.UpdateState(_overlay.IsVisible, _settings.ClickThrough);
        SaveSettings();
        return null;
    }

    private void OnOverlayPositionChanged(double left, double top)
    {
        _settings.PositionX = (int)Math.Round(left);
        _settings.PositionY = (int)Math.Round(top);
        _settings.HasPosition = true;

        if (!_applyingSettings && !_exiting)
        {
            SaveSettings();
        }
    }

    private void SyncPositionToSettings()
    {
        if (_overlay is null)
        {
            return;
        }

        _settings.PositionX = (int)Math.Round(_overlay.Left);
        _settings.PositionY = (int)Math.Round(_overlay.Top);
        _settings.HasPosition = true;
    }

    private void SaveSettings()
    {
        _settings.Normalize();

        if (!SettingsStore.Save(_settings) && !_saveErrorShown)
        {
            _saveErrorShown = true;
            MessageBox.Show(
                $"Could not save settings to:\n{SettingsStore.FilePath}\n\n" +
                "Changes remain active for this session.",
                "GamepadOverlay",
                MessageBoxButton.OK,
                MessageBoxImage.Warning);
        }
    }

    private void ExitApplication()
    {
        if (_exiting)
        {
            return;
        }

        _exiting = true;
        UpdatePolling();
        SyncPositionToSettings();

        if (_dashboard is not null)
        {
            _settings.Telemetry = _dashboard.ExportSettings();
            _settings.Normalize();
            _telemetryService?.ApplySettings(_settings.Telemetry);
        }

        SaveSettings();

        _poller?.Dispose();
        _hotkey?.Dispose();
        _tray?.Dispose();
        _xinputProvider?.Dispose();

        if (_overlay is not null)
        {
            _overlay.AllowClose();
            _overlay.Close();
        }

        if (_dashboard is not null)
        {
            _dashboard.Close();
            _dashboard = null;
        }

        Shutdown();
    }

    protected override void OnExit(ExitEventArgs e)
    {
        if (!_exiting)
        {
            _exiting = true;
            SyncPositionToSettings();

            if (_dashboard is not null)
            {
                _settings.Telemetry = _dashboard.ExportSettings();
                _settings.Normalize();
            }

            SaveSettings();
            _poller?.Dispose();
            _hotkey?.Dispose();
            _tray?.Dispose();
            _xinputProvider?.Dispose();

            if (_dashboard is not null)
            {
                _dashboard.Close();
                _dashboard = null;
            }
        }

        base.OnExit(e);
    }
}
