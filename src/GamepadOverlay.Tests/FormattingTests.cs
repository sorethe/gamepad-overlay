using GamepadOverlay.Core;
using Xunit;

namespace GamepadOverlay.Tests;

public class FormattingTests
{
    [Theory]
    [InlineData(0.0, "0%")]
    [InlineData(0.4, "0%")]
    [InlineData(-0.4, "0%")]
    [InlineData(-42.0, "← 42%")]
    [InlineData(-42.4, "← 42%")]
    [InlineData(42.0, "42% →")]
    [InlineData(42.6, "43% →")]
    [InlineData(-100.0, "← 100%")]
    [InlineData(100.0, "100% →")]
    public void Steering_FormatsDirection(double value, string expected)
    {
        Assert.Equal(expected, ValueFormat.Steering(value));
    }

    [Fact]
    public void Steering_ClampsOutOfRangeInput()
    {
        Assert.Equal("← 100%", ValueFormat.Steering(-500));
        Assert.Equal("100% →", ValueFormat.Steering(500));
    }

    [Theory]
    [InlineData(0.0, "0%")]
    [InlineData(50.19, "50%")]
    [InlineData(99.6, "100%")]
    [InlineData(150.0, "100%")]
    public void Percent_RoundsAndClamps(double value, string expected)
    {
        Assert.Equal(expected, ValueFormat.Percent(value));
    }
}
