using GamepadOverlay.Core.Telemetry;
using Xunit;

namespace GamepadOverlay.Tests;

public class TelemetryGraphScaleTests
{
    [Theory]
    [InlineData(-100.0, 0.0)]
    [InlineData(-50.0, 0.25)]
    [InlineData(0.0, 0.5)]
    [InlineData(50.0, 0.75)]
    [InlineData(100.0, 1.0)]
    public void Fraction_MapsSignedSteeringAroundZeroLine(double value, double expected)
    {
        Assert.Equal(expected, TelemetryGraphScale.Fraction(value), 9);
    }

    [Theory]
    [InlineData(0.0, 0.5)]
    [InlineData(25.0, 0.625)]
    [InlineData(100.0, 1.0)]
    public void Fraction_PlacesNonNegativePedalsAboveZeroLine(double value, double expected)
    {
        Assert.Equal(expected, TelemetryGraphScale.Fraction(value), 9);
    }

    [Theory]
    [InlineData(double.NaN)]
    [InlineData(double.PositiveInfinity)]
    [InlineData(double.NegativeInfinity)]
    public void Fraction_NonFiniteInputSitsOnZeroLine(double value)
    {
        Assert.Equal(0.5, TelemetryGraphScale.Fraction(value), 9);
    }

    [Fact]
    public void Fraction_ClampsOutOfRangeInput()
    {
        Assert.Equal(0.0, TelemetryGraphScale.Fraction(-250.0), 9);
        Assert.Equal(1.0, TelemetryGraphScale.Fraction(250.0), 9);
    }

    [Fact]
    public void CombinedPedalPercent_SumsPedalsAndCapsAtHundred()
    {
        Assert.Equal(0.0, TelemetryGraphScale.CombinedPedalPercent(0.0, 0.0));
        Assert.Equal(45.0, TelemetryGraphScale.CombinedPedalPercent(20.0, 25.0), 9);
        Assert.Equal(100.0, TelemetryGraphScale.CombinedPedalPercent(70.0, 80.0), 9);
        Assert.Equal(30.0, TelemetryGraphScale.CombinedPedalPercent(-10.0, 30.0), 9);
    }
}
