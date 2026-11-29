using GamepadOverlay.Core;
using GamepadOverlay.Core.Telemetry;
using Xunit;

namespace GamepadOverlay.Tests;

public class TelemetryAnalyticsTests
{
    private static TelemetrySample Sample(
        double time,
        double throttle,
        double brake,
        double steering,
        GamepadButtons buttons = GamepadButtons.None,
        bool connected = true) =>
        new(time, connected, throttle, brake, steering, 0.0, 0.0, 0.0, buttons, 0);

    private static List<TelemetrySample> Fixture() =>
    [
        Sample(0.0, 0.0, 0.0, 0.0),
        Sample(0.25, 20.0, 10.0, 20.0, GamepadButtons.A),
        Sample(0.5, 40.0, 0.0, -20.0, GamepadButtons.A),
        Sample(0.75, 60.0, 10.0, 20.0, GamepadButtons.A | GamepadButtons.B),
        Sample(1.0, 80.0, 0.0, -20.0),
    ];

    [Fact]
    public void Calculate_KnownFixture_MatchesExpectedValues()
    {
        TelemetryStatistics stats = TelemetryAnalytics.Calculate(Fixture());

        Assert.Equal(5, stats.SampleCount);
        Assert.Equal(1.0, stats.DurationSeconds, 6);
        Assert.Equal(40.0, stats.AverageThrottle, 6);
        Assert.Equal(80.0, stats.MaxThrottle, 6);
        Assert.Equal(4.0, stats.AverageBrake, 6);
        Assert.Equal(10.0, stats.MaxBrake, 6);
        Assert.Equal(16.0, stats.AverageSteeringMagnitude, 6);
        Assert.Equal(20.0, stats.MaxSteeringMagnitude, 6);
        Assert.Equal(3, stats.SteeringDirectionChanges);
        Assert.Equal(180.0, stats.SteeringCorrectionsPerMinute, 6);
        Assert.Equal(28.284271, stats.ThrottleStandardDeviation, 5);
        Assert.Equal(4.898979, stats.BrakeStandardDeviation, 5);
        Assert.Equal(71.715729, stats.ThrottleConsistency, 5);
        Assert.Equal(95.101021, stats.BrakeConsistency, 5);
        Assert.Equal(0.5, stats.BrakeDurationSeconds, 6);
        Assert.Equal(0.5, stats.SimultaneousPedalDurationSeconds, 6);
        Assert.Equal(50.0, stats.SimultaneousPedalPercent, 6);
        Assert.Equal(21.666667, stats.InputVariability, 5);
        Assert.Equal(80.0, stats.ThrottleRange, 6);
        Assert.Equal(10.0, stats.BrakeRange, 6);
        Assert.Equal(2, stats.ButtonPressCount);
    }

    [Fact]
    public void Calculate_IgnoresDisconnectedSamples()
    {
        var samples = new List<TelemetrySample>(Fixture())
        {
            Sample(2.0, 100.0, 100.0, 100.0, GamepadButtons.A, connected: false),
        };

        TelemetryStatistics stats = TelemetryAnalytics.Calculate(samples);

        Assert.Equal(5, stats.SampleCount);
        Assert.Equal(1.0, stats.DurationSeconds, 6);
        Assert.Equal(80.0, stats.MaxThrottle, 6);
    }

    [Fact]
    public void Calculate_ClampsTimeDeltasToAtMostOneSecond()
    {
        var samples = new List<TelemetrySample>
        {
            Sample(0.0, 0.0, 0.0, 0.0),
            Sample(10.0, 0.0, 100.0, 0.0),
            Sample(10.5, 0.0, 100.0, 0.0),
        };

        TelemetryStatistics stats = TelemetryAnalytics.Calculate(samples);

        Assert.Equal(1.5, stats.DurationSeconds, 6);
        Assert.Equal(1.5, stats.BrakeDurationSeconds, 6);
        Assert.Equal(0.0, stats.SimultaneousPedalPercent);
    }

    [Fact]
    public void Calculate_NegativeDeltasContributeZero()
    {
        var samples = new List<TelemetrySample>
        {
            Sample(1.0, 0.0, 0.0, 0.0),
            Sample(0.5, 0.0, 0.0, 0.0),
        };

        TelemetryStatistics stats = TelemetryAnalytics.Calculate(samples);

        Assert.Equal(0.0, stats.DurationSeconds);
        Assert.Equal(0.0, stats.SimultaneousPedalPercent);
        Assert.Equal(0.0, stats.SteeringCorrectionsPerMinute);
    }

    [Fact]
    public void Calculate_EmptyInputReturnsZeros()
    {
        TelemetryStatistics stats = TelemetryAnalytics.Calculate(Array.Empty<TelemetrySample>());

        Assert.Equal(0, stats.SampleCount);
        Assert.Equal(0.0, stats.DurationSeconds);
        Assert.Equal(0.0, stats.AverageThrottle);
        Assert.Equal(0.0, stats.ThrottleConsistency);
        Assert.Equal(0.0, stats.SimultaneousPedalPercent);
        Assert.Equal(0, stats.ButtonPressCount);
        Assert.False(double.IsNaN(stats.ThrottleStandardDeviation));
        Assert.False(double.IsNaN(stats.SteeringCorrectionsPerMinute));
    }

    [Fact]
    public void Calculate_ButtonPressCountsRisingEdges()
    {
        var samples = new List<TelemetrySample>
        {
            Sample(0.0, 0, 0, 0),
            Sample(1.0, 0, 0, 0, GamepadButtons.A),
            Sample(2.0, 0, 0, 0, GamepadButtons.A),
            Sample(3.0, 0, 0, 0, GamepadButtons.A | GamepadButtons.B),
            Sample(4.0, 0, 0, 0, GamepadButtons.None),
        };

        Assert.Equal(2, TelemetryAnalytics.Calculate(samples).ButtonPressCount);
    }
}
