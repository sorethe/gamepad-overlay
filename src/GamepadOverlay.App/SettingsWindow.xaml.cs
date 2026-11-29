using System.Globalization;
using System.Windows;
using System.Windows.Input;
using GamepadOverlay.Core;
using GamepadOverlay.Core.Appearance;

namespace GamepadOverlay.App;

public partial class SettingsWindow : Window
{
    private readonly AppSettings _working;
    private HotkeyConfig _hotkey;
    private bool _loading = true;

    public SettingsWindow(AppSettings current)
    {
        InitializeComponent();

        MaxHeight = Math.Max(320.0, SystemParameters.WorkArea.Height - 80.0);

        _working = current.Clone();
        _working.Normalize();
        _hotkey = _working.Hotkey;

        OpacitySlider.Value = _working.Opacity * 100.0;
        WidthSlider.Value = _working.OverlayWidth;
        HeightSlider.Value = _working.OverlayHeight;
        DeadzoneSlider.Value = _working.DeadzonePercent;
        ClickThroughCheck.IsChecked = _working.ClickThrough;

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

        _loading = false;
        UpdateValueLabels();
    }

    /// <summary>
    /// Returns null when the settings were applied, or a user-facing error
    /// message. The window stays open on error.
    /// </summary>
    public event Func<AppSettings, string?>? SaveRequested;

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
        OpacityValueText.Text = $"{OpacitySlider.Value:0}%";
        WidthValueText.Text = $"{WidthSlider.Value:0} px";
        HeightValueText.Text = $"{HeightSlider.Value:0} px";
        DeadzoneValueText.Text = $"{DeadzoneSlider.Value:0}%";
    }

    private void OnCenterClick(object sender, RoutedEventArgs e)
    {
        Rect workArea = SystemParameters.WorkArea;
        OverlayAppearance appearance = _working.Appearance.Current.Clone();
        appearance.Width = WidthSlider.Value;
        appearance.Height = HeightSlider.Value;
        OverlayWindowMetrics metrics = OverlayLayout.Resolve(appearance).Window;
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

        _working.Opacity = OpacitySlider.Value / 100.0;
        _working.OverlayWidth = WidthSlider.Value;
        _working.OverlayHeight = HeightSlider.Value;
        _working.DeadzonePercent = (int)Math.Round(DeadzoneSlider.Value);
        _working.ClickThrough = ClickThroughCheck.IsChecked == true;
        _working.ControllerIndex = ControllerCombo.SelectedIndex - 1;
        _working.Hotkey = _hotkey;
        _working.PositionX = positionX;
        _working.PositionY = positionY;
        _working.HasPosition = true;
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
