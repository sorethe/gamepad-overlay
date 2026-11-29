using GamepadOverlay.Core;
using GamepadOverlay.Core.Telemetry;
using Xunit;

namespace GamepadOverlay.Tests;

public class TelemetryHistoryTests
{
    private static TelemetrySample Sample(double time) =>
        new(time, true, 0.0, 0.0, 0.0, 0.0, 0.0, 0.0, GamepadButtons.None, 0);

    [Fact]
    public void Capacity_IsClampedToSupportedRange()
    {
        Assert.Equal(100, new TelemetryHistory(1).Capacity);
        Assert.Equal(60000, new TelemetryHistory(int.MaxValue).Capacity);
        Assert.Equal(5000, new TelemetryHistory(5000).Capacity);
    }

    [Fact]
    public void Add_BeyondCapacity_OverwritesOldest()
    {
        var history = new TelemetryHistory(100);
        for (int i = 0; i < 150; i++)
        {
            history.Add(Sample(i));
        }

        Assert.Equal(100, history.Count);
        Assert.Equal(149.0, history.Latest?.TimeSeconds);

        TelemetrySample[] snapshot = history.Snapshot();
        Assert.Equal(100, snapshot.Length);
        Assert.Equal(50.0, snapshot[0].TimeSeconds);
        Assert.Equal(149.0, snapshot[^1].TimeSeconds);
    }

    [Fact]
    public void Snapshot_WindowReturnsSamplesNearLatest()
    {
        var history = new TelemetryHistory(100);
        for (int i = 0; i < 10; i++)
        {
            history.Add(Sample(i));
        }

        TelemetrySample[] snapshot = history.Snapshot(2.5);
        Assert.Equal(3, snapshot.Length);
        Assert.Equal(7.0, snapshot[0].TimeSeconds);
        Assert.Equal(9.0, snapshot[^1].TimeSeconds);
    }

    [Theory]
    [InlineData(double.NaN, 0)]
    [InlineData(-1.0, 0)]
    [InlineData(0.0, 1)]
    public void Snapshot_InvalidOrZeroWindow(double window, int expectedCount)
    {
        var history = new TelemetryHistory(100);
        for (int i = 0; i < 10; i++)
        {
            history.Add(Sample(i));
        }

        Assert.Equal(expectedCount, history.Snapshot(window).Length);
    }

    [Fact]
    public void Snapshot_InfiniteWindowReturnsAll()
    {
        var history = new TelemetryHistory(100);
        history.Add(Sample(1));
        history.Add(Sample(2));

        Assert.Equal(2, history.Snapshot(double.PositiveInfinity).Length);
    }

    [Fact]
    public void EmptyHistory_HasNoLatestAndEmptySnapshots()
    {
        var history = new TelemetryHistory();

        Assert.Null(history.Latest);
        Assert.Empty(history.Snapshot());
        Assert.Empty(history.Snapshot(10.0));
    }

    [Fact]
    public void Clear_RemovesAllSamples()
    {
        var history = new TelemetryHistory(100);
        history.Add(Sample(1));
        history.Add(Sample(2));

        history.Clear();

        Assert.Equal(0, history.Count);
        Assert.Null(history.Latest);
    }
}
