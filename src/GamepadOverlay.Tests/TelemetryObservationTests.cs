using GamepadOverlay.Core;
using GamepadOverlay.Core.Telemetry;
using Xunit;

namespace GamepadOverlay.Tests;

public class TelemetryObservationTests
{
    private static TelemetrySample Sample(
        double time,
        double throttle = 0.0,
        double brake = 0.0,
        double steering = 0.0) =>
        new(time, true, throttle, brake, steering, 0.0, 0.0, 0.0, GamepadButtons.None, 0);

    private static IReadOnlyList<TelemetryObservation> Analyze(List<TelemetrySample> samples)
    {
        TelemetryStatistics statistics = TelemetryAnalytics.Calculate(samples);
        return TelemetryObservations.Analyze(samples, statistics);
    }

    private static bool Has(
        IReadOnlyList<TelemetryObservation> observations,
        ObservationKind kind) =>
        observations.Any(observation => observation.Kind == kind);

    [Fact]
    public void FrequentSteeringChanges_Positive()
    {
        var samples = new List<TelemetrySample>();
        for (int i = 0; i <= 8; i++)
        {
            double steering = i == 0 ? 0.0 : i % 2 == 0 ? -20.0 : 20.0;
            samples.Add(Sample(i * 0.25, steering: steering));
        }

        IReadOnlyList<TelemetryObservation> observations = Analyze(samples);

        Assert.True(Has(observations, ObservationKind.FrequentSteeringChanges));
        TelemetryObservation observation = observations.First(o => o.Kind == ObservationKind.FrequentSteeringChanges);
        Assert.Equal(0.0, observation.TimeSeconds);
        Assert.Equal(2.0, observation.DurationSeconds, 9);
    }

    [Fact]
    public void FrequentSteeringChanges_Negative()
    {
        var samples = new List<TelemetrySample>();
        for (int i = 0; i <= 8; i++)
        {
            samples.Add(Sample(i * 0.25, steering: 20.0));
        }

        Assert.False(Has(Analyze(samples), ObservationKind.FrequentSteeringChanges));
    }

    [Fact]
    public void ThrottleVariation_PositiveAndNegative()
    {
        var varying = new List<TelemetrySample>();
        for (int i = 0; i <= 10; i++)
        {
            varying.Add(Sample(i * 0.1, throttle: i % 2 == 0 ? 0.0 : 100.0));
        }

        Assert.True(Has(Analyze(varying), ObservationKind.ThrottleVariation));

        var constant = new List<TelemetrySample>();
        for (int i = 0; i <= 10; i++)
        {
            constant.Add(Sample(i * 0.1, throttle: 50.0));
        }

        Assert.False(Has(Analyze(constant), ObservationKind.ThrottleVariation));
    }

    [Fact]
    public void SimultaneousPedals_PositiveAndNegative()
    {
        var longOverlap = new List<TelemetrySample>();
        for (int i = 0; i <= 11; i++)
        {
            longOverlap.Add(Sample(i * 0.1, throttle: 50.0, brake: 50.0));
        }

        Assert.True(Has(Analyze(longOverlap), ObservationKind.SimultaneousPedals));

        var shortOverlap = new List<TelemetrySample>();
        for (int i = 0; i <= 4; i++)
        {
            shortOverlap.Add(Sample(i * 0.1, throttle: 50.0, brake: 50.0));
        }

        Assert.False(Has(Analyze(shortOverlap), ObservationKind.SimultaneousPedals));
    }

    [Fact]
    public void AbruptSteering_PositiveAndNegative()
    {
        var abrupt = new List<TelemetrySample>
        {
            Sample(0.0, steering: 0.0),
            Sample(0.05, steering: 50.0),
        };

        IReadOnlyList<TelemetryObservation> observations = Analyze(abrupt);
        TelemetryObservation observation = Assert.Single(observations, o => o.Kind == ObservationKind.AbruptSteering);
        Assert.Equal(0.0, observation.TimeSeconds);
        Assert.Equal(0.05, observation.DurationSeconds, 9);

        var smallChange = new List<TelemetrySample>
        {
            Sample(0.0, steering: 0.0),
            Sample(0.05, steering: 20.0),
        };
        Assert.False(Has(Analyze(smallChange), ObservationKind.AbruptSteering));

        var slowChange = new List<TelemetrySample>
        {
            Sample(0.0, steering: 0.0),
            Sample(0.5, steering: 50.0),
        };
        Assert.False(Has(Analyze(slowChange), ObservationKind.AbruptSteering));
    }

    [Fact]
    public void SustainedInput_PositiveAndNegative()
    {
        var sustained = new List<TelemetrySample>
        {
            Sample(0.0, throttle: 85.0),
            Sample(1.0, throttle: 85.0),
            Sample(2.0, throttle: 85.0),
            Sample(3.1, throttle: 85.0),
        };

        Assert.True(Has(Analyze(sustained), ObservationKind.SustainedInput));

        var shortRun = new List<TelemetrySample>
        {
            Sample(0.0, throttle: 85.0),
            Sample(1.0, throttle: 85.0),
            Sample(2.0, throttle: 85.0),
        };
        Assert.False(Has(Analyze(shortRun), ObservationKind.SustainedInput));
    }

    [Fact]
    public void Observation_ExposesDescriptionSignalsAndRationale()
    {
        var samples = new List<TelemetrySample>
        {
            Sample(0.0, throttle: 0.0),
            Sample(1.0, throttle: 100.0),
        };

        IReadOnlyList<TelemetryObservation> observations = Analyze(samples);
        TelemetryObservation observation = Assert.Single(observations);

        Assert.Equal(ObservationKind.ThrottleVariation, observation.Kind);
        Assert.False(string.IsNullOrWhiteSpace(observation.Title));
        Assert.False(string.IsNullOrWhiteSpace(observation.Description));
        Assert.False(string.IsNullOrWhiteSpace(observation.WhyItMatters));
        Assert.NotEmpty(observation.Signals);
        Assert.True(observation.DurationSeconds >= 0.0);
    }

    [Fact]
    public void EmptyInput_ProducesNoObservations()
    {
        IReadOnlyList<TelemetryObservation> observations = Analyze([]);

        Assert.Empty(observations);
    }

    [Fact]
    public void Analyze_IsDeterministicAndBounded()
    {
        var samples = new List<TelemetrySample>();
        for (int i = 0; i <= 8; i++)
        {
            double steering = i == 0 ? 0.0 : i % 2 == 0 ? -90.0 : 90.0;
            samples.Add(Sample(i * 0.25, throttle: i % 2 == 0 ? 0.0 : 100.0, steering: steering));
        }

        TelemetryStatistics statistics = TelemetryAnalytics.Calculate(samples);
        IReadOnlyList<TelemetryObservation> first = TelemetryObservations.Analyze(samples, statistics);
        IReadOnlyList<TelemetryObservation> second = TelemetryObservations.Analyze(samples, statistics);

        Assert.True(first.Count <= TelemetryObservations.MaxObservations);
        Assert.Equal(first.Select(o => o.Kind), second.Select(o => o.Kind));
        Assert.Equal(first.Select(o => o.TimeSeconds), second.Select(o => o.TimeSeconds));
    }
}
