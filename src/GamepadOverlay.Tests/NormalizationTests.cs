using GamepadOverlay.Core;
using Xunit;

namespace GamepadOverlay.Tests;

public class NormalizationTests
{
    [Theory]
    [InlineData((byte)0, 0.0)]
    [InlineData((byte)128, 50.2)]
    [InlineData((byte)255, 100.0)]
    public void TriggerPercent_MatchesExpected(byte raw, double expectedRounded)
    {
        double percent = InputNormalization.TriggerPercent(raw);
        Assert.Equal(expectedRounded, Math.Round(percent, 1));
    }

    [Fact]
    public void TriggerPercent_UsesFullByteRange()
    {
        Assert.Equal(0.0, InputNormalization.TriggerPercent(0));
        Assert.Equal(100.0, InputNormalization.TriggerPercent(255), 6);
        Assert.Equal(50.196078, InputNormalization.TriggerPercent(128), 5);
    }

    [Fact]
    public void StickXPercent_MapsEndpointsAndCenter()
    {
        Assert.Equal(-100.0, InputNormalization.StickXPercent(short.MinValue));
        Assert.Equal(0.0, InputNormalization.StickXPercent(0));
        Assert.Equal(100.0, InputNormalization.StickXPercent(short.MaxValue));

        Assert.True(InputNormalization.StickXPercent(-1000) < 0);
        Assert.True(InputNormalization.StickXPercent(1000) > 0);
    }

    [Theory]
    [InlineData(-25.0, 0.0)]
    [InlineData(0.0, 0.0)]
    [InlineData(50.0, 50.0)]
    [InlineData(150.0, 100.0)]
    [InlineData(double.NaN, 0.0)]
    public void ClampPercent_ClampsAndHandlesNaN(double input, double expected)
    {
        Assert.Equal(expected, InputNormalization.ClampPercent(input));
    }

    [Theory]
    [InlineData(-150.0, -100.0)]
    [InlineData(-42.0, -42.0)]
    [InlineData(0.0, 0.0)]
    [InlineData(150.0, 100.0)]
    [InlineData(double.PositiveInfinity, 0.0)]
    public void ClampSteering_ClampsAndHandlesNonFinite(double input, double expected)
    {
        Assert.Equal(expected, InputNormalization.ClampSteering(input));
    }
}
