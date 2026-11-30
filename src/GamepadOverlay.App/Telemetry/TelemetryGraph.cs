using System.Globalization;
using System.Windows;
using System.Windows.Media;
using GamepadOverlay.Core.Telemetry;

namespace GamepadOverlay.App.Telemetry;

/// <summary>
/// Unified live graph. Steering, throttle and brake share one -100..+100
/// axis: steering uses the full signed range while the non-negative pedals
/// rise from the emphasized zero line. It draws directly with a
/// DrawingContext and caches brushes, pens, text and the clip geometry, so
/// streaming updates do not build a visual tree or create per-sample WPF
/// objects.
/// </summary>
public sealed class TelemetryGraph : FrameworkElement
{
    private enum Series
    {
        Combined,
        Steering,
        Throttle,
        Brake,
    }

    private static readonly Typeface LabelTypeface = new("Segoe UI");

    private readonly Dictionary<string, FormattedText> _textCache = new(StringComparer.Ordinal);

    private TelemetrySample[] _samples = [];
    private double _windowSeconds = TelemetryGraphData.DefaultWindowSeconds;
    private double _endTime;

    private Brush _textBrush = Brushes.LightGray;
    private Brush _mutedBrush = Brushes.Gray;
    private Pen _gridPen = new(Brushes.DimGray, 1.0);
    private Pen _accentGridPen = new(Brushes.Gray, 1.5);
    private Pen _throttlePen = new(Brushes.LimeGreen, 1.8);
    private Pen _brakePen = new(Brushes.Orange, 1.8);
    private Pen _steeringPen = new(Brushes.DodgerBlue, 1.6);
    private Pen _combinedPen = new(Brushes.MediumPurple, 1.4);

    private RectangleGeometry? _clip;
    private Rect _clipRect;
    private double _pixelsPerDip = 1.0;

    /// <summary>True while the graph follows a playback playhead instead of live input.</summary>
    public bool Playback { get; set; }

    public bool ShowThrottle { get; set; } = true;

    public bool ShowBrake { get; set; } = true;

    public bool ShowCombined { get; set; } = true;

    public bool ShowSteering { get; set; } = true;

    public void SetPalette(
        Color text,
        Color muted,
        Color grid,
        Color throttle,
        Color brake,
        Color steering,
        Color combined)
    {
        _textBrush = CreateBrush(text);
        _mutedBrush = CreateBrush(muted);
        _gridPen = CreatePen(grid, 1.0);
        _accentGridPen = CreatePen(Color.FromArgb(
            (byte)Math.Min(255, grid.A + 48), grid.R, grid.G, grid.B), 1.5);
        _throttlePen = CreatePen(throttle, 1.8);
        _brakePen = CreatePen(brake, 1.8);
        _steeringPen = CreatePen(steering, 1.6);
        _combinedPen = CreatePen(combined, 1.4);
        _textCache.Clear();
        InvalidateVisual();
    }

    public void SetSamples(TelemetrySample[] samples, double windowSeconds, double endTime)
    {
        _samples = samples;
        _windowSeconds = double.IsFinite(windowSeconds) && windowSeconds > 0.0
            ? windowSeconds
            : TelemetryGraphData.DefaultWindowSeconds;
        _endTime = double.IsFinite(endTime) ? endTime : 0.0;
        InvalidateVisual();
    }

    protected override void OnRender(DrawingContext drawingContext)
    {
        base.OnRender(drawingContext);

        double width = ActualWidth;
        double height = ActualHeight;
        if (width < 80.0 || height < 50.0)
        {
            return;
        }

        double pixelsPerDip = VisualTreeHelper.GetDpi(this).PixelsPerDip;
        if (Math.Abs(pixelsPerDip - _pixelsPerDip) > 0.001)
        {
            _pixelsPerDip = pixelsPerDip;
            _textCache.Clear();
        }

        const double left = 48.0;
        const double right = 14.0;
        const double top = 10.0;
        const double bottom = 24.0;
        var plot = new Rect(
            left,
            top,
            Math.Max(10.0, width - left - right),
            Math.Max(10.0, height - top - bottom));

        DrawScale(drawingContext, plot);
        DrawTimeLabels(drawingContext, plot);

        if (!TelemetryGraphData.HasSamplesInWindow(_samples, _windowSeconds, _endTime))
        {
            DrawEmptyState(drawingContext, plot);
            return;
        }

        // An end time of zero is valid: a session starting at t=0 shows its
        // first sample at the right edge until playback advances.
        double start = _endTime - _windowSeconds;

        if (_clip is null || _clipRect != plot)
        {
            _clip = new RectangleGeometry(plot);
            _clip.Freeze();
            _clipRect = plot;
        }

        drawingContext.PushClip(_clip);
        bool anyConnected = false;

        // Draw the derived combined trace first so the primary signals stay
        // legible on top of it.
        if (ShowCombined)
        {
            anyConnected |= DrawSeries(drawingContext, Series.Combined, _combinedPen, plot, start);
        }

        if (ShowSteering)
        {
            anyConnected |= DrawSeries(drawingContext, Series.Steering, _steeringPen, plot, start);
        }

        if (ShowThrottle)
        {
            anyConnected |= DrawSeries(drawingContext, Series.Throttle, _throttlePen, plot, start);
        }

        if (ShowBrake)
        {
            anyConnected |= DrawSeries(drawingContext, Series.Brake, _brakePen, plot, start);
        }

        drawingContext.Pop();

        if (!anyConnected)
        {
            DrawEmptyState(drawingContext, plot);
        }
    }

    private void DrawScale(DrawingContext drawingContext, Rect plot)
    {
        double[] values = [100.0, 50.0, 0.0, -50.0, -100.0];

        foreach (double value in values)
        {
            double y = MapValue(value, plot);
            bool zero = value == 0.0;
            drawingContext.DrawLine(
                zero ? _accentGridPen : _gridPen,
                new Point(plot.Left, y),
                new Point(plot.Right, y));

            FormattedText label = GetText(
                value.ToString("0", CultureInfo.InvariantCulture),
                zero ? 11.0 : 10.5,
                zero ? _textBrush : _mutedBrush,
                "scale");
            drawingContext.DrawText(
                label,
                new Point(plot.Left - 7.0 - label.Width, y - label.Height / 2.0));
        }

        drawingContext.DrawLine(
            _gridPen,
            new Point(plot.Left, plot.Top),
            new Point(plot.Left, plot.Bottom));
    }

    private void DrawTimeLabels(DrawingContext drawingContext, Rect plot)
    {
        const int tickCount = 5;
        for (int tick = 0; tick < tickCount; tick++)
        {
            double fraction = tick / (double)(tickCount - 1);
            double x = plot.Left + fraction * plot.Width;

            if (tick > 0)
            {
                drawingContext.DrawLine(
                    _gridPen,
                    new Point(x, plot.Top),
                    new Point(x, plot.Bottom));
            }

            string text = tick == tickCount - 1
                ? Playback ? "play" : "now"
                : _windowSeconds < 10.0
                    ? $"-{_windowSeconds * (1.0 - fraction):0.0}s"
                    : $"-{Math.Round(_windowSeconds * (1.0 - fraction)):0}s";
            FormattedText label = GetText(text, 10.0, _mutedBrush, "time");
            double labelX = tick switch
            {
                0 => x,
                tickCount - 1 => x - label.Width,
                _ => x - label.Width / 2.0,
            };

            drawingContext.DrawText(label, new Point(labelX, plot.Bottom + 5.0));
        }
    }

    private void DrawEmptyState(DrawingContext drawingContext, Rect plot)
    {
        FormattedText text = GetText(
            "No data yet",
            11.5,
            _mutedBrush,
            "empty");
        drawingContext.DrawText(
            text,
            new Point(
                plot.Left + (plot.Width - text.Width) / 2.0,
                plot.Top + (plot.Height - text.Height) / 2.0));
    }

    private bool DrawSeries(
        DrawingContext drawingContext,
        Series series,
        Pen pen,
        Rect plot,
        double start)
    {
        bool anyPoint = false;
        bool figureOpen = false;
        bool previousConnected = false;
        int lastBucket = int.MinValue;
        double previousTime = double.NaN;

        var geometry = new StreamGeometry();
        using (StreamGeometryContext context = geometry.Open())
        {
            foreach (TelemetrySample sample in _samples)
            {
                if (!sample.Connected || !double.IsFinite(sample.TimeSeconds))
                {
                    figureOpen = false;
                    previousConnected = false;
                    lastBucket = int.MinValue;
                    continue;
                }

                double time = sample.TimeSeconds;
                if (time < start || time > start + _windowSeconds)
                {
                    continue;
                }

                if (figureOpen && previousConnected &&
                    double.IsFinite(previousTime) && time - previousTime > 0.5)
                {
                    figureOpen = false;
                    lastBucket = int.MinValue;
                }

                double fraction = TelemetryGraphData.WindowFraction(time, start, _windowSeconds);
                int bucket = (int)(fraction * plot.Width);
                if (bucket == lastBucket)
                {
                    previousTime = time;
                    previousConnected = true;
                    continue;
                }

                double value = series switch
                {
                    Series.Throttle => sample.ThrottlePercent,
                    Series.Brake => sample.BrakePercent,
                    Series.Combined => TelemetryGraphScale.CombinedPedalPercent(
                        sample.ThrottlePercent,
                        sample.BrakePercent),
                    _ => sample.SteeringPercent,
                };

                var point = new Point(plot.Left + fraction * plot.Width, MapValue(value, plot));
                if (!figureOpen)
                {
                    context.BeginFigure(point, isFilled: false, isClosed: false);
                    figureOpen = true;
                }
                else
                {
                    context.LineTo(point, isStroked: true, isSmoothJoin: false);
                }

                anyPoint = true;
                previousConnected = true;
                previousTime = time;
                lastBucket = bucket;
            }
        }

        if (anyPoint)
        {
            geometry.Freeze();
            drawingContext.DrawGeometry(null, pen, geometry);
        }

        return anyPoint;
    }

    private static double MapValue(double value, Rect plot) =>
        plot.Bottom - TelemetryGraphScale.Fraction(value) * plot.Height;

    private FormattedText GetText(string text, double size, Brush brush, string role)
    {
        string key = string.Create(
            CultureInfo.InvariantCulture,
            $"{role}|{size:0.#}|{text}");

        if (_textCache.TryGetValue(key, out FormattedText? cached))
        {
            return cached;
        }

        var formatted = new FormattedText(
            text,
            CultureInfo.InvariantCulture,
            FlowDirection.LeftToRight,
            LabelTypeface,
            size,
            brush,
            _pixelsPerDip);
        formatted.TextAlignment = TextAlignment.Left;

        if (_textCache.Count > 256)
        {
            _textCache.Clear();
        }

        _textCache[key] = formatted;
        return formatted;
    }

    private static SolidColorBrush CreateBrush(Color color)
    {
        var brush = new SolidColorBrush(color);
        brush.Freeze();
        return brush;
    }

    private static Pen CreatePen(Color color, double thickness)
    {
        var pen = new Pen(CreateBrush(color), thickness);
        pen.Freeze();
        return pen;
    }
}
