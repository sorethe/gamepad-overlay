using System.Windows;
using System.Windows.Media;
using GamepadOverlay.Core;
using GamepadOverlay.Core.Appearance;

namespace GamepadOverlay.App.Controls;

/// <summary>
/// Renders the complete overlay from an <see cref="OverlayAppearance"/> and
/// <see cref="OverlayValues"/>. The live overlay and the future settings
/// preview use this same control; the preview host sets
/// <see cref="IsPreview"/> and supplies <see cref="PreviewValues"/>.
/// <para>
/// The surface draws the card, background opacity, indicators and text.
/// Window-level <see cref="OverlayAppearance.OverlayOpacity"/> is applied by the
/// hosting window. Brushes, pens and typefaces are cached until the appearance
/// changes, so per-frame value updates only invalidate rendering. Horizontal
/// orientation places the trigger bars in one row and the steering gauge in its
/// own row; vertical orientation stacks the visible indicators in order.
/// </para>
/// </summary>
public sealed class OverlaySurface : FrameworkElement
{
    private const double LabelSizeFactor = 0.77;
    private const double LineHeightFactor = 1.35;

    private static readonly OverlayValues DefaultPreviewValues =
        new(true, 0, 72.0, 38.0, -35.0);

    public static readonly DependencyProperty AppearanceProperty = DependencyProperty.Register(
        nameof(Appearance),
        typeof(OverlayAppearance),
        typeof(OverlaySurface),
        new FrameworkPropertyMetadata(
            null,
            FrameworkPropertyMetadataOptions.AffectsMeasure | FrameworkPropertyMetadataOptions.AffectsRender,
            OnAppearanceChanged));

    public static readonly DependencyProperty ValuesProperty = DependencyProperty.Register(
        nameof(Values),
        typeof(OverlayValues),
        typeof(OverlaySurface),
        new FrameworkPropertyMetadata(
            OverlayValues.Disconnected,
            FrameworkPropertyMetadataOptions.AffectsRender));

    public static readonly DependencyProperty PreviewValuesProperty = DependencyProperty.Register(
        nameof(PreviewValues),
        typeof(OverlayValues),
        typeof(OverlaySurface),
        new FrameworkPropertyMetadata(
            DefaultPreviewValues,
            FrameworkPropertyMetadataOptions.AffectsRender));

    public static readonly DependencyProperty IsPreviewProperty = DependencyProperty.Register(
        nameof(IsPreview),
        typeof(bool),
        typeof(OverlaySurface),
        new FrameworkPropertyMetadata(
            false,
            FrameworkPropertyMetadataOptions.AffectsRender));

    private readonly ScaleTransform _contentScale = new(1.0, 1.0);
    private readonly TranslateTransform _contentOffset = new(0.0, 0.0);

    private SurfaceCache _cache;
    private double _pixelsPerDip = 1.0;

    public OverlaySurface()
    {
        _cache = SurfaceCache.Create(OverlayAppearance.CreateDefault());
        Effect = _cache.ShadowEffect;
    }

    /// <summary>Appearance to render. A normalized copy is kept internally.</summary>
    public OverlayAppearance? Appearance
    {
        get => (OverlayAppearance?)GetValue(AppearanceProperty);
        set => SetValue(AppearanceProperty, value);
    }

    /// <summary>Live values from the controller.</summary>
    public OverlayValues Values
    {
        get => (OverlayValues)GetValue(ValuesProperty);
        set => SetValue(ValuesProperty, value);
    }

    /// <summary>Simulated values used when <see cref="IsPreview"/> is true.</summary>
    public OverlayValues PreviewValues
    {
        get => (OverlayValues)GetValue(PreviewValuesProperty);
        set => SetValue(PreviewValuesProperty, value);
    }

    /// <summary>Use <see cref="PreviewValues"/> instead of live <see cref="Values"/>.</summary>
    public bool IsPreview
    {
        get => (bool)GetValue(IsPreviewProperty);
        set => SetValue(IsPreviewProperty, value);
    }

    /// <summary>Effective values selected for rendering.</summary>
    public OverlayValues DisplayValues => IsPreview ? PreviewValues : Values;

    /// <summary>Resolved window and content metrics for the current appearance.</summary>
    public OverlayWindowMetrics WindowMetrics => _cache.Layout.Window;

    /// <summary>
    /// Rebuilds appearance-derived caches. Call this only when mutating an
    /// existing <see cref="OverlayAppearance"/> instance in place; assigning a
    /// new instance to <see cref="Appearance"/> already rebuilds them.
    /// </summary>
    public void RefreshAppearance()
    {
        RebuildCache();
        InvalidateMeasure();
        InvalidateVisual();
    }

    protected override Size MeasureOverride(Size availableSize)
    {
        OverlayWindowMetrics metrics = _cache.Layout.Window;
        double width = double.IsInfinity(availableSize.Width)
            ? metrics.Width
            : Math.Min(availableSize.Width, metrics.Width);
        double height = double.IsInfinity(availableSize.Height)
            ? metrics.Height
            : Math.Min(availableSize.Height, metrics.Height);

        return new Size(Math.Max(0.0, width), Math.Max(0.0, height));
    }

    protected override void OnRender(DrawingContext drawingContext)
    {
        base.OnRender(drawingContext);

        double actualWidth = ActualWidth;
        double actualHeight = ActualHeight;
        if (actualWidth <= 0.0 || actualHeight <= 0.0)
        {
            return;
        }

        OverlayAppearance appearance = _cache.Appearance;
        _pixelsPerDip = VisualTreeHelper.GetDpi(this).PixelsPerDip;
        double baseWidth = Math.Max(1.0, appearance.Width);
        double baseHeight = Math.Max(1.0, appearance.Height);
        double shadowMargin = Math.Max(0.0, _cache.Layout.Window.ShadowMargin);
        shadowMargin = Math.Min(shadowMargin, Math.Min(actualWidth, actualHeight) / 2.0);

        double availableWidth = Math.Max(0.0, actualWidth - (2.0 * shadowMargin));
        double availableHeight = Math.Max(0.0, actualHeight - (2.0 * shadowMargin));
        double fitScale = Math.Min(availableWidth / baseWidth, availableHeight / baseHeight);
        double scale = Math.Min(_cache.Layout.Window.ContentScale, fitScale);
        if (!double.IsFinite(scale) || scale <= 0.0)
        {
            return;
        }

        double contentWidth = baseWidth * scale;
        double contentHeight = baseHeight * scale;
        double offsetX = shadowMargin +
            AlignStart(availableWidth, contentWidth, appearance.ContentAlignment);
        double offsetY = shadowMargin + ((availableHeight - contentHeight) * 0.5);

        _contentOffset.X = offsetX;
        _contentOffset.Y = offsetY;
        _contentScale.ScaleX = scale;
        _contentScale.ScaleY = scale;

        drawingContext.PushTransform(_contentOffset);
        drawingContext.PushTransform(_contentScale);

        DrawBackground(drawingContext, appearance);
        DrawIndicators(drawingContext, DisplayValues);

        drawingContext.Pop();
        drawingContext.Pop();
    }

    protected override void OnDpiChanged(DpiScale oldDpi, DpiScale newDpi)
    {
        base.OnDpiChanged(oldDpi, newDpi);
        InvalidateVisual();
    }

    private static void OnAppearanceChanged(
        DependencyObject dependencyObject,
        DependencyPropertyChangedEventArgs eventArgs)
    {
        var surface = (OverlaySurface)dependencyObject;
        surface.RebuildCache();
        surface.InvalidateMeasure();
        surface.InvalidateVisual();
    }

    private void RebuildCache()
    {
        OverlayAppearance appearance = Appearance ?? OverlayAppearance.CreateDefault();
        _cache = SurfaceCache.Create(appearance);
        Effect = _cache.ShadowEffect;
    }

    private void DrawBackground(DrawingContext drawingContext, OverlayAppearance appearance)
    {
        double width = appearance.Width;
        double height = appearance.Height;
        double radius = Math.Clamp(
            appearance.CornerRadius,
            0.0,
            Math.Min(width, height) / 2.0);

        drawingContext.DrawRoundedRectangle(
            _cache.BackgroundBrush,
            _cache.BorderPen,
            new Rect(0.0, 0.0, width, height),
            radius,
            radius);
    }

    private void DrawIndicators(DrawingContext drawingContext, OverlayValues values)
    {
        OverlayAppearance appearance = _cache.Appearance;
        double padding = Math.Clamp(
            appearance.Padding,
            0.0,
            Math.Min(appearance.Width, appearance.Height) / 2.0);

        var inner = new Rect(
            padding,
            padding,
            Math.Max(0.0, appearance.Width - (2.0 * padding)),
            Math.Max(0.0, appearance.Height - (2.0 * padding)));

        if (inner.Width <= 0.0 || inner.Height <= 0.0)
        {
            return;
        }

        if (_cache.Layout.IsVertical)
        {
            DrawVertical(drawingContext, inner, values);
        }
        else
        {
            DrawHorizontal(drawingContext, inner, values);
        }
    }

    private void DrawHorizontal(
        DrawingContext drawingContext,
        Rect inner,
        OverlayValues values)
    {
        OverlayLayout layout = _cache.Layout;
        double spacing = Math.Max(0.0, _cache.Appearance.Spacing);
        double y = inner.Top;
        bool drewRow = false;

        if (layout.SteeringIndicator is { } leadingSteering && layout.SteeringFirst)
        {
            double height = MeasureIndicatorHeight(leadingSteering);
            DrawIndicatorSlot(
                drawingContext,
                leadingSteering,
                new Rect(inner.Left, y, inner.Width, height),
                values);
            y += height;
            drewRow = true;
        }

        if (layout.TriggerIndicators.Count > 0)
        {
            double height = MeasureTriggerRowHeight(layout.TriggerIndicators);
            if (drewRow)
            {
                y += spacing;
            }

            DrawTriggerRow(
                drawingContext,
                layout.TriggerIndicators,
                new Rect(inner.Left, y, inner.Width, height),
                values);
            y += height;
            drewRow = true;
        }

        if (layout.SteeringIndicator is { } steering && !layout.SteeringFirst)
        {
            double height = MeasureIndicatorHeight(steering);
            if (drewRow)
            {
                y += spacing;
            }

            DrawIndicatorSlot(
                drawingContext,
                steering,
                new Rect(inner.Left, y, inner.Width, height),
                values);
        }
    }

    private void DrawVertical(
        DrawingContext drawingContext,
        Rect inner,
        OverlayValues values)
    {
        double spacing = Math.Max(0.0, _cache.Appearance.Spacing);
        double y = inner.Top;
        bool first = true;

        foreach (IndicatorLayoutInfo info in _cache.Layout.Indicators)
        {
            if (!first)
            {
                y += spacing;
            }

            double height = MeasureIndicatorHeight(info);
            DrawIndicatorSlot(
                drawingContext,
                info,
                new Rect(inner.Left, y, inner.Width, height),
                values);
            y += height;
            first = false;
        }
    }

    private void DrawTriggerRow(
        DrawingContext drawingContext,
        IReadOnlyList<IndicatorLayoutInfo> indicators,
        Rect slot,
        OverlayValues values)
    {
        int count = indicators.Count;
        if (count == 0)
        {
            return;
        }

        double spacing = count > 1 ? Math.Max(0.0, _cache.Appearance.Spacing) : 0.0;
        double available = slot.Width - (spacing * (count - 1));
        if (available <= 0.0)
        {
            available = slot.Width;
            spacing = 0.0;
        }

        double columnWidth = available / count;
        for (int index = 0; index < count; index++)
        {
            double x = slot.Left + (index * (columnWidth + spacing));
            DrawIndicatorSlot(
                drawingContext,
                indicators[index],
                new Rect(x, slot.Top, columnWidth, slot.Height),
                values);
        }
    }

    private void DrawIndicatorSlot(
        DrawingContext drawingContext,
        IndicatorLayoutInfo info,
        Rect slot,
        OverlayValues values)
    {
        if (slot.Width <= 0.0 || slot.Height <= 0.0)
        {
            return;
        }

        OverlayAppearance appearance = _cache.Appearance;
        IndicatorAppearance indicator = appearance.GetIndicator(info.Kind);
        IndicatorVisual visual = _cache[info.Kind];

        double gaugeWidth = Math.Min(Math.Max(0.0, indicator.Width), slot.Width);
        double gaugeHeight = Math.Max(0.0, indicator.Height);
        double textSpacing = Math.Max(0.0, indicator.TextSpacing);
        if (gaugeWidth <= 0.0 && !info.ShowLabel && !info.ShowPercent)
        {
            return;
        }

        string labelValue = info.ShowLabel ? indicator.Label : string.Empty;
        string valueValue = info.ShowPercent
            ? OverlayText.Value(info.Kind, values, appearance)
            : string.Empty;

        FormattedText? label = null;
        if (!string.IsNullOrEmpty(labelValue))
        {
            label = visual.LabelText.Get(
                labelValue,
                _cache.LabelTypeface,
                _cache.LabelFontSize,
                visual.LabelBrush,
                _pixelsPerDip);
            label.MaxTextWidth = Math.Max(1.0, slot.Width);
            label.TextAlignment = TextAlignment.Left;
        }

        FormattedText? value = null;
        if (!string.IsNullOrEmpty(valueValue))
        {
            Brush valueBrush = !values.Connected
                ? (info.Kind == IndicatorKind.Steering
                    ? _cache.DisconnectedTextBrush
                    : _cache.PrimaryTextBrush)
                : visual.ValueBrush;

            value = visual.ValueText.Get(
                valueValue,
                visual.ValueTypeface,
                indicator.FontSize,
                valueBrush,
                _pixelsPerDip);
            value.MaxTextWidth = Math.Max(1.0, slot.Width);
            value.TextAlignment = TextAlignment.Left;
        }

        double labelWidth = label?.Width ?? 0.0;
        double valueWidth = value?.Width ?? 0.0;
        double blockWidth = Math.Min(
            slot.Width,
            Math.Max(gaugeWidth, Math.Max(labelWidth, valueWidth)));
        if (blockWidth <= 0.0)
        {
            return;
        }

        if (label is not null && label.Width > blockWidth)
        {
            label.MaxTextWidth = Math.Max(1.0, blockWidth);
        }

        if (value is not null && value.Width > blockWidth)
        {
            value.MaxTextWidth = Math.Max(1.0, blockWidth);
        }

        double blockLeft = AlignStart(slot, blockWidth, appearance.ContentAlignment);

        double y = slot.Top;
        if (label is not null)
        {
            DrawText(
                drawingContext,
                label,
                blockLeft,
                y,
                blockWidth,
                appearance.TextAlign);
            y += label.Height + textSpacing;
        }

        double gaugeLeft = blockLeft + Math.Max(0.0, (blockWidth - gaugeWidth) * 0.5);
        var gaugeRect = new Rect(gaugeLeft, y, gaugeWidth, gaugeHeight);

        if (info.Kind == IndicatorKind.Steering)
        {
            DrawSteeringGauge(drawingContext, visual, gaugeRect, values.SteeringPercent);
        }
        else
        {
            double amount = info.Kind == IndicatorKind.Throttle
                ? values.ThrottlePercent
                : values.BrakePercent;
            DrawVerticalGauge(drawingContext, visual, gaugeRect, amount);
        }

        y += gaugeHeight;

        if (value is not null)
        {
            y += textSpacing;
            DrawText(
                drawingContext,
                value,
                blockLeft,
                y,
                blockWidth,
                indicator.TextAlign);
        }
    }

    private static void DrawText(
        DrawingContext drawingContext,
        FormattedText text,
        double left,
        double top,
        double width,
        TextAlign alignment)
    {
        text.MaxTextWidth = Math.Max(1.0, width);
        text.TextAlignment = AppearanceVisuals.ToTextAlignment(alignment);
        drawingContext.DrawText(text, new Point(left, top));
    }

    private static void DrawVerticalGauge(
        DrawingContext drawingContext,
        IndicatorVisual visual,
        Rect rect,
        double value)
    {
        if (rect.Width < 1.0 || rect.Height < 1.0)
        {
            return;
        }

        IndicatorAppearance appearance = visual.Appearance;
        double percent = InputNormalization.ClampPercent(value);
        double radius = Math.Clamp(
            appearance.CornerRadius,
            0.0,
            Math.Min(rect.Width, rect.Height) / 2.0);

        drawingContext.DrawRoundedRectangle(
            visual.TrackBrush,
            visual.BorderPen,
            rect,
            radius,
            radius);

        if (percent <= 0.0)
        {
            return;
        }

        double fillHeight = rect.Height * percent / 100.0;
        if (fillHeight < 0.5)
        {
            return;
        }

        switch (appearance.Style)
        {
            case IndicatorStyle.Line:
            {
                double lineWidth = Math.Clamp(
                    appearance.Thickness <= 0.0 ? 2.0 : appearance.Thickness,
                    1.0,
                    rect.Width);
                double lineHeight = Math.Max(lineWidth, fillHeight);
                var fillRect = new Rect(
                    rect.Left + ((rect.Width - lineWidth) * 0.5),
                    rect.Bottom - lineHeight,
                    lineWidth,
                    lineHeight);
                drawingContext.DrawRoundedRectangle(
                    visual.FillBrush,
                    null,
                    fillRect,
                    lineWidth / 2.0,
                    lineWidth / 2.0);
                break;
            }

            case IndicatorStyle.Segmented:
            {
                double gap = Math.Clamp(appearance.Thickness * 0.4, 1.0, 4.0);
                double nominal = Math.Clamp(
                    appearance.Thickness <= 0.0 ? 6.0 : appearance.Thickness,
                    3.0,
                    20.0);
                int count = (int)Math.Floor((rect.Height + gap) / (nominal + gap));
                count = Math.Clamp(count, 3, 24);
                double segmentHeight = (rect.Height - (gap * (count - 1))) / count;
                if (segmentHeight <= 1.0)
                {
                    DrawVerticalBlock(
                        drawingContext,
                        visual.FillBrush,
                        rect,
                        fillHeight,
                        radius);
                    break;
                }

                double filled = percent / 100.0 * count;
                for (int index = 0; index < count; index++)
                {
                    double fraction = Math.Clamp(filled - index, 0.0, 1.0);
                    if (fraction <= 0.0)
                    {
                        break;
                    }

                    double bottom = rect.Bottom - (index * (segmentHeight + gap));
                    double height = segmentHeight * fraction;
                    var segment = new Rect(rect.Left, bottom - height, rect.Width, height);
                    double segmentRadius = Math.Min(segmentHeight / 2.0, height / 2.0);
                    drawingContext.DrawRoundedRectangle(
                        visual.FillBrush,
                        null,
                        segment,
                        segmentRadius,
                        segmentRadius);
                }

                break;
            }

            case IndicatorStyle.RoundedProgress:
            {
                var fillRect = new Rect(
                    rect.Left,
                    rect.Bottom - fillHeight,
                    rect.Width,
                    fillHeight);
                double fillRadius = Math.Min(rect.Width / 2.0, fillHeight / 2.0);
                drawingContext.DrawRoundedRectangle(
                    visual.FillBrush,
                    null,
                    fillRect,
                    fillRadius,
                    fillRadius);

                double knob = Math.Min(
                    rect.Width / 2.0,
                    Math.Max(1.5, appearance.Thickness / 2.0));
                double knobCenterY = Math.Clamp(
                    rect.Bottom - fillHeight,
                    rect.Top + knob,
                    rect.Bottom - knob);
                drawingContext.DrawEllipse(
                    visual.FillBrush,
                    null,
                    new Point(rect.Left + (rect.Width * 0.5), knobCenterY),
                    knob,
                    knob);
                break;
            }

            default:
                DrawVerticalBlock(
                    drawingContext,
                    visual.FillBrush,
                    rect,
                    fillHeight,
                    radius);
                break;
        }
    }

    private static void DrawVerticalBlock(
        DrawingContext drawingContext,
        Brush brush,
        Rect rect,
        double fillHeight,
        double trackRadius)
    {
        var fillRect = new Rect(
            rect.Left,
            rect.Bottom - fillHeight,
            rect.Width,
            fillHeight);
        double fillRadius = Math.Min(trackRadius, fillHeight / 2.0);
        drawingContext.DrawRoundedRectangle(
            brush,
            null,
            fillRect,
            fillRadius,
            fillRadius);
    }

    private static void DrawSteeringGauge(
        DrawingContext drawingContext,
        IndicatorVisual visual,
        Rect rect,
        double value)
    {
        if (rect.Width < 1.0 || rect.Height < 1.0)
        {
            return;
        }

        IndicatorAppearance appearance = visual.Appearance;
        double steering = InputNormalization.ClampSteering(value);
        double bandHeight = Math.Clamp(
            appearance.Thickness <= 0.0
                ? Math.Min(10.0, rect.Height)
                : appearance.Thickness,
            1.0,
            rect.Height);
        double bandTop = rect.Top + ((rect.Height - bandHeight) * 0.5);
        var band = new Rect(rect.Left, bandTop, rect.Width, bandHeight);
        double bandRadius = Math.Clamp(appearance.CornerRadius, 0.0, bandHeight / 2.0);

        drawingContext.DrawRoundedRectangle(
            visual.TrackBrush,
            visual.BorderPen,
            band,
            bandRadius,
            bandRadius);

        double center = band.Left + (band.Width * 0.5);
        double usableHalf = Math.Max(0.0, (band.Width * 0.5) - 1.5);
        double valueX = center + (steering / 100.0 * usableHalf);
        double minX = band.Left + 1.0;
        double maxX = band.Right - 1.0;
        valueX = maxX > minX ? Math.Clamp(valueX, minX, maxX) : center;

        double inset = Math.Min(1.5, bandHeight * 0.15);
        double fillTop = bandTop + inset;
        double fillHeight = Math.Max(1.0, bandHeight - (2.0 * inset));

        if (Math.Abs(steering) > 0.05)
        {
            switch (appearance.Style)
            {
                case IndicatorStyle.Line:
                {
                    double lineHeight = Math.Min(
                        Math.Max(appearance.Thickness * 0.45, 1.0),
                        bandHeight);
                    double lineTop = bandTop + ((bandHeight - lineHeight) * 0.5);
                    double left = Math.Min(center, valueX);
                    double width = Math.Abs(valueX - center);
                    if (width >= 0.5)
                    {
                        var fillRect = new Rect(left, lineTop, width, lineHeight);
                        double radius = lineHeight / 2.0;
                        drawingContext.DrawRoundedRectangle(
                            visual.FillBrush,
                            null,
                            fillRect,
                            radius,
                            radius);
                    }

                    break;
                }

                case IndicatorStyle.Segmented:
                {
                    DrawSegmentedSteering(
                        drawingContext,
                        visual,
                        center,
                        valueX,
                        fillTop,
                        fillHeight,
                        appearance.Thickness);
                    break;
                }

                case IndicatorStyle.RoundedProgress:
                {
                    double left = Math.Min(center, valueX);
                    double width = Math.Abs(valueX - center);
                    if (width >= 0.5)
                    {
                        Brush brush = steering < 0
                            ? visual.LeftFillBrush ?? visual.FillBrush
                            : visual.RightFillBrush ?? visual.FillBrush;
                        var fillRect = new Rect(left, fillTop, width, fillHeight);
                        double radius = Math.Min(fillHeight / 2.0, width / 2.0);
                        drawingContext.DrawRoundedRectangle(
                            brush,
                            null,
                            fillRect,
                            radius,
                            radius);

                        double knob = Math.Min(fillHeight / 2.0, 4.0);
                        drawingContext.DrawEllipse(
                            brush,
                            null,
                            new Point(valueX, bandTop + (bandHeight * 0.5)),
                            knob,
                            knob);
                    }

                    break;
                }

                default:
                {
                    double left = Math.Min(center, valueX);
                    double width = Math.Abs(valueX - center);
                    if (width >= 0.5)
                    {
                        Brush brush = steering < 0
                            ? visual.LeftFillBrush ?? visual.FillBrush
                            : visual.RightFillBrush ?? visual.FillBrush;
                        var fillRect = new Rect(left, fillTop, width, fillHeight);
                        double radius = Math.Min(
                            Math.Max(0.0, appearance.CornerRadius),
                            Math.Min(fillHeight, width) / 2.0);
                        drawingContext.DrawRoundedRectangle(
                            brush,
                            null,
                            fillRect,
                            radius,
                            radius);
                    }

                    break;
                }
            }
        }

        if (visual.CenterPen is not null)
        {
            drawingContext.DrawLine(
                visual.CenterPen,
                new Point(center, rect.Top + 1.0),
                new Point(center, rect.Bottom - 1.0));
        }

        if (Math.Abs(steering) > 0.05 && visual.MarkerPen is not null)
        {
            drawingContext.DrawLine(
                visual.MarkerPen,
                new Point(valueX, rect.Top),
                new Point(valueX, rect.Bottom));
        }
    }

    private static void DrawSegmentedSteering(
        DrawingContext drawingContext,
        IndicatorVisual visual,
        double center,
        double valueX,
        double fillTop,
        double fillHeight,
        double thickness)
    {
        double travel = Math.Abs(valueX - center);
        if (travel < 0.5)
        {
            return;
        }

        double segmentWidth = Math.Clamp(thickness <= 0.0 ? 10.0 : thickness, 4.0, 24.0);
        double gap = Math.Clamp(segmentWidth * 0.4, 1.0, 4.0);
        double direction = valueX < center ? -1.0 : 1.0;
        double position = 0.0;

        while (position < travel)
        {
            double length = Math.Min(segmentWidth, travel - position);
            double start = center + (direction * position);
            double left = direction > 0.0 ? start : start - length;
            var segment = new Rect(left, fillTop, length, fillHeight);
            double radius = Math.Min(fillHeight / 2.0, length / 2.0);
            drawingContext.DrawRoundedRectangle(
                visual.FillBrush,
                null,
                segment,
                radius,
                radius);
            position += segmentWidth + gap;
        }
    }

    private double MeasureTriggerRowHeight(IReadOnlyList<IndicatorLayoutInfo> indicators)
    {
        double height = 0.0;
        foreach (IndicatorLayoutInfo info in indicators)
        {
            height = Math.Max(height, MeasureIndicatorHeight(info));
        }

        return height;
    }

    private double MeasureIndicatorHeight(IndicatorLayoutInfo info)
    {
        IndicatorAppearance indicator = _cache.Appearance.GetIndicator(info.Kind);
        double height = Math.Max(0.0, indicator.Height);
        double textSpacing = Math.Max(0.0, indicator.TextSpacing);

        if (info.ShowLabel)
        {
            height += LineHeight(_cache.LabelFontSize) + textSpacing;
        }

        if (info.ShowPercent)
        {
            height += LineHeight(indicator.FontSize) + textSpacing;
        }

        return height;
    }

    private static double LineHeight(double fontSize) =>
        Math.Ceiling(fontSize * LineHeightFactor);

    private static double AlignStart(
        Rect slot,
        double contentSize,
        ContentAlignment alignment)
    {
        double leftover = Math.Max(0.0, slot.Width - contentSize);
        return alignment switch
        {
            ContentAlignment.Left => slot.Left,
            ContentAlignment.Right => slot.Left + leftover,
            _ => slot.Left + (leftover * 0.5),
        };
    }

    private static double AlignStart(
        double availableWidth,
        double contentWidth,
        ContentAlignment alignment)
    {
        double leftover = Math.Max(0.0, availableWidth - contentWidth);
        return alignment switch
        {
            ContentAlignment.Left => 0.0,
            ContentAlignment.Right => leftover,
            _ => leftover * 0.5,
        };
    }
}
