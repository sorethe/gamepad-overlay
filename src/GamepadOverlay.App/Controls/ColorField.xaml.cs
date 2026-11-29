using System.Windows;
using System.Windows.Input;
using System.Windows.Media;
using GamepadOverlay.Core.Appearance;

namespace GamepadOverlay.App.Controls;

public partial class ColorField : System.Windows.Controls.UserControl
{
    private static readonly Brush NormalBorderBrush = CreateFrozenBrush("#FFCBD5E1");
    private static readonly Brush ErrorBorderBrush = CreateFrozenBrush("#FFDC2626");

    private bool _updatingText;

    public static readonly DependencyProperty HeaderProperty = DependencyProperty.Register(
        nameof(Header),
        typeof(string),
        typeof(ColorField),
        new PropertyMetadata(string.Empty));

    public static readonly DependencyProperty ValueProperty = DependencyProperty.Register(
        nameof(Value),
        typeof(RgbaColor),
        typeof(ColorField),
        new FrameworkPropertyMetadata(
            RgbaColor.Parse("#FFFFFFFF"),
            FrameworkPropertyMetadataOptions.BindsTwoWayByDefault,
            OnValueChanged));

    public ColorField()
    {
        InitializeComponent();
        UpdateVisuals();
        SetHexText(Value.ToString());
    }

    public event EventHandler? ValueChanged;

    /// <summary>True while the typed text is not a valid color.</summary>
    public bool HasError { get; private set; }

    /// <summary>Clears an error and restores the text from <see cref="Value"/>.</summary>
    public void ResetValidation()
    {
        SetError(false);
        SetHexText(Value.ToString());
    }

    public string Header
    {
        get => (string)GetValue(HeaderProperty);
        set => SetValue(HeaderProperty, value);
    }

    public RgbaColor Value
    {
        get => (RgbaColor)GetValue(ValueProperty);
        set => SetValue(ValueProperty, value);
    }

    private static void OnValueChanged(
        DependencyObject dependencyObject,
        DependencyPropertyChangedEventArgs eventArgs)
    {
        var field = (ColorField)dependencyObject;
        if (field.HexBox is null || field.Swatch is null)
        {
            return;
        }

        field.SetError(false);
        field.UpdateVisuals();

        if (!field.HexBox.IsKeyboardFocused)
        {
            field.SetHexText(field.Value.ToString());
        }

        field.ValueChanged?.Invoke(field, EventArgs.Empty);
    }

    private void UpdateVisuals()
    {
        Swatch.Background = AppearanceVisuals.CreateBrush(Value);
    }

    private void SetHexText(string text)
    {
        _updatingText = true;
        try
        {
            HexBox.Text = text;
        }
        finally
        {
            _updatingText = false;
        }
    }

    private void SetError(bool hasError)
    {
        HasError = hasError;
        ErrorText.Visibility = hasError ? Visibility.Visible : Visibility.Collapsed;
        HexBox.BorderBrush = hasError ? ErrorBorderBrush : NormalBorderBrush;
    }

    private void OnHexTextChanged(object sender, System.Windows.Controls.TextChangedEventArgs e)
    {
        if (_updatingText)
        {
            return;
        }

        if (!RgbaColor.TryParse(HexBox.Text, out RgbaColor color))
        {
            SetError(true);
            return;
        }

        SetError(false);
        if (!color.Equals(Value))
        {
            Value = color;
        }
    }

    private void OnHexLostFocus(object sender, RoutedEventArgs e)
    {
        if (RgbaColor.TryParse(HexBox.Text, out _))
        {
            SetError(false);
            SetHexText(Value.ToString());
        }
        else
        {
            SetError(true);
        }
    }

    private void OnHexKeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key != Key.Enter)
        {
            return;
        }

        e.Handled = true;

        if (!RgbaColor.TryParse(HexBox.Text, out RgbaColor color))
        {
            SetError(true);
            return;
        }

        SetError(false);
        Value = color;
        SetHexText(Value.ToString());
        Keyboard.ClearFocus();
    }

    private void OnPickClick(object sender, RoutedEventArgs e)
    {
        using var dialog = new System.Windows.Forms.ColorDialog
        {
            FullOpen = true,
            Color = System.Drawing.Color.FromArgb(255, Value.R, Value.G, Value.B),
        };

        Window? owner = Window.GetWindow(this);
        bool wasTopmost = owner?.Topmost == true;
        try
        {
            if (owner is not null && wasTopmost)
            {
                owner.Topmost = false;
            }

            if (dialog.ShowDialog() != System.Windows.Forms.DialogResult.OK)
            {
                return;
            }

            Value = new RgbaColor(
                dialog.Color.R,
                dialog.Color.G,
                dialog.Color.B,
                Value.A);
        }
        finally
        {
            if (owner is not null && wasTopmost)
            {
                owner.Topmost = true;
                owner.Activate();
            }
        }
    }

    private static Brush CreateFrozenBrush(string hex)
    {
        var brush = new SolidColorBrush((Color)ColorConverter.ConvertFromString(hex));
        brush.Freeze();
        return brush;
    }
}
