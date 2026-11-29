using System.Globalization;
using System.Windows;
using System.Windows.Media;
using GamepadOverlay.Core.Telemetry;

namespace GamepadOverlay.App.Telemetry;

public enum TelemetryGraphMode
{
    Pedals,
    Steering,
}

/// <summary>
/// Lightweight graph surface. It draws directly with a DrawingContext and
/// caches brushes, pens, text and the clip geometry, so streaming updates do
/// not build a visual tree or create per-sample WPF objects.
/// </summary>
public sealed class TelemetryGraph : FrameworkElement
{
    private static readonly Typeface LabelTypeface = new("Segoe UI");

    private readonly Dictionary<string, FormattedText> _textCache = new(StringComparer.Ordinal);

    private TelemetrySample[] _samples = [];
    private double _windowSeconds = 15.0;
    private double _endTime;

    private Brush _textBrush = Brushes.LightGray;
    private Brush _mutedBrush = Brushes.Gray;
    private Pen _gridPen = new(Brushes.DimGray, 1.0);
    private Pen _accentGridPen = new(Brushes.Gray, 1.0);
    private Pen _throttlePen = new(Brushes.LimeGreen, 1.6);
    private Pen _brakePen = new(Brushes.Orange, 1.6);
    private Pen _steeringPen = new(Brushes.DodgerBlue, 1.6);
    private Pen _combinedPen = new(Brushes.MediumPurple, 1.6);

    private RectangleGeometry? _clip;
    private Rect _clipRect;
    private double _pixelsPerDip = 1.0;

    public TelemetryGraphMode Mode { get; set; }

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
            (byte)Math.Min(255, grid.A + 48), grid.R, grid.G, grid.B), 1.0);
        _throttlePen = CreatePen(throttle, 1.8);
        _brakePen = CreatePen(brake, 1.8);
        _steeringPen = CreatePen(steering, 1.8);
        _combinedPen = CreatePen(combined, 1.4);
        _textCache.Clear();
        InvalidateVisual();
    }

    public void SetSamples(TelemetrySample[] samples, double windowSeconds, double endTime)
    {
        _samples = samples;
        _windowSeconds = double.IsFinite(windowSeconds) && windowSeconds > 0.0 ? windowSeconds : 15.0;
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

        double left = Mode == TelemetryGraphMode.Pedals ? 42.0 : 48.0;
        double right = 14.0;
        double top = 10.0;
        double bottom = 24.0;
        var plot = new Rect(
            left,
            top,
            Math.Max(10.0, width - left - right),
            Math.Max(10.0, height - top - bottom));

        DrawScale(drawingContext, plot);
        DrawTimeLabels(drawingContext, plot);

        double end = _endTime;
        if (end <= 0.0 && _samples.Length > 0)
        {
            end = _samples[^1].TimeSeconds;
        }

        if (end <= 0.0 || _samples.Length == 0)
        {
            DrawEmptyState(drawingContext, plot);
            return;
        }

        double start = end - _windowSeconds;

        if (_clip is null || _clipRect != plot)
        {
            _clip = new RectangleGeometry(plot);
            _clip.Freeze();
            _clipRect = plot;
        }

        drawingContext.PushClip(_clip);
        bool anyConnected = false;

        if (Mode == TelemetryGraphMode.Pedals)
        {
            if (ShowThrottle)
            {
                anyConnected |= DrawSeries(drawingContext, 0, _throttlePen, plot, start);
            }

            if (ShowBrake)
            {
                anyConnected |= DrawSeries(drawingContext, 1, _brakePen, plot, start);
            }

            if (ShowCombined)
            {
                anyConnected |= DrawSeries(drawingContext, 2, _combinedPen, plot, start);
            }
        }
        else if (ShowSteering)
        {
            anyConnected |= DrawSeries(drawingContext, 3, _steeringPen, plot, start);
        }

        drawingContext.Pop();

        if (!anyConnected)
        {
            DrawEmptyState(drawingContext, plot);
        }
    }

    private void DrawScale(DrawingContext drawingContext, Rect plot)
    {
        double[] values = Mode == TelemetryGraphMode.Pedals
            ? [100.0, 75.0, 50.0, 25.0, 0.0]
            : [100.0, 50.0, 0.0, -50.0, -100.0];

        foreach (double value in values)
        {
            double y = MapValue(value, plot);
            Pen pen = value == 0.0 && Mode == TelemetryGraphMode.Steering
                ? _accentGridPen
                : _gridPen;
            drawingContext.DrawLine(pen, new Point(plot.Left, y), new Point(plot.Right, y));

            FormattedText label = GetText(
                value.ToString("0", CultureInfo.InvariantCulture),
                10.5,
                _mutedBrush,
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
            Mode == TelemetryGraphMode.Pedals ? "No pedal data yet" : "No steering data yet",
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
        int series,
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

                double fraction = (time - start) / _windowSeconds;
                int bucket = (int)(fraction * plot.Width);
                if (bucket == lastBucket)
                {
                    previousTime = time;
                    previousConnected = true;
                    continue;
                }

                double value = series switch
                {
                    0 => sample.ThrottlePercent,
                    1 => sample.BrakePercent,
                    2 => Math.Min(100.0, sample.ThrottlePercent + sample.BrakePercent),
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

    private double MapValue(double value, Rect plot)
    {
        double minimum = Mode == TelemetryGraphMode.Pedals ? 0.0 : -100.0;
        double maximum = 100.0;
        double clamped = double.IsFinite(value) ? Math.Clamp(value, minimum, maximum) : minimum;
        double fraction = (clamped - minimum) / (maximum - minimum);
        return plot.Bottom - fraction * plot.Height;
    }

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
