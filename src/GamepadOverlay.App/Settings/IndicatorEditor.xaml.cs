using System.Windows;
using System.Windows.Controls;
using GamepadOverlay.App.Controls;
using GamepadOverlay.Core.Appearance;

namespace GamepadOverlay.App.Settings;

public partial class IndicatorEditor : UserControl
{
    private IndicatorAppearance? _indicator;
    private bool _loading = true;

    private RgbaColor _lastFillColor;
    private RgbaColor _lastBackgroundColor;
    private RgbaColor _lastBorderColor;
    private RgbaColor _lastTextColor;

    public IndicatorEditor()
    {
        InitializeComponent();

        StyleCombo.ItemsSource = Enum.GetValues<IndicatorStyle>();
        FontWeightCombo.ItemsSource = Enum.GetValues<FontWeightOption>();
        TextAlignCombo.ItemsSource = Enum.GetValues<TextAlign>();

        BindCheck(VisibleCheck, static (indicator, value) => indicator.Visible = value);
        BindCheck(ShowLabelCheck, static (indicator, value) => indicator.ShowLabel = value);
        BindCheck(ShowPercentCheck, static (indicator, value) => indicator.ShowPercent = value);

        LabelBox.TextChanged += OnLabelChanged;

        FillColorField.ValueChanged += OnFillColorChanged;
        BackgroundColorField.ValueChanged += OnBackgroundColorChanged;
        BorderColorField.ValueChanged += OnBorderColorChanged;
        TextColorField.ValueChanged += OnTextColorChanged;
        GradientEndColorField.ValueChanged += OnGradientEndColorChanged;

        UseGlobalFillCheck.Checked += OnUseGlobalFillChanged;
        UseGlobalFillCheck.Unchecked += OnUseGlobalFillChanged;
        UseGlobalBackgroundCheck.Checked += OnUseGlobalBackgroundChanged;
        UseGlobalBackgroundCheck.Unchecked += OnUseGlobalBackgroundChanged;
        UseGlobalBorderCheck.Checked += OnUseGlobalBorderChanged;
        UseGlobalBorderCheck.Unchecked += OnUseGlobalBorderChanged;
        UseGlobalTextCheck.Checked += OnUseGlobalTextChanged;
        UseGlobalTextCheck.Unchecked += OnUseGlobalTextChanged;

        BindSlider(BackgroundOpacityField, static (indicator, value) => indicator.BackgroundOpacity = value);
        BindSlider(BorderThicknessField, static (indicator, value) => indicator.BorderThickness = value);
        BindSlider(WidthField, static (indicator, value) => indicator.Width = value);
        BindSlider(HeightField, static (indicator, value) => indicator.Height = value);
        BindSlider(ThicknessField, static (indicator, value) => indicator.Thickness = value);
        BindSlider(CornerRadiusField, static (indicator, value) => indicator.CornerRadius = value);
        BindSlider(FontSizeField, static (indicator, value) => indicator.FontSize = value);
        BindSlider(TextSpacingField, static (indicator, value) => indicator.TextSpacing = value);

        BindCombo<IndicatorStyle>(StyleCombo, static (indicator, value) => indicator.Style = value);
        BindCombo<FontWeightOption>(FontWeightCombo, static (indicator, value) => indicator.FontWeight = value);
        BindCombo<TextAlign>(TextAlignCombo, static (indicator, value) => indicator.TextAlign = value);
    }

    public event EventHandler? IndicatorChanged;

    public void SetIndicator(IndicatorKind kind, IndicatorAppearance indicator)
    {
        _indicator = indicator;
        TitleText.Text = kind switch
        {
            IndicatorKind.Throttle => "Throttle (LT)",
            IndicatorKind.Brake => "Brake (RT)",
            _ => "Steering",
        };
        Reload();
    }

    public void SetVisibleSilently(bool visible)
    {
        if (_indicator is null)
        {
            return;
        }

        _indicator.Visible = visible;
        bool loading = _loading;
        _loading = true;
        try
        {
            VisibleCheck.IsChecked = visible;
        }
        finally
        {
            _loading = loading;
        }
    }

    private void Reload()
    {
        if (_indicator is null)
        {
            return;
        }

        _loading = true;
        try
        {
            VisibleCheck.IsChecked = _indicator.Visible;
            LabelBox.Text = _indicator.Label;
            ShowLabelCheck.IsChecked = _indicator.ShowLabel;
            ShowPercentCheck.IsChecked = _indicator.ShowPercent;

            FillColorField.Value = _indicator.FillColor;
            GradientEndColorField.Value = _indicator.FillGradientEndColor;
            BackgroundColorField.Value = _indicator.BackgroundColor;
            BorderColorField.Value = _indicator.BorderColor;
            TextColorField.Value = _indicator.TextColor;

            _lastFillColor = _indicator.FillColor;
            _lastBackgroundColor = _indicator.BackgroundColor;
            _lastBorderColor = _indicator.BorderColor;
            _lastTextColor = _indicator.TextColor;

            UseGlobalFillCheck.IsChecked = _indicator.FillColor.A == 0;
            FillColorField.IsEnabled = _indicator.FillColor.A != 0;
            UseGlobalBackgroundCheck.IsChecked = _indicator.BackgroundColor.A == 0;
            BackgroundColorField.IsEnabled = _indicator.BackgroundColor.A != 0;
            UseGlobalBorderCheck.IsChecked = _indicator.BorderColor.A == 0;
            BorderColorField.IsEnabled = _indicator.BorderColor.A != 0;
            UseGlobalTextCheck.IsChecked = _indicator.TextColor.A == 0;
            TextColorField.IsEnabled = _indicator.TextColor.A != 0;

            BackgroundOpacityField.Value = _indicator.BackgroundOpacity;
            BorderThicknessField.Value = _indicator.BorderThickness;
            WidthField.Value = _indicator.Width;
            HeightField.Value = _indicator.Height;
            ThicknessField.Value = _indicator.Thickness;
            CornerRadiusField.Value = _indicator.CornerRadius;
            StyleCombo.SelectedItem = _indicator.Style;
            FontSizeField.Value = _indicator.FontSize;
            FontWeightCombo.SelectedItem = _indicator.FontWeight;
            TextAlignCombo.SelectedItem = _indicator.TextAlign;
            TextSpacingField.Value = _indicator.TextSpacing;
        }
        finally
        {
            _loading = false;
        }
    }

    private void BindSlider(
        SliderField field,
        Action<IndicatorAppearance, double> setter)
    {
        field.ValueChanged += (_, _) =>
        {
            if (_loading || _indicator is null)
            {
                return;
            }

            setter(_indicator, field.Value);
            IndicatorChanged?.Invoke(this, EventArgs.Empty);
        };
    }

    private void BindCombo<T>(ComboBox combo, Action<IndicatorAppearance, T> setter)
        where T : struct, Enum
    {
        combo.SelectionChanged += (_, _) =>
        {
            if (_loading || _indicator is null || combo.SelectedItem is not T value)
            {
                return;
            }

            setter(_indicator, value);
            IndicatorChanged?.Invoke(this, EventArgs.Empty);
        };
    }

    private void BindCheck(CheckBox check, Action<IndicatorAppearance, bool> setter)
    {
        check.Checked += (_, _) => ApplyCheck(check, setter);
        check.Unchecked += (_, _) => ApplyCheck(check, setter);
    }

    private void ApplyCheck(CheckBox check, Action<IndicatorAppearance, bool> setter)
    {
        if (_loading || _indicator is null)
        {
            return;
        }

        setter(_indicator, check.IsChecked == true);
        IndicatorChanged?.Invoke(this, EventArgs.Empty);
    }

    private void OnLabelChanged(object sender, TextChangedEventArgs e)
    {
        if (_loading || _indicator is null)
        {
            return;
        }

        _indicator.Label = LabelBox.Text;
        IndicatorChanged?.Invoke(this, EventArgs.Empty);
    }

    private void OnGradientEndColorChanged(object? sender, EventArgs e)
    {
        if (_loading || _indicator is null)
        {
            return;
        }

        _indicator.FillGradientEndColor = GradientEndColorField.Value;
        IndicatorChanged?.Invoke(this, EventArgs.Empty);
    }

    private void OnFillColorChanged(object? sender, EventArgs e)
    {
        if (_loading || _indicator is null)
        {
            return;
        }

        _indicator.FillColor = FillColorField.Value;
        if (_indicator.FillColor.A != 0)
        {
            _lastFillColor = _indicator.FillColor;
        }

        SyncUseGlobal(FillColorField, UseGlobalFillCheck, _indicator.FillColor.A == 0);
        IndicatorChanged?.Invoke(this, EventArgs.Empty);
    }

    private void OnBackgroundColorChanged(object? sender, EventArgs e)
    {
        if (_loading || _indicator is null)
        {
            return;
        }

        _indicator.BackgroundColor = BackgroundColorField.Value;
        if (_indicator.BackgroundColor.A != 0)
        {
            _lastBackgroundColor = _indicator.BackgroundColor;
        }

        SyncUseGlobal(BackgroundColorField, UseGlobalBackgroundCheck, _indicator.BackgroundColor.A == 0);
        IndicatorChanged?.Invoke(this, EventArgs.Empty);
    }

    private void OnBorderColorChanged(object? sender, EventArgs e)
    {
        if (_loading || _indicator is null)
        {
            return;
        }

        _indicator.BorderColor = BorderColorField.Value;
        if (_indicator.BorderColor.A != 0)
        {
            _lastBorderColor = _indicator.BorderColor;
        }

        SyncUseGlobal(BorderColorField, UseGlobalBorderCheck, _indicator.BorderColor.A == 0);
        IndicatorChanged?.Invoke(this, EventArgs.Empty);
    }

    private void OnTextColorChanged(object? sender, EventArgs e)
    {
        if (_loading || _indicator is null)
        {
            return;
        }

        _indicator.TextColor = TextColorField.Value;
        if (_indicator.TextColor.A != 0)
        {
            _lastTextColor = _indicator.TextColor;
        }

        SyncUseGlobal(TextColorField, UseGlobalTextCheck, _indicator.TextColor.A == 0);
        IndicatorChanged?.Invoke(this, EventArgs.Empty);
    }

    private void OnUseGlobalFillChanged(object sender, RoutedEventArgs e)
    {
        if (_loading || _indicator is null)
        {
            return;
        }

        if (UseGlobalFillCheck.IsChecked == true)
        {
            _lastFillColor = _indicator.FillColor;
            _indicator.FillColor = _indicator.FillColor.WithAlpha(0);
            SetColorField(FillColorField, _indicator.FillColor, enabled: false);
        }
        else
        {
            _indicator.FillColor = RestoreAlpha(_indicator.FillColor, _lastFillColor);
            SetColorField(FillColorField, _indicator.FillColor, enabled: true);
        }

        IndicatorChanged?.Invoke(this, EventArgs.Empty);
    }

    private void OnUseGlobalBackgroundChanged(object sender, RoutedEventArgs e)
    {
        if (_loading || _indicator is null)
        {
            return;
        }

        if (UseGlobalBackgroundCheck.IsChecked == true)
        {
            _lastBackgroundColor = _indicator.BackgroundColor;
            _indicator.BackgroundColor = _indicator.BackgroundColor.WithAlpha(0);
            SetColorField(BackgroundColorField, _indicator.BackgroundColor, enabled: false);
        }
        else
        {
            _indicator.BackgroundColor = RestoreAlpha(
                _indicator.BackgroundColor,
                _lastBackgroundColor);
            SetColorField(BackgroundColorField, _indicator.BackgroundColor, enabled: true);
        }

        IndicatorChanged?.Invoke(this, EventArgs.Empty);
    }

    private void OnUseGlobalBorderChanged(object sender, RoutedEventArgs e)
    {
        if (_loading || _indicator is null)
        {
            return;
        }

        if (UseGlobalBorderCheck.IsChecked == true)
        {
            _lastBorderColor = _indicator.BorderColor;
            _indicator.BorderColor = _indicator.BorderColor.WithAlpha(0);
            SetColorField(BorderColorField, _indicator.BorderColor, enabled: false);
        }
        else
        {
            _indicator.BorderColor = RestoreAlpha(_indicator.BorderColor, _lastBorderColor);
            SetColorField(BorderColorField, _indicator.BorderColor, enabled: true);
        }

        IndicatorChanged?.Invoke(this, EventArgs.Empty);
    }

    private void OnUseGlobalTextChanged(object sender, RoutedEventArgs e)
    {
        if (_loading || _indicator is null)
        {
            return;
        }

        if (UseGlobalTextCheck.IsChecked == true)
        {
            _lastTextColor = _indicator.TextColor;
            _indicator.TextColor = _indicator.TextColor.WithAlpha(0);
            SetColorField(TextColorField, _indicator.TextColor, enabled: false);
        }
        else
        {
            _indicator.TextColor = RestoreAlpha(_indicator.TextColor, _lastTextColor);
            SetColorField(TextColorField, _indicator.TextColor, enabled: true);
        }

        IndicatorChanged?.Invoke(this, EventArgs.Empty);
    }

    private void SyncUseGlobal(ColorField field, CheckBox check, bool transparent)
    {
        if ((check.IsChecked == true) == transparent)
        {
            return;
        }

        bool loading = _loading;
        _loading = true;
        try
        {
            check.IsChecked = transparent;
            field.IsEnabled = !transparent;
        }
        finally
        {
            _loading = loading;
        }
    }

    private void SetColorField(ColorField field, RgbaColor color, bool enabled)
    {
        bool loading = _loading;
        _loading = true;
        try
        {
            field.Value = color;
            field.IsEnabled = enabled;
        }
        finally
        {
            _loading = loading;
        }
    }

    private static RgbaColor RestoreAlpha(RgbaColor current, RgbaColor remembered) =>
        current.WithAlpha(remembered.A != 0 ? remembered.A : (byte)255);
}
