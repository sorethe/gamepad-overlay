using System.Windows;
using System.Windows.Media;
using GamepadOverlay.Core;

namespace GamepadOverlay.App.Controls;

/// <summary>Vertical 0-100% bar that fills from the bottom up.</summary>
public sealed class VerticalLevelBar : FrameworkElement
{
    private static readonly Pen OutlinePen = CreatePen(Color.FromArgb(32, 255, 255, 255), 1.0);

    public static readonly DependencyProperty ValueProperty = DependencyProperty.Register(
        nameof(Value),
        typeof(double),
        typeof(VerticalLevelBar),
        new FrameworkPropertyMetadata(
            0.0,
            FrameworkPropertyMetadataOptions.AffectsRender,
            null,
            static (_, baseValue) => InputNormalization.ClampPercent((double)baseValue)));

    public static readonly DependencyProperty AccentBrushProperty = DependencyProperty.Register(
        nameof(AccentBrush),
        typeof(Brush),
        typeof(VerticalLevelBar),
        new FrameworkPropertyMetadata(Brushes.White, FrameworkPropertyMetadataOptions.AffectsRender));

    public static readonly DependencyProperty TrackBrushProperty = DependencyProperty.Register(
        nameof(TrackBrush),
        typeof(Brush),
        typeof(VerticalLevelBar),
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

        double radius = Math.Min(width * 0.5, 9.0);
        drawingContext.DrawRoundedRectangle(
            TrackBrush,
            OutlinePen,
            new Rect(0, 0, width, height),
            radius,
            radius);

        double fillHeight = height * Value / 100.0;
        if (fillHeight < 0.75)
        {
            return;
        }

        double fillRadius = Math.Min(radius, fillHeight * 0.5);
        drawingContext.DrawRoundedRectangle(
            AccentBrush,
            null,
            new Rect(0, height - fillHeight, width, fillHeight),
            fillRadius,
            fillRadius);
    }

    private static Pen CreatePen(Color color, double thickness)
    {
        var brush = new SolidColorBrush(color);
        brush.Freeze();
        var pen = new Pen(brush, thickness);
        pen.Freeze();
        return pen;
    }
}
