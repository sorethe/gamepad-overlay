using System.Text.Json.Serialization;

namespace GamepadOverlay.Core.Appearance;

/// <summary>
/// Complete visual configuration of the overlay. This is the unit stored in a
/// profile. It contains only appearance data; functional settings such as
/// position, click-through, controller selection, deadzone and hotkeys stay in
/// <see cref="AppSettings"/> and are never changed by switching profiles.
/// <para>
/// <see cref="Width"/>, <see cref="Height"/>, <see cref="OverlayOpacity"/> and
/// <see cref="Scale"/> are the persisted home of the old top-level
/// <c>OverlayWidth</c>, <c>OverlayHeight</c> and <c>Opacity</c> settings.
/// <see cref="Width"/> and <see cref="Height"/> are the base window size in
/// DIPs; <see cref="Scale"/> multiplies them for the rendered window size.
/// <see cref="Throttle"/>, <see cref="Brake"/> and <see cref="Steering"/>
/// are independent so each indicator can be styled separately.
/// </para>
/// <para>
/// Global colors are optional defaults for an indicator. Each indicator has
/// explicit <c>UseGlobal…</c> flags for fill, track, border, value text and
/// label; selecting a global color never mutates the indicator's own color
/// value. <see cref="AccentColor"/> drives the steering center tick and value
/// marker, and <see cref="SecondaryTextColor"/> is the optional global label
/// color.
/// </para>
/// </summary>
public sealed class OverlayAppearance
{
    public const double MinWidth = 180.0;
    public const double MaxWidth = 480.0;
    public const double MinHeight = 140.0;
    public const double MaxHeight = 360.0;
    public const double MinOverlayOpacity = 0.2;
    public const double MaxOverlayOpacity = 1.0;
    public const double MinBackgroundOpacity = 0.0;
    public const double MaxBackgroundOpacity = 1.0;
    public const double MinTextOpacity = 0.0;
    public const double MaxTextOpacity = 1.0;
    public const double MinScale = 0.5;
    public const double MaxScale = 2.0;
    public const double MaxWindowWidth = MaxWidth * MaxScale;
    public const double MaxWindowHeight = MaxHeight * MaxScale;
    public const double MinPadding = 0.0;
    public const double MaxPadding = 64.0;
    public const double MinSpacing = 0.0;
    public const double MaxSpacing = 48.0;
    public const double MinCornerRadius = 0.0;
    public const double MaxCornerRadius = 64.0;
    public const double MinBorderThickness = 0.0;
    public const double MaxBorderThickness = 8.0;
    public const double MinShadowOpacity = 0.0;
    public const double MaxShadowOpacity = 1.0;
    public const double MinShadowBlur = 0.0;
    public const double MaxShadowBlur = 24.0;
    public const double MinShadowDepth = 0.0;
    public const double MaxShadowDepth = 12.0;
    public const double MinFontSize = 8.0;
    public const double MaxFontSize = 48.0;
    public const int MaxFontFamilyLength = 128;
    public const int MaxStatusTextLength = 32;

    private const string DefaultFontFamily = "Segoe UI";
    private const double DefaultBackgroundOpacity = 238.0 / 255.0;

    private IndicatorAppearance? _throttle = IndicatorAppearance.CreateDefault(IndicatorKind.Throttle);
    private IndicatorAppearance? _brake = IndicatorAppearance.CreateDefault(IndicatorKind.Brake);
    private IndicatorAppearance? _steering = IndicatorAppearance.CreateDefault(IndicatorKind.Steering);
    private List<IndicatorKind>? _indicatorOrder = CreateDefaultOrder();

    /// <summary>Base background color; combined with <see cref="BackgroundOpacity"/>.</summary>
    public RgbaColor BackgroundColor { get; set; } = RgbaColor.Parse("#FF0B0E14");

    /// <summary>Additional alpha multiplier (0–1) applied to <see cref="BackgroundColor"/>.</summary>
    public double BackgroundOpacity { get; set; } = DefaultBackgroundOpacity;

    /// <summary>Window transparency, same range the old <c>Opacity</c> setting used.</summary>
    public double OverlayOpacity { get; set; } = 0.85;

    /// <summary>Steering center tick and value marker color.</summary>
    public RgbaColor AccentColor { get; set; } = RgbaColor.Parse("#FF60A5FA");

    public RgbaColor PrimaryTextColor { get; set; } = RgbaColor.Parse("#F2FFFFFF");

    /// <summary>Global label color, used when an indicator opts into it.</summary>
    public RgbaColor SecondaryTextColor { get; set; } = RgbaColor.Parse("#B3FFFFFF");

    /// <summary>Default fill for a new indicator; per-indicator colors are authoritative.</summary>
    public RgbaColor FillColor { get; set; } = RgbaColor.Parse("#FF4ADE80");

    /// <summary>Default track color for a new indicator.</summary>
    public RgbaColor IndicatorBackgroundColor { get; set; } = RgbaColor.Parse("#24FFFFFF");

    public RgbaColor BorderColor { get; set; } = RgbaColor.Parse("#48FFFFFF");

    public double BorderThickness { get; set; } = 1.0;

    public double CornerRadius { get; set; } = 13.0;

    /// <summary>Uses a cheap WPF drop shadow only; intentionally no blur-heavy effects.</summary>
    public bool ShadowEnabled { get; set; }

    public RgbaColor ShadowColor { get; set; } = RgbaColor.Parse("#FF000000");

    public double ShadowOpacity { get; set; } = 0.35;

    public double ShadowBlur { get; set; } = 12.0;

    public double ShadowDepth { get; set; } = 4.0;

    /// <summary>Render-time multiplier (0.5–2.0). Does not change <see cref="Width"/> or <see cref="Height"/>.</summary>
    public double Scale { get; set; } = 1.0;

    public double Padding { get; set; } = 13.0;

    public double Spacing { get; set; } = 5.0;

    public OverlayOrientation OverlayOrientation { get; set; } = OverlayOrientation.Horizontal;

    public ContentAlignment ContentAlignment { get; set; } = ContentAlignment.Center;

    public TextAlign TextAlign { get; set; } = TextAlign.Center;

    /// <summary>Windows font family name.</summary>
    public string FontFamily { get; set; } = DefaultFontFamily;

    public double FontSize { get; set; } = 13.0;

    public FontWeightOption FontWeight { get; set; } = FontWeightOption.SemiBold;

    /// <summary>Additional alpha multiplier (0–1) applied to text colors.</summary>
    public double TextOpacity { get; set; } = 1.0;

    /// <summary>Color used for the steering "no controller" message.</summary>
    public RgbaColor DisconnectedTextColor { get; set; } = RgbaColor.Parse("#FFFBBF24");

    /// <summary>Message shown for steering when no controller is connected; empty draws no text.</summary>
    public string NoControllerText { get; set; } = "NO CONTROLLER";

    /// <summary>Text shown for a missing throttle/brake value; empty draws no text.</summary>
    public string NoValueText { get; set; } = "—";

    /// <summary>Master switch for indicator labels.</summary>
    public bool ShowLabels { get; set; } = true;

    /// <summary>Master switch for indicator percentages.</summary>
    public bool ShowPercentages { get; set; } = true;

    /// <summary>
    /// Display order. Always contains exactly the three indicators after
    /// normalization; <see cref="IndicatorAppearance.Visible"/> decides whether
    /// an indicator is rendered.
    /// </summary>
    public List<IndicatorKind> IndicatorOrder
    {
        get => _indicatorOrder ??= CreateDefaultOrder();
        set => _indicatorOrder = value ?? CreateDefaultOrder();
    }

    public double Width { get; set; } = 236.0;

    public double Height { get; set; } = 196.0;

    public IndicatorAppearance Throttle
    {
        get => _throttle ??= IndicatorAppearance.CreateDefault(IndicatorKind.Throttle);
        set => _throttle = value ?? IndicatorAppearance.CreateDefault(IndicatorKind.Throttle);
    }

    public IndicatorAppearance Brake
    {
        get => _brake ??= IndicatorAppearance.CreateDefault(IndicatorKind.Brake);
        set => _brake = value ?? IndicatorAppearance.CreateDefault(IndicatorKind.Brake);
    }

    public IndicatorAppearance Steering
    {
        get => _steering ??= IndicatorAppearance.CreateDefault(IndicatorKind.Steering);
        set => _steering = value ?? IndicatorAppearance.CreateDefault(IndicatorKind.Steering);
    }

    [JsonIgnore]
    public RgbaColor EffectiveBackgroundColor => BackgroundColor.ScaleAlpha(BackgroundOpacity);

    [JsonIgnore]
    public RgbaColor EffectivePrimaryTextColor => PrimaryTextColor.ScaleAlpha(TextOpacity);

    [JsonIgnore]
    public RgbaColor EffectiveSecondaryTextColor => SecondaryTextColor.ScaleAlpha(TextOpacity);

    /// <summary>Indicators that should be drawn, in display order.</summary>
    [JsonIgnore]
    public IReadOnlyList<IndicatorKind> VisibleIndicators
    {
        get
        {
            var visible = new List<IndicatorKind>(3);
            foreach (IndicatorKind kind in IndicatorOrder)
            {
                if (GetIndicator(kind).Visible)
                {
                    visible.Add(kind);
                }
            }

            return visible;
        }
    }

    public static OverlayAppearance CreateDefault() => new();

    /// <summary>A new default instance; safe to mutate without affecting other callers.</summary>
    public static OverlayAppearance Default => CreateDefault();

    public IndicatorAppearance GetIndicator(IndicatorKind kind) => kind switch
    {
        IndicatorKind.Throttle => Throttle,
        IndicatorKind.Brake => Brake,
        IndicatorKind.Steering => Steering,
        _ => Throttle,
    };

    public void SetIndicator(IndicatorKind kind, IndicatorAppearance? appearance)
    {
        switch (kind)
        {
            case IndicatorKind.Throttle:
                Throttle = appearance ?? IndicatorAppearance.CreateDefault(IndicatorKind.Throttle);
                break;
            case IndicatorKind.Brake:
                Brake = appearance ?? IndicatorAppearance.CreateDefault(IndicatorKind.Brake);
                break;
            case IndicatorKind.Steering:
                Steering = appearance ?? IndicatorAppearance.CreateDefault(IndicatorKind.Steering);
                break;
        }
    }

    public void Normalize()
    {
        Width = Clamp(Width, MinWidth, MaxWidth, 236.0);
        Height = Clamp(Height, MinHeight, MaxHeight, 196.0);
        OverlayOpacity = Clamp(OverlayOpacity, MinOverlayOpacity, MaxOverlayOpacity, 0.85);
        BackgroundOpacity = Clamp(BackgroundOpacity, MinBackgroundOpacity, MaxBackgroundOpacity, DefaultBackgroundOpacity);
        TextOpacity = Clamp(TextOpacity, MinTextOpacity, MaxTextOpacity, 1.0);
        Scale = Clamp(Scale, MinScale, MaxScale, 1.0);
        Padding = Clamp(Padding, MinPadding, MaxPadding, 13.0);
        Spacing = Clamp(Spacing, MinSpacing, MaxSpacing, 5.0);
        CornerRadius = Clamp(CornerRadius, MinCornerRadius, MaxCornerRadius, 13.0);
        BorderThickness = Clamp(BorderThickness, MinBorderThickness, MaxBorderThickness, 1.0);
        ShadowOpacity = Clamp(ShadowOpacity, MinShadowOpacity, MaxShadowOpacity, 0.35);
        ShadowBlur = Clamp(ShadowBlur, MinShadowBlur, MaxShadowBlur, 12.0);
        ShadowDepth = Clamp(ShadowDepth, MinShadowDepth, MaxShadowDepth, 4.0);
        FontSize = Clamp(FontSize, MinFontSize, MaxFontSize, 13.0);

        if (!Enum.IsDefined(OverlayOrientation))
        {
            OverlayOrientation = OverlayOrientation.Horizontal;
        }

        if (!Enum.IsDefined(ContentAlignment))
        {
            ContentAlignment = ContentAlignment.Center;
        }

        if (!Enum.IsDefined(TextAlign))
        {
            TextAlign = TextAlign.Center;
        }

        if (!Enum.IsDefined(FontWeight))
        {
            FontWeight = FontWeightOption.SemiBold;
        }

        FontFamily = NormalizeFontFamily(FontFamily);
        NoControllerText = NormalizeStatusText(NoControllerText);
        NoValueText = NormalizeStatusText(NoValueText);

        Throttle.Normalize();
        Brake.Normalize();
        Steering.Normalize();

        NormalizeOrder();
    }

    public OverlayAppearance Clone()
    {
        var clone = (OverlayAppearance)MemberwiseClone();
        clone._throttle = Throttle.Clone();
        clone._brake = Brake.Clone();
        clone._steering = Steering.Clone();
        clone._indicatorOrder = new List<IndicatorKind>(IndicatorOrder);
        return clone;
    }

    private void NormalizeOrder()
    {
        var seen = new HashSet<IndicatorKind>();
        var normalized = new List<IndicatorKind>(3);

        foreach (IndicatorKind kind in IndicatorOrder)
        {
            if (!Enum.IsDefined(kind) || !seen.Add(kind))
            {
                continue;
            }

            normalized.Add(kind);
        }

        foreach (IndicatorKind kind in CreateDefaultOrder())
        {
            if (seen.Add(kind))
            {
                normalized.Add(kind);
            }
        }

        _indicatorOrder = normalized;
    }

    private static List<IndicatorKind> CreateDefaultOrder() => new()
    {
        IndicatorKind.Throttle,
        IndicatorKind.Brake,
        IndicatorKind.Steering,
    };

    private static string NormalizeFontFamily(string? fontFamily)
    {
        if (string.IsNullOrWhiteSpace(fontFamily))
        {
            return DefaultFontFamily;
        }

        string trimmed = fontFamily.Trim();
        return trimmed.Length <= MaxFontFamilyLength ? trimmed : trimmed[..MaxFontFamilyLength];
    }

    private static string NormalizeStatusText(string? text)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            return string.Empty;
        }

        string trimmed = text.Trim();
        return trimmed.Length <= MaxStatusTextLength ? trimmed : trimmed[..MaxStatusTextLength];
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
