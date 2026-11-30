namespace GamepadOverlay.Core.Telemetry;

/// <summary>
/// Vertical scale shared by the unified live graph. Steering uses the signed
/// -100..+100 range, while throttle and brake are non-negative percentages
/// that rise from the same zero line. Keeping the mapping here makes the
/// graph and its tests use one honest definition.
/// </summary>
public static class TelemetryGraphScale
{
    public const double Minimum = -100.0;
    public const double Maximum = 100.0;
    public const double Zero = 0.0;
    public const double PedalMaximum = 100.0;

    /// <summary>Clamps a value into the graph range; non-finite input maps to zero.</summary>
    public static double Clamp(double value) =>
        double.IsFinite(value) ? Math.Clamp(value, Minimum, Maximum) : Zero;

    /// <summary>
    /// Position within the axis, where 0 is the bottom, 0.5 is the zero line
    /// and 1 is the top.
    /// </summary>
    public static double Fraction(double value) =>
        (Clamp(value) - Minimum) / (Maximum - Minimum);

    /// <summary>
    /// Derived combined pedal trace: throttle plus brake, clamped to 0-100.
    /// </summary>
    public static double CombinedPedalPercent(double throttlePercent, double brakePercent) =>
        Math.Min(
            PedalMaximum,
            InputNormalization.ClampPercent(throttlePercent) +
            InputNormalization.ClampPercent(brakePercent));
}
