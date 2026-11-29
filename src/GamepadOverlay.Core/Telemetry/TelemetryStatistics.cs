namespace GamepadOverlay.Core.Telemetry;

/// <summary>
/// Aggregate statistics for a telemetry session. Only connected samples are
/// considered. Every property is zero for empty input, so consumers never see
/// NaN or division-by-zero artifacts.
/// </summary>
public sealed record TelemetryStatistics
{
    /// <summary>Number of connected samples analyzed.</summary>
    public int SampleCount { get; init; }

    /// <summary>Sum of per-sample time deltas, each clamped to 0-1 seconds.</summary>
    public double DurationSeconds { get; init; }

    public double AverageThrottle { get; init; }

    public double MaxThrottle { get; init; }

    public double AverageBrake { get; init; }

    public double MaxBrake { get; init; }

    public double AverageSteeringMagnitude { get; init; }

    public double MaxSteeringMagnitude { get; init; }

    /// <summary>Count of steering sign reversals after magnitude exceeded 10%.</summary>
    public int SteeringDirectionChanges { get; init; }

    public double SteeringCorrectionsPerMinute { get; init; }

    public double ThrottleStandardDeviation { get; init; }

    public double BrakeStandardDeviation { get; init; }

    /// <summary>100 minus throttle standard deviation, clamped to 0-100.</summary>
    public double ThrottleConsistency { get; init; }

    /// <summary>100 minus brake standard deviation, clamped to 0-100.</summary>
    public double BrakeConsistency { get; init; }

    /// <summary>Time with brake at or above 5%.</summary>
    public double BrakeDurationSeconds { get; init; }

    /// <summary>Time with throttle and brake both at or above 5%.</summary>
    public double SimultaneousPedalDurationSeconds { get; init; }

    public double SimultaneousPedalPercent { get; init; }

    /// <summary>Mean absolute frame-to-frame change across the three main inputs.</summary>
    public double InputVariability { get; init; }

    public double ThrottleRange { get; init; }

    public double BrakeRange { get; init; }

    /// <summary>Number of samples where at least one new button was pressed.</summary>
    public int ButtonPressCount { get; init; }
}
