using GamepadOverlay.Core;
using Xunit;

namespace GamepadOverlay.Tests;

public class SteeringProcessorTests
{
    [Fact]
    public void CenterAndSmallJitter_BelowDefaultDeadzone_AreZero()
    {
        var processor = new SteeringProcessor();

        Assert.Equal(0.0, processor.Process(0));
        Assert.Equal(0.0, processor.Process(500));   // 1.53%
        Assert.Equal(0.0, processor.Process(-500));  // -1.53%
        Assert.Equal(0.0, processor.Process(983));   // 3.00% boundary
    }

    [Fact]
    public void LeavingDeadzone_ProducesSignedOutput()
    {
        var processor = new SteeringProcessor();

        double right = processor.Process(1100); // 3.36%
        Assert.True(right > 0);

        processor.Reset();
        double left = processor.Process(-1100);
        Assert.True(left < 0);
        Assert.Equal(right, -left, 3);
    }

    [Fact]
    public void DeadzoneBoundary_IsExclusive()
    {
        var processor = new SteeringProcessor { DeadzonePercent = 5 };

        Assert.Equal(0.0, processor.Process(1638)); // 4.9989%
        Assert.True(processor.Process(1640) > 0);   // 5.005%
        processor.Reset();
        Assert.Equal(0.0, processor.Process(-1638));
        Assert.True(processor.Process(-1640) < 0);
    }

    [Fact]
    public void Hysteresis_KeepsAxisEngagedBelowDeadzone()
    {
        var processor = new SteeringProcessor { DeadzonePercent = 5 };

        // While disengaged, 4.5% is inside the deadzone.
        Assert.Equal(0.0, processor.Process(1474));

        // Leaving the deadzone engages the axis and rescales from the release
        // threshold, giving a small but non-zero value at 4.5%.
        Assert.True(processor.Process(1966) > 0); // ~6%
        Assert.True(processor.Process(1474) > 0); // ~4.5%, still engaged

        // Falling below deadzone - 1 percentage point releases it.
        Assert.Equal(0.0, processor.Process(1300)); // ~3.97%
        Assert.Equal(0.0, processor.Process(1474)); // now disengaged again
    }

    [Fact]
    public void DisabledDeadzone_PassesSmallValuesThrough()
    {
        var processor = new SteeringProcessor { DeadzonePercent = 0 };

        Assert.Equal(0.0, processor.Process(0));
        double tiny = processor.Process(100);
        Assert.True(tiny > 0);
        Assert.True(tiny < 1);
    }

    [Fact]
    public void FullScale_StaysAtHundredPercent()
    {
        var processor = new SteeringProcessor { DeadzonePercent = 10 };

        Assert.Equal(100.0, processor.Process(short.MaxValue), 6);
        Assert.Equal(-100.0, processor.Process(short.MinValue), 6);
    }

    [Fact]
    public void Deadzone_IsClampedToSupportedRange()
    {
        var processor = new SteeringProcessor();
        processor.DeadzonePercent = 99;
        Assert.Equal(SteeringProcessor.MaxDeadzonePercent, processor.DeadzonePercent);

        processor.DeadzonePercent = -5;
        Assert.Equal(0.0, processor.DeadzonePercent);
    }

    [Fact]
    public void Reset_ClearsEngagement()
    {
        var processor = new SteeringProcessor { DeadzonePercent = 5 };

        Assert.True(processor.Process(1966) > 0);
        Assert.True(processor.Process(1474) > 0);
        processor.Reset();
        Assert.Equal(0.0, processor.Process(1474));
    }
}
