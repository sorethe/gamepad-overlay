using System.Windows;
using System.Windows.Controls;
using GamepadOverlay.App.Controls;
using GamepadOverlay.Core.Appearance;

namespace GamepadOverlay.App.Settings;

public partial class IndicatorEditor : UserControl
{
    private IndicatorAppearance? _indicator;
    private bool _loading = true;
    private RgbaColor _lastLabelColor = RgbaColor.White;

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
        LabelColorField.ValueChanged += OnLabelColorChanged;
        MatchFillCheck.Checked += OnMatchFillChanged;
        MatchFillCheck.Unchecked += OnMatchFillChanged;

        BindUseGlobal(UseGlobalFillCheck, FillColorField, static (indicator, value) => indicator.UseGlobalFill = value);
        BindUseGlobal(UseGlobalBackgroundCheck, BackgroundColorField, static (indicator, value) => indicator.UseGlobalBackground = value);
        BindUseGlobal(UseGlobalBorderCheck, BorderColorField, static (indicator, value) => indicator.UseGlobalBorder = value);
        BindUseGlobal(UseGlobalTextCheck, TextColorField, static (indicator, value) => indicator.UseGlobalText = value);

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

    /// <summary>Returns false while any color text box contains unparsable text.</summary>
    public bool Validate(out string error)
    {
        if (FillColorField.HasError ||
            GradientEndColorField.HasError ||
            BackgroundColorField.HasError ||
            BorderColorField.HasError ||
            TextColorField.HasError ||
            LabelColorField.HasError)
        {
            string title = string.IsNullOrWhiteSpace(TitleText.Text) ? "indicator" : TitleText.Text;
            error = $"Fix the highlighted color value(s) in the {title} editor.";
            return false;
        }

        error = string.Empty;
        return true;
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
            LabelColorField.Value = _indicator.LabelColor;

            UseGlobalFillCheck.IsChecked = _indicator.UseGlobalFill;
            FillColorField.IsEnabled = !_indicator.UseGlobalFill;
            UseGlobalBackgroundCheck.IsChecked = _indicator.UseGlobalBackground;
            BackgroundColorField.IsEnabled = !_indicator.UseGlobalBackground;
            UseGlobalBorderCheck.IsChecked = _indicator.UseGlobalBorder;
            BorderColorField.IsEnabled = !_indicator.UseGlobalBorder;
            UseGlobalTextCheck.IsChecked = _indicator.UseGlobalText;
            TextColorField.IsEnabled = !_indicator.UseGlobalText;

            bool matchFill = _indicator.LabelColor.A == 0;
            MatchFillCheck.IsChecked = matchFill;
            LabelColorField.IsEnabled = !matchFill;
            _lastLabelColor = matchFill
                ? _indicator.FillColor.WithAlpha(255)
                : _indicator.LabelColor;

            FillColorField.ResetValidation();
            GradientEndColorField.ResetValidation();
            BackgroundColorField.ResetValidation();
            BorderColorField.ResetValidation();
            TextColorField.ResetValidation();
            LabelColorField.ResetValidation();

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
        IndicatorChanged?.Invoke(this, EventArgs.Empty);
    }

    private void OnBackgroundColorChanged(object? sender, EventArgs e)
    {
        if (_loading || _indicator is null)
        {
            return;
        }

        _indicator.BackgroundColor = BackgroundColorField.Value;
        IndicatorChanged?.Invoke(this, EventArgs.Empty);
    }

    private void OnBorderColorChanged(object? sender, EventArgs e)
    {
        if (_loading || _indicator is null)
        {
            return;
        }

        _indicator.BorderColor = BorderColorField.Value;
        IndicatorChanged?.Invoke(this, EventArgs.Empty);
    }

    private void OnTextColorChanged(object? sender, EventArgs e)
    {
        if (_loading || _indicator is null)
        {
            return;
        }

        _indicator.TextColor = TextColorField.Value;
        IndicatorChanged?.Invoke(this, EventArgs.Empty);
    }

    private void OnLabelColorChanged(object? sender, EventArgs e)
    {
        if (_loading || _indicator is null)
        {
            return;
        }

        _indicator.LabelColor = LabelColorField.Value;
        bool matchFill = _indicator.LabelColor.A == 0;
        if (!matchFill)
        {
            _lastLabelColor = _indicator.LabelColor;
        }

        SyncMatchFill(matchFill);
        IndicatorChanged?.Invoke(this, EventArgs.Empty);
    }

    private void OnMatchFillChanged(object sender, RoutedEventArgs e)
    {
        if (_loading || _indicator is null)
        {
            return;
        }

        bool matchFill = MatchFillCheck.IsChecked == true;
        if (matchFill)
        {
            if (_indicator.LabelColor.A != 0)
            {
                _lastLabelColor = _indicator.LabelColor;
            }

            _indicator.LabelColor = _indicator.LabelColor.WithAlpha(0);
            SetColorField(LabelColorField, _indicator.LabelColor, enabled: false);
            LabelColorField.ResetValidation();
        }
        else
        {
            RgbaColor restore = _lastLabelColor.A != 0
                ? _lastLabelColor
                : _indicator.FillColor.WithAlpha(255);
            _indicator.LabelColor = restore;
            SetColorField(LabelColorField, restore, enabled: true);
            LabelColorField.ResetValidation();
        }

        IndicatorChanged?.Invoke(this, EventArgs.Empty);
    }

    private void BindUseGlobal(
        CheckBox check,
        ColorField field,
        Action<IndicatorAppearance, bool> setter)
    {
        check.Checked += (_, _) => ApplyUseGlobal(check, field, setter);
        check.Unchecked += (_, _) => ApplyUseGlobal(check, field, setter);
    }

    private void ApplyUseGlobal(
        CheckBox check,
        ColorField field,
        Action<IndicatorAppearance, bool> setter)
    {
        if (_loading || _indicator is null)
        {
            return;
        }

        bool useGlobal = check.IsChecked == true;
        setter(_indicator, useGlobal);
        field.IsEnabled = !useGlobal;
        if (useGlobal)
        {
            field.ResetValidation();
        }

        IndicatorChanged?.Invoke(this, EventArgs.Empty);
    }

    private void SyncMatchFill(bool matchFill)
    {
        if ((MatchFillCheck.IsChecked == true) == matchFill)
        {
            return;
        }

        bool loading = _loading;
        _loading = true;
        try
        {
            MatchFillCheck.IsChecked = matchFill;
            LabelColorField.IsEnabled = !matchFill;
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
}
