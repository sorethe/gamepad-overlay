using System.Windows;
using System.Windows.Media;
using GamepadOverlay.Core;

namespace GamepadOverlay.App.Controls;

/// <summary>
/// Horizontal steering gauge: neutral center tick, fill from the center toward
/// the current direction, and a marker at the current value.
/// </summary>
public sealed class SteeringGauge : FrameworkElement
{
    private static readonly Pen OutlinePen = CreatePen(Color.FromArgb(32, 255, 255, 255), 1.0);
    private static readonly Pen CenterPen = CreatePen(Color.FromArgb(150, 255, 255, 255), 1.5);
    private static readonly Pen MarkerPen = CreatePen(Color.FromArgb(235, 255, 255, 255), 2.0);

    public static readonly DependencyProperty ValueProperty = DependencyProperty.Register(
        nameof(Value),
        typeof(double),
        typeof(SteeringGauge),
        new FrameworkPropertyMetadata(
            0.0,
            FrameworkPropertyMetadataOptions.AffectsRender,
            null,
            static (_, baseValue) => InputNormalization.ClampSteering((double)baseValue)));

    public static readonly DependencyProperty AccentBrushProperty = DependencyProperty.Register(
        nameof(AccentBrush),
        typeof(Brush),
        typeof(SteeringGauge),
        new FrameworkPropertyMetadata(Brushes.White, FrameworkPropertyMetadataOptions.AffectsRender));

    public static readonly DependencyProperty TrackBrushProperty = DependencyProperty.Register(
        nameof(TrackBrush),
        typeof(Brush),
        typeof(SteeringGauge),
        new FrameworkPropertyMetadata(Brushes.Transparent, FrameworkPropertyMetadataOptions.AffectsRender));

    public double Value
    {
        get => (double)GetValue(ValueProperty);
        set => SetValue(ValueProperty, value);
    }

    public Brush AccentBrush
    {
        get => (Brush)GetValue(AccentBrushProperty);
        set => SetValue(AccentBrushProperty, value);
    }

    public Brush TrackBrush
    {
        get => (Brush)GetValue(TrackBrushProperty);
        set => SetValue(TrackBrushProperty, value);
    }

    protected override void OnRender(DrawingContext drawingContext)
    {
        base.OnRender(drawingContext);

        double width = ActualWidth;
        double height = ActualHeight;
        if (width <= 0 || height <= 0)
        {
            return;
        }

        double barHeight = Math.Min(10.0, height);
        double top = (height - barHeight) * 0.5;
        double radius = barHeight * 0.5;
        drawingContext.DrawRoundedRectangle(
            TrackBrush,
            OutlinePen,
            new Rect(0, top, width, barHeight),
            radius,
            radius);

        double center = width * 0.5;
        double usableHalf = Math.Max(0.0, center - 1.5);
        double valueX = center + Value / 100.0 * usableHalf;
        valueX = Math.Clamp(valueX, 1.0, Math.Max(1.0, width - 1.0));

        if (Math.Abs(Value) > 0.05)
        {
            double left = Math.Min(center, valueX);
            double right = Math.Max(center, valueX);
            double fillWidth = right - left;
            if (fillWidth >= 1.0)
            {
                double fillTop = top + 1.5;
                double fillHeight = Math.Max(1.0, barHeight - 3.0);
                drawingContext.DrawRoundedRectangle(
                    AccentBrush,
                    null,
                    new Rect(left, fillTop, fillWidth, fillHeight),
                    Math.Min(2.5, fillWidth * 0.5),
                    Math.Min(2.5, fillWidth * 0.5));
            }
        }

        // Draw the center tick over the fill so neutral is always visible.
        drawingContext.DrawLine(CenterPen, new Point(center, 1), new Point(center, height - 1));

        if (Math.Abs(Value) > 0.05)
        {
            drawingContext.DrawLine(MarkerPen, new Point(valueX, 0), new Point(valueX, height));
        }
    }

    private static Pen CreatePen(Color color, double thickness)
    {
        var brush = new SolidColorBrush(color);
        brush.Freeze();
        var pen = new Pen(brush, thickness)
        {
            StartLineCap = PenLineCap.Round,
            EndLineCap = PenLineCap.Round,
        };
        pen.Freeze();
        return pen;
    }
}
