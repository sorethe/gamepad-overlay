using System.Globalization;
using System.Windows;
using System.Windows.Input;
using GamepadOverlay.Core;
using GamepadOverlay.Core.Appearance;

namespace GamepadOverlay.App;

public partial class SettingsWindow : Window
{
    private static readonly OverlayValues SimulatedPreviewValues =
        new(true, 0, 72.0, 38.0, -35.0);

    private readonly AppSettings _working;
    private HotkeyConfig _hotkey;
    private bool _loading = true;

    public SettingsWindow(AppSettings current)
    {
        InitializeComponent();

        Rect workArea = SystemParameters.WorkArea;
        double availableHeight = Math.Max(MinHeight, workArea.Height - 40.0);
        double availableWidth = Math.Max(MinWidth, workArea.Width - 40.0);
        MaxHeight = availableHeight;
        MaxWidth = availableWidth;
        Height = Math.Min(760.0, availableHeight);
        Width = Math.Min(1140.0, availableWidth);

        _working = current.Clone();
        _working.Normalize();
        _hotkey = _working.Hotkey;

        DeadzoneSlider.Value = _working.DeadzonePercent;
        ClickThroughCheck.IsChecked = _working.ClickThrough;

        TelemetryCollectionCheck.IsChecked = _working.Telemetry.CollectionEnabled;
        TelemetryHistorySlider.Value = _working.Telemetry.HistorySeconds;
        TelemetrySampleSlider.Value = _working.Telemetry.SampleIntervalMilliseconds;
        TelemetryAutoSaveCheck.IsChecked = _working.Telemetry.AutoSaveSessions;

        ControllerCombo.Items.Add("Auto (lowest connected)");
        for (int index = 1; index <= AppSettings.MaxControllerIndex + 1; index++)
        {
            ControllerCombo.Items.Add($"Controller {index}");
        }

        ControllerCombo.SelectedIndex = Math.Clamp(
            _working.ControllerIndex + 1,
            0,
            AppSettings.MaxControllerIndex + 1);

        PositionXBox.Text = _working.PositionX.ToString(CultureInfo.InvariantCulture);
        PositionYBox.Text = _working.PositionY.ToString(CultureInfo.InvariantCulture);
        HotkeyBox.Text = HotkeyText.Describe(_hotkey);

        AppearanceEditor.AppearanceChanged += OnAppearanceChanged;
        AppearanceEditor.Load(_working.Appearance);

        _loading = false;
        UpdateValueLabels();
        UpdateTelemetryLabels();
        UpdatePreview();
    }

    /// <summary>
    /// Returns null when the settings were applied, or a user-facing error
    /// message. The window stays open on error.
    /// </summary>
    public event Func<AppSettings, string?>? SaveRequested;

    private void OnAppearanceChanged(object? sender, EventArgs e)
    {
        UpdatePreview();
    }

    private void OnPreviewDisconnectedChanged(object sender, RoutedEventArgs e)
    {
        UpdatePreview();
    }

    private void UpdatePreview()
    {
        OverlayAppearance appearance = _working.Appearance.Current;
        PreviewSurface.Appearance = appearance.Clone();
        PreviewSurface.PreviewValues = PreviewDisconnectedCheck.IsChecked == true
            ? OverlayValues.Disconnected
            : SimulatedPreviewValues;
        PreviewSurface.Opacity = appearance.OverlayOpacity;

        OverlayWindowMetrics metrics = OverlayLayout.Resolve(appearance).Window;
        PreviewSizeText.Text = $"Rendered {metrics.Width:0} × {metrics.Height:0} DIPs";
    }

    private void OnSliderValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
    {
        if (_loading)
        {
            return;
        }

        UpdateValueLabels();
    }

    private void UpdateValueLabels()
    {
        DeadzoneValueText.Text = $"{DeadzoneSlider.Value:0}%";
    }

    private void OnTelemetrySliderChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
    {
        if (_loading)
        {
            return;
        }

        UpdateTelemetryLabels();
    }

    private void UpdateTelemetryLabels()
    {
        TelemetryHistoryValueText.Text = $"{TelemetryHistorySlider.Value:0} s";
        TelemetrySampleValueText.Text = $"{TelemetrySampleSlider.Value:0} ms";
    }

    private void OnCenterClick(object sender, RoutedEventArgs e)
    {
        Rect workArea = SystemParameters.WorkArea;
        OverlayWindowMetrics metrics = OverlayLayout.Resolve(_working.Appearance.Current).Window;
        double left = workArea.Left + (workArea.Width - metrics.Width) / 2.0;
        double top = workArea.Top + (workArea.Height - metrics.Height) / 2.0;

        PositionXBox.Text = Math.Round(left).ToString(CultureInfo.InvariantCulture);
        PositionYBox.Text = Math.Round(top).ToString(CultureInfo.InvariantCulture);
    }

    private void OnResetHotkeyClick(object sender, RoutedEventArgs e)
    {
        _hotkey = HotkeyConfig.Default;
        HotkeyBox.Text = HotkeyText.Describe(_hotkey);
    }

    private void HotkeyBox_PreviewKeyDown(object sender, KeyEventArgs e)
    {
        Key key = e.Key == Key.System ? e.SystemKey : e.Key;

        if (key == Key.Tab && Keyboard.Modifiers == ModifierKeys.None)
        {
            return;
        }

        e.Handled = true;

        if (IsModifierKey(key))
        {
            HotkeyBox.Text = "Press the final key…";
            return;
        }

        HotkeyModifiers modifiers = MapModifiers(Keyboard.Modifiers);
        if (modifiers == HotkeyModifiers.None)
        {
            HotkeyBox.Text = "Add Ctrl, Alt, Shift or Win";
            return;
        }

        int virtualKey = KeyInterop.VirtualKeyFromKey(key);
        if (virtualKey is <= 0 or >= 0x100)
        {
            return;
        }

        _hotkey = new HotkeyConfig(modifiers, virtualKey);
        HotkeyBox.Text = HotkeyText.Describe(_hotkey);
    }

    private void OnSaveClick(object sender, RoutedEventArgs e)
    {
        AppearanceEditor.CommitPendingEdits();

        if (!AppearanceEditor.Validate(out string appearanceError))
        {
            MessageBox.Show(
                this,
                appearanceError,
                "GamepadOverlay",
                MessageBoxButton.OK,
                MessageBoxImage.Information);
            return;
        }

        if (!int.TryParse(
                PositionXBox.Text,
                NumberStyles.Integer,
                CultureInfo.InvariantCulture,
                out int positionX) ||
            !int.TryParse(
                PositionYBox.Text,
                NumberStyles.Integer,
                CultureInfo.InvariantCulture,
                out int positionY))
        {
            MessageBox.Show(
                this,
                "Position X and Y must be whole numbers (negative values are allowed for monitors left of or above the primary screen).",
                "GamepadOverlay",
                MessageBoxButton.OK,
                MessageBoxImage.Information);
            PositionXBox.Focus();
            return;
        }

        if (!_hotkey.IsValid)
        {
            MessageBox.Show(
                this,
                "Choose a hotkey with at least one of Ctrl, Alt, Shift or Win.",
                "GamepadOverlay",
                MessageBoxButton.OK,
                MessageBoxImage.Information);
            HotkeyBox.Focus();
            return;
        }

        _working.DeadzonePercent = (int)Math.Round(DeadzoneSlider.Value);
        _working.ClickThrough = ClickThroughCheck.IsChecked == true;
        _working.ControllerIndex = ControllerCombo.SelectedIndex - 1;
        _working.Hotkey = _hotkey;
        _working.PositionX = positionX;
        _working.PositionY = positionY;
        _working.HasPosition = true;
        _working.Telemetry.CollectionEnabled = TelemetryCollectionCheck.IsChecked == true;
        _working.Telemetry.HistorySeconds = Math.Round(TelemetryHistorySlider.Value);
        _working.Telemetry.SampleIntervalMilliseconds = Math.Round(TelemetrySampleSlider.Value);
        _working.Telemetry.AutoSaveSessions = TelemetryAutoSaveCheck.IsChecked == true;
        _working.Normalize();

        string? error = SaveRequested?.Invoke(_working);
        if (error is not null)
        {
            MessageBox.Show(
                this,
                error,
                "GamepadOverlay",
                MessageBoxButton.OK,
                MessageBoxImage.Warning);
            return;
        }

        DialogResult = true;
    }

    private static bool IsModifierKey(Key key) => key is
        Key.LeftCtrl or Key.RightCtrl or
        Key.LeftShift or Key.RightShift or
        Key.LeftAlt or Key.RightAlt or
        Key.LWin or Key.RWin;

    private static HotkeyModifiers MapModifiers(ModifierKeys modifiers)
    {
        HotkeyModifiers result = HotkeyModifiers.None;

        if (modifiers.HasFlag(ModifierKeys.Control))
        {
            result |= HotkeyModifiers.Control;
        }

        if (modifiers.HasFlag(ModifierKeys.Alt))
        {
            result |= HotkeyModifiers.Alt;
        }

        if (modifiers.HasFlag(ModifierKeys.Shift))
        {
            result |= HotkeyModifiers.Shift;
        }

        if (modifiers.HasFlag(ModifierKeys.Windows))
        {
            result |= HotkeyModifiers.Win;
        }

        return result;
    }
}
