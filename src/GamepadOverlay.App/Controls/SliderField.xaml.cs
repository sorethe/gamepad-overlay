using System.Globalization;
using System.Windows;

namespace GamepadOverlay.App.Controls;

public partial class SliderField : System.Windows.Controls.UserControl
{
    public static readonly DependencyProperty HeaderProperty = DependencyProperty.Register(
        nameof(Header),
        typeof(string),
        typeof(SliderField),
        new PropertyMetadata(string.Empty));

    public static readonly DependencyProperty MinimumProperty = DependencyProperty.Register(
        nameof(Minimum),
        typeof(double),
        typeof(SliderField),
        new PropertyMetadata(0.0));

    public static readonly DependencyProperty MaximumProperty = DependencyProperty.Register(
        nameof(Maximum),
        typeof(double),
        typeof(SliderField),
        new PropertyMetadata(1.0));

    public static readonly DependencyProperty ValueProperty = DependencyProperty.Register(
        nameof(Value),
        typeof(double),
        typeof(SliderField),
        new FrameworkPropertyMetadata(
            0.0,
            FrameworkPropertyMetadataOptions.BindsTwoWayByDefault,
            OnValueChanged));

    public static readonly DependencyProperty DecimalsProperty = DependencyProperty.Register(
        nameof(Decimals),
        typeof(int),
        typeof(SliderField),
        new PropertyMetadata(0, OnFormatChanged));

    public static readonly DependencyProperty ValueSuffixProperty = DependencyProperty.Register(
        nameof(ValueSuffix),
        typeof(string),
        typeof(SliderField),
        new PropertyMetadata(string.Empty, OnFormatChanged));

    public SliderField()
    {
        InitializeComponent();
        UpdateValueText();
    }

    public event EventHandler? ValueChanged;

    public string Header
    {
        get => (string)GetValue(HeaderProperty);
        set => SetValue(HeaderProperty, value);
    }

    public double Minimum
    {
        get => (double)GetValue(MinimumProperty);
        set => SetValue(MinimumProperty, value);
    }

    public double Maximum
    {
        get => (double)GetValue(MaximumProperty);
        set => SetValue(MaximumProperty, value);
    }

    public double Value
    {
        get => (double)GetValue(ValueProperty);
        set => SetValue(ValueProperty, value);
    }

    public int Decimals
    {
        get => (int)GetValue(DecimalsProperty);
        set => SetValue(DecimalsProperty, value);
    }

    public string ValueSuffix
    {
        get => (string)GetValue(ValueSuffixProperty);
        set => SetValue(ValueSuffixProperty, value);
    }

    private static void OnValueChanged(
        DependencyObject dependencyObject,
        DependencyPropertyChangedEventArgs eventArgs)
    {
        var field = (SliderField)dependencyObject;
        if (field.ValueText is null)
        {
            return;
        }

        field.UpdateValueText();
        field.ValueChanged?.Invoke(field, EventArgs.Empty);
    }

    private static void OnFormatChanged(
        DependencyObject dependencyObject,
        DependencyPropertyChangedEventArgs eventArgs)
    {
        var field = (SliderField)dependencyObject;
        if (field.ValueText is not null)
        {
            field.UpdateValueText();
        }
    }

    private void UpdateValueText()
    {
        int decimals = Math.Clamp(Decimals, 0, 4);
        ValueText.Text =
            Value.ToString("F" + decimals.ToString(CultureInfo.InvariantCulture), CultureInfo.InvariantCulture) +
            ValueSuffix;
    }
}
