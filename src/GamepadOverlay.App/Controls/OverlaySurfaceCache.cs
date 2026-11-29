using System.Globalization;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Effects;
using GamepadOverlay.Core.Appearance;

namespace GamepadOverlay.App.Controls;

/// <summary>
/// Brushes, pens, typefaces and effect derived from one appearance snapshot.
/// Value changes reuse this cache; only an appearance change rebuilds it.
/// </summary>
internal sealed class SurfaceCache
{
    private SurfaceCache(
        OverlayAppearance appearance,
        OverlayLayout layout,
        Typeface labelTypeface,
        Brush backgroundBrush,
        Pen? borderPen,
        Effect? shadowEffect,
        Brush primaryTextBrush,
        Brush disconnectedTextBrush,
        IReadOnlyDictionary<IndicatorKind, IndicatorVisual> indicators)
    {
        Appearance = appearance;
        Layout = layout;
        LabelTypeface = labelTypeface;
        LabelFontSize = Math.Max(
            OverlayAppearance.MinFontSize,
            appearance.FontSize * 0.77);
        BackgroundBrush = backgroundBrush;
        BorderPen = borderPen;
        ShadowEffect = shadowEffect;
        PrimaryTextBrush = primaryTextBrush;
        DisconnectedTextBrush = disconnectedTextBrush;
        Indicators = indicators;
    }

    public OverlayAppearance Appearance { get; }

    public OverlayLayout Layout { get; }

    public Typeface LabelTypeface { get; }

    public double LabelFontSize { get; }

    public Brush BackgroundBrush { get; }

    public Pen? BorderPen { get; }

    public Effect? ShadowEffect { get; }

    public Brush PrimaryTextBrush { get; }

    public Brush DisconnectedTextBrush { get; }

    public IReadOnlyDictionary<IndicatorKind, IndicatorVisual> Indicators { get; }

    public IndicatorVisual this[IndicatorKind kind] => Indicators[kind];

    public static SurfaceCache Create(OverlayAppearance source)
    {
        OverlayAppearance appearance = source.Clone();
        appearance.Normalize();

        FontFamily fontFamily = AppearanceVisuals.ResolveFontFamily(appearance.FontFamily);
        var labelTypeface = new Typeface(
            fontFamily,
            FontStyles.Normal,
            AppearanceVisuals.ToFontWeight(appearance.FontWeight),
            FontStretches.Normal);

        var indicators = new Dictionary<IndicatorKind, IndicatorVisual>(
            capacity: 3);
        foreach (IndicatorKind kind in Enum.GetValues<IndicatorKind>())
        {
            indicators[kind] = IndicatorVisual.Create(
                kind,
                appearance,
                fontFamily);
        }

        return new SurfaceCache(
            appearance,
            OverlayLayout.Resolve(appearance),
            labelTypeface,
            AppearanceVisuals.CreateBrush(appearance.EffectiveBackgroundColor),
            AppearanceVisuals.CreatePen(appearance.BorderColor, appearance.BorderThickness),
            AppearanceVisuals.CreateShadow(appearance),
            AppearanceVisuals.CreateBrush(
                appearance.PrimaryTextColor.ScaleAlpha(appearance.TextOpacity)),
            AppearanceVisuals.CreateBrush(
                appearance.DisconnectedTextColor.ScaleAlpha(appearance.TextOpacity)),
            indicators);
    }
}

/// <summary>Per-indicator brushes and cached text objects.</summary>
internal sealed class IndicatorVisual
{
    private IndicatorVisual(
        IndicatorAppearance appearance,
        Brush trackBrush,
        Pen? borderPen,
        Brush fillBrush,
        Brush? leftFillBrush,
        Brush? rightFillBrush,
        Brush labelBrush,
        Brush valueBrush,
        Typeface valueTypeface,
        Pen? centerPen,
        Pen? markerPen)
    {
        Appearance = appearance;
        TrackBrush = trackBrush;
        BorderPen = borderPen;
        FillBrush = fillBrush;
        LeftFillBrush = leftFillBrush;
        RightFillBrush = rightFillBrush;
        LabelBrush = labelBrush;
        ValueBrush = valueBrush;
        ValueTypeface = valueTypeface;
        CenterPen = centerPen;
        MarkerPen = markerPen;
    }

    public IndicatorAppearance Appearance { get; }

    public Brush TrackBrush { get; }

    public Pen? BorderPen { get; }

    /// <summary>Solid fill, or the bottom-to-top gradient for gradient style.</summary>
    public Brush FillBrush { get; }

    public Brush? LeftFillBrush { get; }

    public Brush? RightFillBrush { get; }

    public Brush LabelBrush { get; }

    public Brush ValueBrush { get; }

    public Typeface ValueTypeface { get; }

    public Pen? CenterPen { get; }

    public Pen? MarkerPen { get; }

    public CachedText LabelText { get; } = new();

    public CachedText ValueText { get; } = new();

    public static IndicatorVisual Create(
        IndicatorKind kind,
        OverlayAppearance appearance,
        FontFamily fontFamily)
    {
        IndicatorAppearance indicator = appearance.GetIndicator(kind);

        RgbaColor fill = indicator.FillColor.A > 0
            ? indicator.FillColor
            : appearance.FillColor;
        RgbaColor track = indicator.BackgroundColor.A > 0
            ? indicator.EffectiveBackgroundColor
            : appearance.IndicatorBackgroundColor;
        RgbaColor border = indicator.BorderColor.A > 0
            ? indicator.BorderColor
            : appearance.BorderColor;
        RgbaColor text = indicator.TextColor.A > 0
            ? indicator.TextColor
            : appearance.PrimaryTextColor;
        RgbaColor label = indicator.FillColor.A > 0
            ? indicator.FillColor
            : appearance.AccentColor;
        if (label.A == 0)
        {
            label = appearance.SecondaryTextColor;
        }

        Brush solidFill = AppearanceVisuals.CreateBrush(fill);
        Brush fillBrush = solidFill;
        Brush? leftFill = null;
        Brush? rightFill = null;

        if (indicator.Style == IndicatorStyle.Gradient)
        {
            fillBrush = AppearanceVisuals.CreateGradient(
                fill,
                indicator.FillGradientEndColor,
                new Point(0.5, 1.0),
                new Point(0.5, 0.0));
            leftFill = AppearanceVisuals.CreateGradient(
                fill,
                indicator.FillGradientEndColor,
                new Point(1.0, 0.5),
                new Point(0.0, 0.5));
            rightFill = AppearanceVisuals.CreateGradient(
                fill,
                indicator.FillGradientEndColor,
                new Point(0.0, 0.5),
                new Point(1.0, 0.5));
        }

        Pen? centerPen = AppearanceVisuals.CreatePen(
            appearance.PrimaryTextColor.ScaleAlpha(0.62 * appearance.TextOpacity),
            1.5);
        Pen? markerPen = AppearanceVisuals.CreatePen(
            appearance.PrimaryTextColor.ScaleAlpha(0.97 * appearance.TextOpacity),
            2.0);

        return new IndicatorVisual(
            indicator,
            AppearanceVisuals.CreateBrush(track),
            AppearanceVisuals.CreatePen(border, indicator.BorderThickness),
            fillBrush,
            leftFill,
            rightFill,
            AppearanceVisuals.CreateBrush(label.ScaleAlpha(0.9 * appearance.TextOpacity)),
            AppearanceVisuals.CreateBrush(text.ScaleAlpha(appearance.TextOpacity)),
            new Typeface(
                fontFamily,
                FontStyles.Normal,
                AppearanceVisuals.ToFontWeight(indicator.FontWeight),
                FontStretches.Normal),
            centerPen,
            markerPen);
    }
}

/// <summary>Caches one formatted string and reuses it while the text is unchanged.</summary>
internal sealed class CachedText
{
    private string? _text;
    private Typeface? _typeface;
    private double _fontSize;
    private Brush? _brush;
    private double _pixelsPerDip;

    public FormattedText? Formatted { get; private set; }

    public FormattedText Get(
        string text,
        Typeface typeface,
        double fontSize,
        Brush brush,
        double pixelsPerDip)
    {
        if (Formatted is not null &&
            string.Equals(_text, text, StringComparison.Ordinal) &&
            ReferenceEquals(_typeface, typeface) &&
            _fontSize == fontSize &&
            ReferenceEquals(_brush, brush) &&
            _pixelsPerDip == pixelsPerDip)
        {
            return Formatted;
        }

        _text = text;
        _typeface = typeface;
        _fontSize = fontSize;
        _brush = brush;
        _pixelsPerDip = pixelsPerDip;
        Formatted = new FormattedText(
            text,
            CultureInfo.CurrentUICulture,
            FlowDirection.LeftToRight,
            typeface,
            fontSize,
            brush,
            pixelsPerDip)
        {
            MaxLineCount = 1,
            Trimming = TextTrimming.CharacterEllipsis,
        };

        return Formatted;
    }
}

internal static class AppearanceVisuals
{
    public static Color ToColor(RgbaColor color) =>
        Color.FromArgb(color.A, color.R, color.G, color.B);

    public static SolidColorBrush CreateBrush(RgbaColor color)
    {
        var brush = new SolidColorBrush(ToColor(color));
        brush.Freeze();
        return brush;
    }

    public static Pen? CreatePen(RgbaColor color, double thickness)
    {
        if (thickness <= 0 || color.A == 0)
        {
            return null;
        }

        var pen = new Pen(CreateBrush(color), thickness);
        pen.Freeze();
        return pen;
    }

    public static LinearGradientBrush CreateGradient(
        RgbaColor start,
        RgbaColor end,
        Point startPoint,
        Point endPoint)
    {
        var brush = new LinearGradientBrush(
            ToColor(start),
            ToColor(end),
            startPoint,
            endPoint)
        {
            MappingMode = BrushMappingMode.RelativeToBoundingBox,
            SpreadMethod = GradientSpreadMethod.Pad,
        };
        brush.Freeze();
        return brush;
    }

    public static Effect? CreateShadow(OverlayAppearance appearance)
    {
        if (!appearance.ShadowEnabled ||
            appearance.ShadowColor.A == 0 ||
            appearance.ShadowOpacity <= 0)
        {
            return null;
        }

        double alpha = appearance.ShadowColor.A / 255.0;
        var effect = new DropShadowEffect
        {
            Color = ToColor(appearance.ShadowColor),
            Opacity = Math.Clamp(appearance.ShadowOpacity * alpha, 0.0, 1.0),
            BlurRadius = appearance.ShadowBlur,
            ShadowDepth = appearance.ShadowDepth,
            Direction = 315.0,
            RenderingBias = RenderingBias.Performance,
        };
        effect.Freeze();
        return effect;
    }

    public static FontFamily ResolveFontFamily(string? name)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            return new FontFamily("Segoe UI");
        }

        try
        {
            return new FontFamily(name.Trim());
        }
        catch (Exception exception) when (
            exception is ArgumentException or FormatException or NotSupportedException)
        {
            return new FontFamily("Segoe UI");
        }
    }

    public static FontWeight ToFontWeight(FontWeightOption option) => option switch
    {
        FontWeightOption.Light => FontWeights.Light,
        FontWeightOption.SemiBold => FontWeights.SemiBold,
        FontWeightOption.Bold => FontWeights.Bold,
        _ => FontWeights.Normal,
    };

    public static TextAlignment ToTextAlignment(TextAlign align) => align switch
    {
        TextAlign.Left => TextAlignment.Left,
        TextAlign.Right => TextAlignment.Right,
        _ => TextAlignment.Center,
    };
}
