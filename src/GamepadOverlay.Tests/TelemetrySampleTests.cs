using GamepadOverlay.Core;
using GamepadOverlay.Core.Telemetry;
using Xunit;

namespace GamepadOverlay.Tests;

public class TelemetrySampleTests
{
    [Fact]
    public void From_MapsFrameValuesButtonsAndSticks()
    {
        var state = new RawGamepadState(
            LeftTrigger: 255,
            RightTrigger: 128,
            LeftThumbX: 0,
            LeftThumbY: short.MaxValue,
            Buttons: GamepadButtons.A | GamepadButtons.Start,
            RightThumbX: short.MinValue,
            RightThumbY: short.MaxValue);
        var frame = ControllerFrame.From(2, state);
        var values = new OverlayValues(true, 2, 100.0, 50.0, -100.0);

        TelemetrySample sample = TelemetrySample.From(frame, values, 1.5);

        Assert.Equal(1.5, sample.TimeSeconds);
        Assert.True(sample.Connected);
        Assert.Equal(100.0, sample.ThrottlePercent);
        Assert.Equal(50.0, sample.BrakePercent);
        Assert.Equal(-100.0, sample.SteeringPercent);
        Assert.Equal(100.0, sample.LeftStickYPercent);
        Assert.Equal(-100.0, sample.RightStickXPercent);
        Assert.Equal(100.0, sample.RightStickYPercent);
        Assert.Equal(GamepadButtons.A | GamepadButtons.Start, sample.Buttons);
        Assert.Equal(2, sample.ControllerIndex);
        Assert.True(sample.IsFinite);
    }

    [Fact]
    public void From_LivePipeline_LeftTriggerHighMapsToThrottle()
    {
        var model = new OverlayModel();
        var frame = ControllerFrame.From(0, new RawGamepadState(
            LeftTrigger: 255,
            RightTrigger: 26,
            LeftThumbX: 0,
            LeftThumbY: 0));

        TelemetrySample sample = TelemetrySample.From(frame, model.Update(frame), 2.0);

        Assert.Equal(100.0, sample.ThrottlePercent, 6);
        Assert.Equal(InputNormalization.TriggerPercent(26), sample.BrakePercent, 6);
        Assert.True(sample.ThrottlePercent > sample.BrakePercent);
    }

    [Fact]
    public void From_LivePipeline_RightTriggerHighMapsToBrake()
    {
        var model = new OverlayModel();
        var frame = ControllerFrame.From(0, new RawGamepadState(
            LeftTrigger: 26,
            RightTrigger: 255,
            LeftThumbX: 0,
            LeftThumbY: 0));

        TelemetrySample sample = TelemetrySample.From(frame, model.Update(frame), 2.0);

        Assert.Equal(InputNormalization.TriggerPercent(26), sample.ThrottlePercent, 6);
        Assert.Equal(100.0, sample.BrakePercent, 6);
        Assert.True(sample.BrakePercent > sample.ThrottlePercent);
    }

    [Fact]
    public void From_DisconnectedFrame_ReturnsDisconnectedSample()
    {
        TelemetrySample sample = TelemetrySample.From(
            ControllerFrame.Disconnected,
            OverlayValues.Disconnected,
            4.25);

        Assert.Equal(4.25, sample.TimeSeconds);
        Assert.False(sample.Connected);
        Assert.Equal(0.0, sample.ThrottlePercent);
        Assert.Equal(0.0, sample.BrakePercent);
        Assert.Equal(0.0, sample.SteeringPercent);
        Assert.Equal(GamepadButtons.None, sample.Buttons);
        Assert.Equal(-1, sample.ControllerIndex);
    }

    [Fact]
    public void Constructor_NormalizesNonFiniteAndOutOfRangeValues()
    {
        var sample = new TelemetrySample(
            double.NaN,
            true,
            -5.0,
            150.0,
            200.0,
            double.PositiveInfinity,
            double.NegativeInfinity,
            50.0,
            GamepadButtons.None,
            0);

        Assert.Equal(0.0, sample.TimeSeconds);
        Assert.Equal(0.0, sample.ThrottlePercent);
        Assert.Equal(100.0, sample.BrakePercent);
        Assert.Equal(100.0, sample.SteeringPercent);
        Assert.Equal(0.0, sample.LeftStickYPercent);
        Assert.Equal(0.0, sample.RightStickXPercent);
        Assert.Equal(50.0, sample.RightStickYPercent);
        Assert.True(sample.IsFinite);
    }

    [Fact]
    public void RawGamepadState_KeepsFourArgumentConstruction()
    {
        var state = new RawGamepadState(1, 2, 3, 4);

        Assert.Equal(1, state.LeftTrigger);
        Assert.Equal(2, state.RightTrigger);
        Assert.Equal(3, state.LeftThumbX);
        Assert.Equal(4, state.LeftThumbY);
        Assert.Equal(GamepadButtons.None, state.Buttons);
        Assert.Equal(0, state.RightThumbX);
        Assert.Equal(0, state.RightThumbY);
    }

    [Theory]
    [InlineData(short.MinValue, -100.0)]
    [InlineData((short)0, 0.0)]
    [InlineData(short.MaxValue, 100.0)]
    public void StickYPercent_MatchesSignedNormalization(short raw, double expected)
    {
        Assert.Equal(expected, InputNormalization.StickYPercent(raw));
    }
}
