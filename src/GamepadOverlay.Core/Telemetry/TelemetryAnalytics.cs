namespace GamepadOverlay.Core.Telemetry;

/// <summary>
/// Deterministic statistics over recorded telemetry samples. The calculation
/// is a pure function of its input: no controller access, timers or state.
/// Only connected, finite samples participate.
/// </summary>
public static class TelemetryAnalytics
{
    public const double PedalActiveThreshold = 5.0;
    public const double SteeringSignThreshold = 10.0;

    /// <summary>Calculates aggregate statistics; empty input yields a zeroed result.</summary>
    public static TelemetryStatistics Calculate(IReadOnlyList<TelemetrySample> samples)
    {
        ArgumentNullException.ThrowIfNull(samples);
        List<TelemetrySample> connected = CollectConnected(samples);
        int count = connected.Count;
        if (count == 0)
        {
            return new TelemetryStatistics();
        }

        double sumThrottle = 0.0;
        double sumBrake = 0.0;
        double sumSteeringMagnitude = 0.0;
        double maxThrottle = 0.0;
        double minThrottle = 100.0;
        double maxBrake = 0.0;
        double minBrake = 100.0;
        double maxSteeringMagnitude = 0.0;

        int steeringSign = 0;
        int steeringChanges = 0;

        foreach (TelemetrySample sample in connected)
        {
            double steeringMagnitude = Math.Abs(sample.SteeringPercent);

            sumThrottle += sample.ThrottlePercent;
            sumBrake += sample.BrakePercent;
            sumSteeringMagnitude += steeringMagnitude;
            maxThrottle = Math.Max(maxThrottle, sample.ThrottlePercent);
            minThrottle = Math.Min(minThrottle, sample.ThrottlePercent);
            maxBrake = Math.Max(maxBrake, sample.BrakePercent);
            minBrake = Math.Min(minBrake, sample.BrakePercent);
            maxSteeringMagnitude = Math.Max(maxSteeringMagnitude, steeringMagnitude);

            if (steeringMagnitude > SteeringSignThreshold)
            {
                int sign = Math.Sign(sample.SteeringPercent);
                if (steeringSign != 0 && sign != steeringSign)
                {
                    steeringChanges++;
                }

                steeringSign = sign;
            }
        }

        double averageThrottle = sumThrottle / count;
        double averageBrake = sumBrake / count;

        double duration = 0.0;
        double brakeDuration = 0.0;
        double simultaneousDuration = 0.0;
        double variabilitySum = 0.0;
        int variabilityPairs = 0;

        for (int i = 1; i < count; i++)
        {
            double delta = ClampedDelta(connected[i], connected[i - 1]);
            duration += delta;

            if (connected[i].BrakePercent >= PedalActiveThreshold)
            {
                brakeDuration += delta;
            }

            if (connected[i].ThrottlePercent >= PedalActiveThreshold &&
                connected[i].BrakePercent >= PedalActiveThreshold)
            {
                simultaneousDuration += delta;
            }

            variabilitySum +=
                (Math.Abs(connected[i].ThrottlePercent - connected[i - 1].ThrottlePercent) +
                 Math.Abs(connected[i].BrakePercent - connected[i - 1].BrakePercent) +
                 Math.Abs(connected[i].SteeringPercent - connected[i - 1].SteeringPercent)) / 3.0;
            variabilityPairs++;
        }

        double throttleStandardDeviation = StandardDeviation(connected, averageThrottle, static s => s.ThrottlePercent);
        double brakeStandardDeviation = StandardDeviation(connected, averageBrake, static s => s.BrakePercent);

        return new TelemetryStatistics
        {
            SampleCount = count,
            DurationSeconds = duration,
            AverageThrottle = averageThrottle,
            MaxThrottle = maxThrottle,
            AverageBrake = averageBrake,
            MaxBrake = maxBrake,
            AverageSteeringMagnitude = sumSteeringMagnitude / count,
            MaxSteeringMagnitude = maxSteeringMagnitude,
            SteeringDirectionChanges = steeringChanges,
            SteeringCorrectionsPerMinute = duration > 0.0
                ? steeringChanges / (duration / 60.0)
                : 0.0,
            ThrottleStandardDeviation = throttleStandardDeviation,
            BrakeStandardDeviation = brakeStandardDeviation,
            ThrottleConsistency = Math.Clamp(100.0 - throttleStandardDeviation, 0.0, 100.0),
            BrakeConsistency = Math.Clamp(100.0 - brakeStandardDeviation, 0.0, 100.0),
            BrakeDurationSeconds = brakeDuration,
            SimultaneousPedalDurationSeconds = simultaneousDuration,
            SimultaneousPedalPercent = duration > 0.0
                ? Math.Clamp(simultaneousDuration / duration * 100.0, 0.0, 100.0)
                : 0.0,
            InputVariability = variabilityPairs > 0 ? variabilitySum / variabilityPairs : 0.0,
            ThrottleRange = maxThrottle - minThrottle,
            BrakeRange = maxBrake - minBrake,
            ButtonPressCount = CountButtonPresses(connected),
        };
    }

    internal static List<TelemetrySample> CollectConnected(IReadOnlyList<TelemetrySample> samples)
    {
        var connected = new List<TelemetrySample>(samples.Count);
        foreach (TelemetrySample sample in samples)
        {
            if (sample.Connected && sample.IsFinite)
            {
                connected.Add(sample);
            }
        }

        return connected;
    }

    internal static double ClampedDelta(TelemetrySample current, TelemetrySample previous)
    {
        double delta = current.TimeSeconds - previous.TimeSeconds;
        return delta <= 0.0 ? 0.0 : Math.Min(delta, 1.0);
    }

    private static double StandardDeviation(
        List<TelemetrySample> samples,
        double mean,
        Func<TelemetrySample, double> selector)
    {
        if (samples.Count == 0)
        {
            return 0.0;
        }

        double sum = 0.0;
        foreach (TelemetrySample sample in samples)
        {
            double difference = selector(sample) - mean;
            sum += difference * difference;
        }

        return Math.Sqrt(sum / samples.Count);
    }

    private static int CountButtonPresses(List<TelemetrySample> samples)
    {
        int presses = 0;
        GamepadButtons previous = GamepadButtons.None;
        foreach (TelemetrySample sample in samples)
        {
            GamepadButtons rising = (GamepadButtons)(sample.Buttons & ~previous);
            if (rising != GamepadButtons.None)
            {
                presses++;
            }

            previous = sample.Buttons;
        }

        return presses;
    }
}