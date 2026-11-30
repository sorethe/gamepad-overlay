using GamepadOverlay.Core;
using GamepadOverlay.Core.Telemetry;
using Xunit;

namespace GamepadOverlay.Tests;

public class TelemetryGraphDataTests
{
    private static TelemetrySample Sample(double time, bool connected = true) =>
        new(time, connected, 0.0, 0.0, 0.0, 0.0, 0.0, 0.0, GamepadButtons.None, 0);

    [Fact]
    public void HasSamplesInWindow_ZeroEndWithSampleAtZero_IsRenderable()
    {
        Assert.True(TelemetryGraphData.HasSamplesInWindow([Sample(0.0)], 15.0, 0.0));
    }

    [Fact]
    public void HasSamplesInWindow_NoSamples_IsEmpty()
    {
        Assert.False(TelemetryGraphData.HasSamplesInWindow([], 15.0, 0.0));
    }

    [Fact]
    public void HasSamplesInWindow_DisconnectedSamplesOnly_IsEmpty()
    {
        Assert.False(TelemetryGraphData.HasSamplesInWindow(
            [Sample(0.0, connected: false)],
            15.0,
            0.0));
    }

    [Fact]
    public void HasSamplesInWindow_SampleOutsideWindow_IsEmpty()
    {
        Assert.False(TelemetryGraphData.HasSamplesInWindow([Sample(20.0)], 5.0, 0.0));
    }

    [Fact]
    public void WindowFraction_ZeroEndSample_SitsAtRightEdge()
    {
        Assert.Equal(1.0, TelemetryGraphData.WindowFraction(0.0, -15.0, 15.0), 9);
    }

    [Theory]
    [InlineData(0.0, 0.0)]
    [InlineData(5.0, 0.5)]
    [InlineData(10.0, 1.0)]
    public void WindowFraction_MapsSamplesAcrossWindow(double time, double expected)
    {
        Assert.Equal(expected, TelemetryGraphData.WindowFraction(time, 0.0, 10.0), 9);
    }

    [Fact]
    public void HasSamplesInWindow_LiveTail_IsRenderable()
    {
        Assert.True(TelemetryGraphData.HasSamplesInWindow(
            [Sample(9.0), Sample(10.0)],
            15.0,
            10.0));
    }
}
