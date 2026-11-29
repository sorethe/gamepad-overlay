using GamepadOverlay.Core;
using Xunit;

namespace GamepadOverlay.Tests;

public class OverlayModelTests
{
    [Fact]
    public void Update_MapsTriggersAndSteering()
    {
        var model = new OverlayModel();
        var state = new RawGamepadState(
            LeftTrigger: 128,
            RightTrigger: 255,
            LeftThumbX: short.MaxValue,
            LeftThumbY: 0);

        OverlayValues values = model.Update(ControllerFrame.From(0, state));

        Assert.True(values.Connected);
        Assert.Equal(0, values.Index);
        Assert.Equal(50.196078, values.ThrottlePercent, 5);
        Assert.Equal(100.0, values.BrakePercent, 6);
        Assert.Equal(100.0, values.SteeringPercent, 6);
    }

    [Fact]
    public void Update_UsesLeftTriggerForThrottleAndRightForBrake()
    {
        var model = new OverlayModel();
        var leftOnly = new RawGamepadState(LeftTrigger: 255, RightTrigger: 0, LeftThumbX: 0, LeftThumbY: 0);
        var rightOnly = new RawGamepadState(LeftTrigger: 0, RightTrigger: 255, LeftThumbX: 0, LeftThumbY: 0);

        OverlayValues pressed = model.Update(ControllerFrame.From(0, leftOnly));
        Assert.Equal(100.0, pressed.ThrottlePercent, 6);
        Assert.Equal(0.0, pressed.BrakePercent);

        OverlayValues released = model.Update(ControllerFrame.From(0, rightOnly));
        Assert.Equal(0.0, released.ThrottlePercent);
        Assert.Equal(100.0, released.BrakePercent, 6);
    }

    [Fact]
    public void Update_NegativeSteeringIsLeft()
    {
        var model = new OverlayModel();
        var state = new RawGamepadState(0, 0, short.MinValue, 0);

        Assert.Equal(-100.0, model.Update(ControllerFrame.From(0, state)).SteeringPercent);
        Assert.Equal("← 100%", ValueFormat.Steering(model.Update(ControllerFrame.From(0, state)).SteeringPercent));
    }

    [Fact]
    public void Update_DisconnectedClearsAllValues()
    {
        var model = new OverlayModel();
        var active = new RawGamepadState(200, 220, 12000, 0);
        Assert.True(model.Update(ControllerFrame.From(0, active)).Connected);

        OverlayValues values = model.Update(ControllerFrame.Disconnected);

        Assert.False(values.Connected);
        Assert.Equal(-1, values.Index);
        Assert.Equal(0.0, values.ThrottlePercent);
        Assert.Equal(0.0, values.BrakePercent);
        Assert.Equal(0.0, values.SteeringPercent);
    }

    [Fact]
    public void Update_DisconnectResetsSteeringEngagement()
    {
        var model = new OverlayModel { DeadzonePercent = 5 };
        var engaged = new RawGamepadState(0, 0, 1966, 0); // ~6%
        var insideHysteresis = new RawGamepadState(0, 0, 1474, 0); // ~4.5%

        Assert.True(model.Update(ControllerFrame.From(0, engaged)).SteeringPercent > 0);
        Assert.True(model.Update(ControllerFrame.From(0, insideHysteresis)).SteeringPercent > 0);

        model.Update(ControllerFrame.Disconnected);

        Assert.Equal(0.0, model.Update(ControllerFrame.From(0, insideHysteresis)).SteeringPercent);
    }

    [Fact]
    public void DeadzoneSetting_IsApplied()
    {
        var model = new OverlayModel { DeadzonePercent = 10 };

        double idle = model.Update(ControllerFrame.From(0, new RawGamepadState(0, 0, 2000, 0))).SteeringPercent;
        Assert.Equal(0.0, idle);

        double active = model.Update(ControllerFrame.From(0, new RawGamepadState(0, 0, 5000, 0))).SteeringPercent;
        Assert.True(active > 0);
    }
}
