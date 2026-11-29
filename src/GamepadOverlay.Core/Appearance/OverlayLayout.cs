namespace GamepadOverlay.Core.Appearance;

/// <summary>Resolved window size and the scale applied to the base content.</summary>
/// <param name="ShadowMargin">
/// Empty space reserved around the scaled content for the drop shadow. The
/// window size includes twice this value.
/// </param>
public readonly record struct OverlayWindowMetrics(
    double Width,
    double Height,
    double ContentScale,
    double ShadowMargin = 0);

/// <summary>Which text elements are visible for one rendered indicator.</summary>
public readonly record struct IndicatorLayoutInfo(
    IndicatorKind Kind,
    bool ShowLabel,
    bool ShowPercent);

/// <summary>
/// Platform-independent layout decisions for the overlay surface. The WPF
/// surface uses this instead of duplicating order, visibility, text-toggle and
/// size/scale rules.
/// <para>
/// Horizontal orientation keeps the trigger bars in one row and places the
/// steering gauge in its own full-width row; the group that contains the first
/// visible indicator in <see cref="OverlayAppearance.IndicatorOrder"/> is drawn
/// first. Vertical orientation stacks every visible indicator in order.
/// </para>
/// </summary>
public sealed class OverlayLayout
{
    private OverlayLayout(
        OverlayWindowMetrics window,
        bool isVertical,
        IReadOnlyList<IndicatorLayoutInfo> indicators,
        IReadOnlyList<IndicatorLayoutInfo> triggerIndicators,
        IndicatorLayoutInfo? steeringIndicator,
        bool steeringFirst)
    {
        Window = window;
        IsVertical = isVertical;
        Indicators = indicators;
        TriggerIndicators = triggerIndicators;
        SteeringIndicator = steeringIndicator;
        SteeringFirst = steeringFirst;
    }

    public OverlayWindowMetrics Window { get; }

    public bool IsVertical { get; }

    /// <summary>Visible indicators in display order.</summary>
    public IReadOnlyList<IndicatorLayoutInfo> Indicators { get; }

    /// <summary>Visible throttle/brake indicators, in display order.</summary>
    public IReadOnlyList<IndicatorLayoutInfo> TriggerIndicators { get; }

    public IndicatorLayoutInfo? SteeringIndicator { get; }

    /// <summary>True when the steering row should be drawn before the trigger row.</summary>
    public bool SteeringFirst { get; }

    public static OverlayLayout Resolve(OverlayAppearance appearance)
    {
        ArgumentNullException.ThrowIfNull(appearance);

        double baseWidth = ClampFinite(
            appearance.Width,
            OverlayAppearance.MinWidth,
            OverlayAppearance.MaxWidth,
            236.0);
        double baseHeight = ClampFinite(
            appearance.Height,
            OverlayAppearance.MinHeight,
            OverlayAppearance.MaxHeight,
            196.0);
        double scale = ClampFinite(
            appearance.Scale,
            OverlayAppearance.MinScale,
            OverlayAppearance.MaxScale,
            1.0);

        double windowWidth = Math.Clamp(
            baseWidth * scale,
            OverlayAppearance.MinWidth,
            OverlayAppearance.MaxWindowWidth);
        double windowHeight = Math.Clamp(
            baseHeight * scale,
            OverlayAppearance.MinHeight,
            OverlayAppearance.MaxWindowHeight);
        double contentScale = Math.Min(
            scale,
            Math.Min(windowWidth / baseWidth, windowHeight / baseHeight));

        double shadowMargin = appearance.ShadowEnabled
            ? Math.Ceiling(
                (ClampFinite(appearance.ShadowBlur, OverlayAppearance.MinShadowBlur, OverlayAppearance.MaxShadowBlur, 12.0) +
                 ClampFinite(appearance.ShadowDepth, OverlayAppearance.MinShadowDepth, OverlayAppearance.MaxShadowDepth, 4.0)) *
                scale)
            : 0.0;
        if (!double.IsFinite(shadowMargin) || shadowMargin < 0.0)
        {
            shadowMargin = 0.0;
        }

        var indicators = new List<IndicatorLayoutInfo>(3);
        var triggers = new List<IndicatorLayoutInfo>(2);
        var seenKinds = new HashSet<IndicatorKind>();
        IndicatorLayoutInfo? steering = null;
        bool steeringFirst = false;
        bool sawTrigger = false;

        foreach (IndicatorKind kind in appearance.IndicatorOrder)
        {
            if (!Enum.IsDefined(kind) || !seenKinds.Add(kind))
            {
                continue;
            }

            IndicatorAppearance indicator = appearance.GetIndicator(kind);
            if (!indicator.Visible)
            {
                continue;
            }

            var info = new IndicatorLayoutInfo(
                kind,
                appearance.ShowLabels &&
                indicator.ShowLabel &&
                !string.IsNullOrWhiteSpace(indicator.Label),
                appearance.ShowPercentages && indicator.ShowPercent);

            indicators.Add(info);

            if (kind == IndicatorKind.Steering)
            {
                steering = info;
                if (!sawTrigger)
                {
                    steeringFirst = true;
                }
            }
            else
            {
                triggers.Add(info);
                sawTrigger = true;
            }
        }

        return new OverlayLayout(
            new OverlayWindowMetrics(
                windowWidth + (2.0 * shadowMargin),
                windowHeight + (2.0 * shadowMargin),
                contentScale,
                shadowMargin),
            appearance.OverlayOrientation == OverlayOrientation.Vertical,
            indicators,
            triggers,
            steering,
            steeringFirst);
    }

    private static double ClampFinite(double value, double min, double max, double fallback) =>
        double.IsFinite(value) ? Math.Clamp(value, min, max) : fallback;
}

/// <summary>Text used by the overlay for labels and live values.</summary>
public static class OverlayText
{
    public static string Value(
        IndicatorKind kind,
        OverlayValues values,
        OverlayAppearance appearance)
    {
        ArgumentNullException.ThrowIfNull(appearance);

        if (!values.Connected)
        {
            return kind == IndicatorKind.Steering
                ? appearance.NoControllerText
                : appearance.NoValueText;
        }

        return kind switch
        {
            IndicatorKind.Throttle => ValueFormat.Percent(values.ThrottlePercent),
            IndicatorKind.Brake => ValueFormat.Percent(values.BrakePercent),
            IndicatorKind.Steering => ValueFormat.Steering(values.SteeringPercent),
            _ => string.Empty,
        };
    }
}
