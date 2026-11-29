using System.Globalization;

namespace GamepadOverlay.Core;

/// <summary>Stable, culture-independent text for the overlay.</summary>
public static class ValueFormat
{
    public static string Percent(double value)
    {
        int rounded = (int)Math.Round(
            InputNormalization.ClampPercent(value),
            MidpointRounding.AwayFromZero);
        return rounded.ToString(CultureInfo.InvariantCulture) + "%";
    }

    /// <summary>
    /// Formats steering as "← 42%", "0%" or "42% →". Values are already in the
    /// -100..100 range; out-of-range input is clamped.
    /// </summary>
    public static string Steering(double value)
    {
        double clamped = InputNormalization.ClampSteering(value);
        int magnitude = (int)Math.Round(Math.Abs(clamped), MidpointRounding.AwayFromZero);

        if (magnitude == 0)
        {
            return "0%";
        }

        string number = magnitude.ToString(CultureInfo.InvariantCulture) + "%";
        return clamped < 0 ? "← " + number : number + " →";
    }
}
