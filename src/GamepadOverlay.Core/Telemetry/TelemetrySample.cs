namespace GamepadOverlay.Core.Telemetry;

/// <summary>
/// One immutable telemetry sample derived from a <see cref="ControllerFrame"/>
/// and its <see cref="OverlayValues"/>. Percent values are normalized to their
/// documented ranges and non-finite input becomes a safe value, so downstream
/// history, recording and analytics never have to re-validate them.
/// </summary>
public readonly record struct TelemetrySample
{
    /// <summary>Creates a sample, normalizing every numeric field.</summary>
    public TelemetrySample(
        double timeSeconds,
        bool connected,
        double throttlePercent,
        double brakePercent,
        double steeringPercent,
        double leftStickYPercent,
        double rightStickXPercent,
        double rightStickYPercent,
        GamepadButtons buttons,
        int controllerIndex)
    {
        TimeSeconds = NormalizeTime(timeSeconds);
        Connected = connected;
        ThrottlePercent = InputNormalization.ClampPercent(throttlePercent);
        BrakePercent = InputNormalization.ClampPercent(brakePercent);
        SteeringPercent = InputNormalization.ClampSteering(steeringPercent);
        LeftStickYPercent = InputNormalization.ClampSteering(leftStickYPercent);
        RightStickXPercent = InputNormalization.ClampSteering(rightStickXPercent);
        RightStickYPercent = InputNormalization.ClampSteering(rightStickYPercent);
        Buttons = buttons;
        ControllerIndex = controllerIndex;
    }

    /// <summary>Monotonic timestamp in seconds supplied by the caller's clock.</summary>
    public double TimeSeconds { get; init; }

    /// <summary>Whether a controller was connected when the sample was taken.</summary>
    public bool Connected { get; init; }

    /// <summary>Throttle (left trigger) in percent, 0-100.</summary>
    public double ThrottlePercent { get; init; }

    /// <summary>Brake (right trigger) in percent, 0-100.</summary>
    public double BrakePercent { get; init; }

    /// <summary>Steering in percent, -100 (left) to +100 (right).</summary>
    public double SteeringPercent { get; init; }

    /// <summary>Left stick vertical position in percent, -100 to +100.</summary>
    public double LeftStickYPercent { get; init; }

    /// <summary>Right stick horizontal position in percent, -100 to +100.</summary>
    public double RightStickXPercent { get; init; }

    /// <summary>Right stick vertical position in percent, -100 to +100.</summary>
    public double RightStickYPercent { get; init; }

    /// <summary>Digital buttons pressed when the sample was taken.</summary>
    public GamepadButtons Buttons { get; init; }

    /// <summary>Controller index the sample came from, or -1 when disconnected.</summary>
    public int ControllerIndex { get; init; }

    /// <summary>Maps the existing frame/value pipeline into a telemetry sample.</summary>
    public static TelemetrySample From(ControllerFrame frame, OverlayValues values, double timeSeconds)
    {
        if (!frame.Connected)
        {
            return Disconnected(timeSeconds);
        }

        RawGamepadState state = frame.State;
        return new TelemetrySample(
            timeSeconds,
            true,
            values.ThrottlePercent,
            values.BrakePercent,
            values.SteeringPercent,
            InputNormalization.StickYPercent(state.LeftThumbY),
            InputNormalization.StickXPercent(state.RightThumbX),
            InputNormalization.StickYPercent(state.RightThumbY),
            state.Buttons,
            frame.Index);
    }

    /// <summary>Creates the sample used while no controller is available.</summary>
    public static TelemetrySample Disconnected(double timeSeconds) => new(
        timeSeconds,
        false,
        0.0,
        0.0,
        0.0,
        0.0,
        0.0,
        0.0,
        GamepadButtons.None,
        -1);

    /// <summary>True when every sampled numeric value is finite.</summary>
    public bool IsFinite =>
        double.IsFinite(TimeSeconds) &&
        double.IsFinite(ThrottlePercent) &&
        double.IsFinite(BrakePercent) &&
        double.IsFinite(SteeringPercent) &&
        double.IsFinite(LeftStickYPercent) &&
        double.IsFinite(RightStickXPercent) &&
        double.IsFinite(RightStickYPercent);

    private static double NormalizeTime(double value) =>
        double.IsFinite(value) ? Math.Max(0.0, value) : 0.0;
}
