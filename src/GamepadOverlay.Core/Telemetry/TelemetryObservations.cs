using System.Globalization;

namespace GamepadOverlay.Core.Telemetry;

/// <summary>
/// Derives at most twelve deterministic observations from a recorded session.
/// Every rule is data-driven and reports approximate timing plus the signals
/// that triggered it; an unremarkable session returns an empty list.
/// </summary>
public static class TelemetryObservations
{
    public const int MaxObservations = 12;
    public const double SustainedThresholdPercent = 80.0;
    public const double SustainedMinimumSeconds = 3.0;
    public const double AbruptSteeringDeltaPercent = 30.0;
    public const double AbruptSteeringWindowSeconds = 0.1;

    /// <summary>Analyzes samples and precomputed statistics.</summary>
    public static IReadOnlyList<TelemetryObservation> Analyze(
        IReadOnlyList<TelemetrySample> samples,
        TelemetryStatistics statistics)
    {
        ArgumentNullException.ThrowIfNull(samples);
        ArgumentNullException.ThrowIfNull(statistics);

        List<TelemetrySample> connected = TelemetryAnalytics.CollectConnected(samples);
        if (connected.Count == 0)
        {
            return [];
        }

        var observations = new List<TelemetryObservation>(5);
        double sessionStart = connected[0].TimeSeconds;
        double sessionDuration = statistics.DurationSeconds;

        AddSteeringChangeObservation(observations, statistics, sessionStart, sessionDuration);
        AddThrottleVariationObservation(observations, statistics, sessionStart, sessionDuration);
        AddSimultaneousPedalObservation(observations, connected, statistics);
        AddAbruptSteeringObservation(observations, connected);
        AddSustainedInputObservation(observations, connected);

        return observations.Count <= MaxObservations
            ? observations
            : observations.GetRange(0, MaxObservations);
    }

    private static void AddSteeringChangeObservation(
        List<TelemetryObservation> observations,
        TelemetryStatistics statistics,
        double sessionStart,
        double sessionDuration)
    {
        if (statistics.SteeringDirectionChanges < 6 ||
            statistics.SteeringCorrectionsPerMinute < 10.0)
        {
            return;
        }

        observations.Add(new TelemetryObservation
        {
            Kind = ObservationKind.FrequentSteeringChanges,
            Title = "Frequent steering changes",
            Description = string.Create(
                CultureInfo.InvariantCulture,
                $"{statistics.SteeringDirectionChanges} steering direction changes were recorded at {statistics.SteeringCorrectionsPerMinute:0.0} corrections per minute.") ,
            WhyItMatters = "Frequent reversals can make steering input hard to review; the trace shows where each direction change occurred.",
            Signals =
            [
                string.Create(CultureInfo.InvariantCulture, $"Direction changes: {statistics.SteeringDirectionChanges}"),
                string.Create(CultureInfo.InvariantCulture, $"Corrections per minute: {statistics.SteeringCorrectionsPerMinute:0.0}"),
                string.Create(CultureInfo.InvariantCulture, $"Recorded duration: {sessionDuration:0.0} s"),
            ],
            TimeSeconds = sessionStart,
            DurationSeconds = sessionDuration,
        });
    }

    private static void AddThrottleVariationObservation(
        List<TelemetryObservation> observations,
        TelemetryStatistics statistics,
        double sessionStart,
        double sessionDuration)
    {
        if (statistics.ThrottleStandardDeviation < 20.0 && statistics.ThrottleRange < 60.0)
        {
            return;
        }

        observations.Add(new TelemetryObservation
        {
            Kind = ObservationKind.ThrottleVariation,
            Title = "Large throttle variation",
            Description = string.Create(
                CultureInfo.InvariantCulture,
                $"Throttle varied with a standard deviation of {statistics.ThrottleStandardDeviation:0.0}% and a range of {statistics.ThrottleRange:0.0}%."),
            WhyItMatters = "Large swings in throttle may be intentional, but reviewing them can make the intent behind the input easier to see.",
            Signals =
            [
                string.Create(CultureInfo.InvariantCulture, $"Throttle standard deviation: {statistics.ThrottleStandardDeviation:0.0}%"),
                string.Create(CultureInfo.InvariantCulture, $"Throttle range: {statistics.ThrottleRange:0.0}%"),
                string.Create(CultureInfo.InvariantCulture, $"Recorded duration: {sessionDuration:0.0} s"),
            ],
            TimeSeconds = sessionStart,
            DurationSeconds = sessionDuration,
        });
    }

    private static void AddSimultaneousPedalObservation(
        List<TelemetryObservation> observations,
        List<TelemetrySample> connected,
        TelemetryStatistics statistics)
    {
        if (statistics.SimultaneousPedalPercent < 5.0 ||
            statistics.SimultaneousPedalDurationSeconds < 1.0)
        {
            return;
        }

        double firstStart = double.NaN;
        int segments = 0;
        bool wasActive = false;

        foreach (TelemetrySample sample in connected)
        {
            bool active = sample.ThrottlePercent >= TelemetryAnalytics.PedalActiveThreshold &&
                sample.BrakePercent >= TelemetryAnalytics.PedalActiveThreshold;
            if (active && !wasActive)
            {
                segments++;
                if (double.IsNaN(firstStart))
                {
                    firstStart = sample.TimeSeconds;
                }
            }

            wasActive = active;
        }

        if (double.IsNaN(firstStart) || segments == 0)
        {
            return;
        }

        observations.Add(new TelemetryObservation
        {
            Kind = ObservationKind.SimultaneousPedals,
            Title = "Repeated simultaneous pedals",
            Description = string.Create(
                CultureInfo.InvariantCulture,
                $"Both pedals were active at the same time for {statistics.SimultaneousPedalDurationSeconds:0.0} s across {segments} interval(s)."),
            WhyItMatters = "Overlapping throttle and brake may be deliberate, but the overlap is easier to judge by reviewing those sections.",
            Signals =
            [
                string.Create(CultureInfo.InvariantCulture, $"Simultaneous time: {statistics.SimultaneousPedalDurationSeconds:0.0} s"),
                string.Create(CultureInfo.InvariantCulture, $"Share of session: {statistics.SimultaneousPedalPercent:0.0}%"),
                string.Create(CultureInfo.InvariantCulture, $"Separate intervals: {segments}"),
            ],
            TimeSeconds = firstStart,
            DurationSeconds = statistics.SimultaneousPedalDurationSeconds,
        });
    }

    private static void AddAbruptSteeringObservation(
        List<TelemetryObservation> observations,
        List<TelemetrySample> connected)
    {
        for (int i = 1; i < connected.Count; i++)
        {
            double elapsed = connected[i].TimeSeconds - connected[i - 1].TimeSeconds;
            if (elapsed <= 0.0 || elapsed > AbruptSteeringWindowSeconds)
            {
                continue;
            }

            double delta = Math.Abs(connected[i].SteeringPercent - connected[i - 1].SteeringPercent);
            if (delta < AbruptSteeringDeltaPercent)
            {
                continue;
            }

            observations.Add(new TelemetryObservation
            {
                Kind = ObservationKind.AbruptSteering,
                Title = "Abrupt steering",
                Description = string.Create(
                    CultureInfo.InvariantCulture,
                    $"Steering changed by {delta:0.0} percentage points within {elapsed:0.00} s."),
                WhyItMatters = "A large steering jump in a short interval is worth checking; the surrounding trace shows the full motion.",
                Signals =
                [
                    string.Create(CultureInfo.InvariantCulture, $"Steering change: {delta:0.0} points"),
                    string.Create(CultureInfo.InvariantCulture, $"Elapsed: {elapsed:0.00} s"),
                    string.Create(CultureInfo.InvariantCulture, $"Steering: {connected[i - 1].SteeringPercent:0.0}% to {connected[i].SteeringPercent:0.0}%"),
                ],
                TimeSeconds = connected[i - 1].TimeSeconds,
                DurationSeconds = elapsed,
            });
            return;
        }
    }

    private static void AddSustainedInputObservation(
        List<TelemetryObservation> observations,
        List<TelemetrySample> connected)
    {
        bool inRun = false;
        double runStart = 0.0;
        double runDuration = 0.0;

        for (int i = 0; i < connected.Count; i++)
        {
            bool active = IsSustained(connected[i]);
            double delta = i == 0 ? 0.0 : TelemetryAnalytics.ClampedDelta(connected[i], connected[i - 1]);

            if (active)
            {
                if (!inRun)
                {
                    inRun = true;
                    runStart = connected[i].TimeSeconds;
                    runDuration = 0.0;
                }
                else
                {
                    runDuration += delta;
                }
            }
            else
            {
                if (inRun && runDuration >= SustainedMinimumSeconds)
                {
                    AddSustainedObservation(observations, connected, runStart, runDuration);
                    return;
                }

                inRun = false;
            }
        }

        if (inRun && runDuration >= SustainedMinimumSeconds)
        {
            AddSustainedObservation(observations, connected, runStart, runDuration);
        }
    }

    private static void AddSustainedObservation(
        List<TelemetryObservation> observations,
        List<TelemetrySample> connected,
        double start,
        double duration)
    {
        double peakThrottle = 0.0;
        double peakBrake = 0.0;
        double peakSteering = 0.0;

        foreach (TelemetrySample sample in connected)
        {
            if (sample.TimeSeconds < start || sample.TimeSeconds > start + duration)
            {
                continue;
            }

            peakThrottle = Math.Max(peakThrottle, sample.ThrottlePercent);
            peakBrake = Math.Max(peakBrake, sample.BrakePercent);
            peakSteering = Math.Max(peakSteering, Math.Abs(sample.SteeringPercent));
        }

        observations.Add(new TelemetryObservation
        {
            Kind = ObservationKind.SustainedInput,
            Title = "Sustained input",
            Description = string.Create(
                CultureInfo.InvariantCulture,
                $"A pedal or steering input stayed near its limit for {duration:0.0} s starting at {start:0.0} s."),
            WhyItMatters = "Long stretches at the same input can be easier to review as one block; the trace shows whether the value moved during that time.",
            Signals =
            [
                string.Create(CultureInfo.InvariantCulture, $"Peak throttle: {peakThrottle:0.0}%"),
                string.Create(CultureInfo.InvariantCulture, $"Peak brake: {peakBrake:0.0}%"),
                string.Create(CultureInfo.InvariantCulture, $"Peak steering magnitude: {peakSteering:0.0}%"),
                string.Create(CultureInfo.InvariantCulture, $"Duration: {duration:0.0} s"),
            ],
            TimeSeconds = start,
            DurationSeconds = duration,
        });
    }

    private static bool IsSustained(TelemetrySample sample) =>
        sample.ThrottlePercent >= SustainedThresholdPercent ||
        sample.BrakePercent >= SustainedThresholdPercent ||
        Math.Abs(sample.SteeringPercent) >= SustainedThresholdPercent;
}