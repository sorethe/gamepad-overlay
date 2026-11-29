namespace GamepadOverlay.Core;

/// <summary>Displayed values derived from one controller frame.</summary>
public readonly record struct OverlayValues(
    bool Connected,
    int Index,
    double ThrottlePercent,
    double BrakePercent,
    double SteeringPercent)
{
    public static readonly OverlayValues Disconnected = new(false, -1, 0.0, 0.0, 0.0);
}

/// <summary>
/// Turns raw controller frames into the three values the overlay displays.
/// This is the single place where trigger mapping (RT = throttle, LT = brake)
/// and steering processing live.
/// </summary>
public sealed class OverlayModel
{
    private readonly SteeringProcessor _steering = new();

    public double DeadzonePercent
    {
        get => _steering.DeadzonePercent;
        set => _steering.DeadzonePercent = value;
    }

    public OverlayValues Update(ControllerFrame frame)
    {
        if (!frame.Connected)
        {
            _steering.Reset();
            return OverlayValues.Disconnected;
        }

        return new OverlayValues(
            Connected: true,
            Index: frame.Index,
            ThrottlePercent: InputNormalization.TriggerPercent(frame.State.RightTrigger),
            BrakePercent: InputNormalization.TriggerPercent(frame.State.LeftTrigger),
            SteeringPercent: _steering.Process(frame.State.LeftThumbX));
    }

    public void Reset() => _steering.Reset();
}
