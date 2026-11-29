namespace GamepadOverlay.Core;

/// <summary>Pure conversions from raw XInput values to display percentages.</summary>
public static class InputNormalization
{
    public static double TriggerPercent(byte value) => ClampPercent(value * 100.0 / 255.0);

    /// <summary>
    /// Signed stick position in percent. Center maps to 0, full left to -100
    /// and full right to +100. The two directions have slightly different raw
    /// ranges, so each side is normalized against its own endpoint.
    /// </summary>
    public static double StickXPercent(short value)
    {
        double divisor = value >= 0 ? short.MaxValue : 32768.0;
        return ClampSteering(value * 100.0 / divisor);
    }

    /// <summary>
    /// Signed vertical stick position in percent. Center maps to 0, the
    /// negative endpoint to -100 and the positive endpoint to +100, using the
    /// same per-side normalization as <see cref="StickXPercent"/>.
    /// </summary>
    public static double StickYPercent(short value) => StickXPercent(value);

    public static double ClampPercent(double value)
        => double.IsFinite(value) ? Math.Clamp(value, 0.0, 100.0) : 0.0;

    public static double ClampSteering(double value)
        => double.IsFinite(value) ? Math.Clamp(value, -100.0, 100.0) : 0.0;
}
