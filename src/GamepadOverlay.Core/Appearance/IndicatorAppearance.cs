using System.Text.Json.Serialization;

namespace GamepadOverlay.Core.Appearance;

/// <summary>
/// Appearance of one indicator. Each indicator owns an independent instance.
/// These values only change how the indicator looks: throttle and brake always
/// fill from the bottom to the top, and steering is always centered at 0%, no
/// matter which style or colors are selected.
/// <para>
/// <see cref="Width"/> and <see cref="Height"/> are the indicator's bounds in
/// device-independent pixels. The throttle/brake bars use <see cref="Width"/>
/// as the bar thickness and <see cref="Height"/> as the track length; the
/// steering gauge uses <see cref="Width"/> as the track length and
/// <see cref="Height"/> as its thickness. <see cref="Thickness"/> is the
/// stroke width for the line/segmented/rounded-progress styles.
/// </para>
/// </summary>
public sealed class IndicatorAppearance
{
    public const double MinWidth = 0.0;
    public const double MaxWidth = 480.0;
    public const double MinHeight = 0.0;
    public const double MaxHeight = 480.0;
    public const double MinThickness = 0.0;
    public const double MaxThickness = 64.0;
    public const double MinCornerRadius = 0.0;
    public const double MaxCornerRadius = 64.0;
    public const double MinBorderThickness = 0.0;
    public const double MaxBorderThickness = 8.0;
    public const double MinFontSize = 8.0;
    public const double MaxFontSize = 48.0;
    public const double MinTextSpacing = 0.0;
    public const double MaxTextSpacing = 48.0;
    public const double MinBackgroundOpacity = 0.0;
    public const double MaxBackgroundOpacity = 1.0;
    public const int MaxLabelLength = 32;

    private const double FallbackWidth = 26.0;
    private const double FallbackHeight = 84.0;
    private const double FallbackFontSize = 13.0;

    public RgbaColor FillColor { get; set; } = RgbaColor.Parse("#FF4ADE80");

    /// <summary>Use <see cref="OverlayAppearance.FillColor"/> instead of <see cref="FillColor"/>.</summary>
    public bool UseGlobalFill { get; set; }

    /// <summary>Second color for <see cref="IndicatorStyle.Gradient"/>.</summary>
    public RgbaColor FillGradientEndColor { get; set; } = RgbaColor.Parse("#FF22C55E");

    public RgbaColor BackgroundColor { get; set; } = RgbaColor.Parse("#24FFFFFF");

    /// <summary>Use the global indicator track color instead of <see cref="BackgroundColor"/>.</summary>
    public bool UseGlobalBackground { get; set; }

    /// <summary>Additional alpha multiplier (0–1) applied to <see cref="BackgroundColor"/>.</summary>
    public double BackgroundOpacity { get; set; } = 1.0;

    public double Width { get; set; } = FallbackWidth;

    public double Height { get; set; } = FallbackHeight;

    /// <summary>
    /// Stroke width for <see cref="IndicatorStyle.Line"/>, nominal segment size
    /// for <see cref="IndicatorStyle.Segmented"/>, and leading-knob size for
    /// <see cref="IndicatorStyle.RoundedProgress"/>. The steering gauge also uses
    /// it as the visible track band height. Solid and gradient fills span the
    /// full indicator bounds, so thickness does not shrink them.
    /// </summary>
    public double Thickness { get; set; } = 6.0;

    public double CornerRadius { get; set; } = 9.0;

    public RgbaColor BorderColor { get; set; } = RgbaColor.Parse("#20FFFFFF");

    /// <summary>Use <see cref="OverlayAppearance.BorderColor"/> instead of <see cref="BorderColor"/>.</summary>
    public bool UseGlobalBorder { get; set; }

    public double BorderThickness { get; set; } = 1.0;

    public IndicatorStyle Style { get; set; } = IndicatorStyle.Solid;

    public RgbaColor TextColor { get; set; } = RgbaColor.Parse("#F2FFFFFF");

    /// <summary>Use <see cref="OverlayAppearance.PrimaryTextColor"/> instead of <see cref="TextColor"/>.</summary>
    public bool UseGlobalText { get; set; }

    /// <summary>Use <see cref="OverlayAppearance.SecondaryTextColor"/> instead of <see cref="LabelColor"/>.</summary>
    public bool UseGlobalLabel { get; set; }

    /// <summary>Color used for the indicator's label; alpha 0 means fully transparent.</summary>
    public RgbaColor LabelColor { get; set; } = RgbaColor.White;

    public double FontSize { get; set; } = FallbackFontSize;

    public FontWeightOption FontWeight { get; set; } = FontWeightOption.SemiBold;

    public bool ShowLabel { get; set; } = true;

    public bool ShowPercent { get; set; } = true;

    /// <summary>User-renamable label, for example "Throttle" instead of "LT".</summary>
    public string Label { get; set; } = string.Empty;

    /// <summary>
    /// Spacing in DIPs around the indicator graphic: between the label and the
    /// gauge, and between the gauge and the value text.
    /// </summary>
    public double TextSpacing { get; set; } = 4.0;

    public bool Visible { get; set; } = true;

    public TextAlign TextAlign { get; set; } = TextAlign.Center;

    /// <summary>Background color after applying <see cref="BackgroundOpacity"/>.</summary>
    [JsonIgnore]
    public RgbaColor EffectiveBackgroundColor => BackgroundColor.ScaleAlpha(BackgroundOpacity);

    public static IndicatorAppearance CreateDefault(IndicatorKind kind) => kind switch
    {
        IndicatorKind.Throttle => new IndicatorAppearance
        {
            FillColor = RgbaColor.Parse("#FF4ADE80"),
            FillGradientEndColor = RgbaColor.Parse("#FF22C55E"),
            BackgroundColor = RgbaColor.Parse("#24FFFFFF"),
            BorderColor = RgbaColor.Parse("#20FFFFFF"),
            LabelColor = RgbaColor.Parse("#FF4ADE80"),
            Width = 26.0,
            Height = 84.0,
            Thickness = 6.0,
            CornerRadius = 9.0,
            FontSize = 13.0,
            Label = "LT",
        },
        IndicatorKind.Brake => new IndicatorAppearance
        {
            FillColor = RgbaColor.Parse("#FFFBBF24"),
            FillGradientEndColor = RgbaColor.Parse("#FFF59E0B"),
            BackgroundColor = RgbaColor.Parse("#24FFFFFF"),
            BorderColor = RgbaColor.Parse("#20FFFFFF"),
            LabelColor = RgbaColor.Parse("#FFFBBF24"),
            Width = 26.0,
            Height = 84.0,
            Thickness = 6.0,
            CornerRadius = 9.0,
            FontSize = 13.0,
            Label = "RT",
        },
        IndicatorKind.Steering => new IndicatorAppearance
        {
            FillColor = RgbaColor.Parse("#FF60A5FA"),
            FillGradientEndColor = RgbaColor.Parse("#FF3B82F6"),
            BackgroundColor = RgbaColor.Parse("#24FFFFFF"),
            BorderColor = RgbaColor.Parse("#20FFFFFF"),
            LabelColor = RgbaColor.Parse("#FF60A5FA"),
            Width = 210.0,
            Height = 22.0,
            Thickness = 10.0,
            CornerRadius = 5.0,
            FontSize = 12.5,
            ShowLabel = false,
            Label = "Steering",
        },
        _ => new IndicatorAppearance(),
    };

    public void Normalize()
    {
        BackgroundOpacity = Clamp(BackgroundOpacity, MinBackgroundOpacity, MaxBackgroundOpacity, 1.0);
        Width = Clamp(Width, MinWidth, MaxWidth, FallbackWidth);
        Height = Clamp(Height, MinHeight, MaxHeight, FallbackHeight);
        Thickness = Clamp(Thickness, MinThickness, MaxThickness, 0.0);
        CornerRadius = Clamp(CornerRadius, MinCornerRadius, MaxCornerRadius, 0.0);
        BorderThickness = Clamp(BorderThickness, MinBorderThickness, MaxBorderThickness, 0.0);
        FontSize = Clamp(FontSize, MinFontSize, MaxFontSize, FallbackFontSize);
        TextSpacing = Clamp(TextSpacing, MinTextSpacing, MaxTextSpacing, 0.0);

        if (!Enum.IsDefined(Style))
        {
            Style = IndicatorStyle.Solid;
        }

        if (!Enum.IsDefined(FontWeight))
        {
            FontWeight = FontWeightOption.Normal;
        }

        if (!Enum.IsDefined(TextAlign))
        {
            TextAlign = TextAlign.Center;
        }

        Label = NormalizeLabel(Label);
    }

    public IndicatorAppearance Clone() => (IndicatorAppearance)MemberwiseClone();

    private static string NormalizeLabel(string? label)
    {
        if (string.IsNullOrWhiteSpace(label))
        {
            return string.Empty;
        }

        string trimmed = label.Trim();
        return trimmed.Length <= MaxLabelLength ? trimmed : trimmed[..MaxLabelLength];
    }

    private static double Clamp(double value, double min, double max, double fallback)
    {
        if (!double.IsFinite(value))
        {
            return fallback;
        }

        return Math.Clamp(value, min, max);
    }
}
