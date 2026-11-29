using System.Windows;

namespace GamepadOverlay.App;

internal static class ScreenPlacement
{
    public static (double X, double Y) Clamp(double x, double y, double width, double height)
    {
        double virtualLeft = SystemParameters.VirtualScreenLeft;
        double virtualTop = SystemParameters.VirtualScreenTop;
        double virtualWidth = SystemParameters.VirtualScreenWidth;
        double virtualHeight = SystemParameters.VirtualScreenHeight;

        if (virtualWidth <= 0 || virtualHeight <= 0 ||
            !double.IsFinite(virtualLeft) || !double.IsFinite(virtualTop))
        {
            return (x, y);
        }

        double effectiveWidth = Math.Min(width, virtualWidth);
        double effectiveHeight = Math.Min(height, virtualHeight);
        double maxX = virtualLeft + virtualWidth - effectiveWidth;
        double maxY = virtualTop + virtualHeight - effectiveHeight;

        return (
            Math.Clamp(x, virtualLeft, Math.Max(virtualLeft, maxX)),
            Math.Clamp(y, virtualTop, Math.Max(virtualTop, maxY)));
    }

    public static (double X, double Y) BottomRight(double width, double height, double margin = 24.0)
    {
        Rect workArea = SystemParameters.WorkArea;
        return (workArea.Right - width - margin, workArea.Bottom - height - margin);
    }
}
