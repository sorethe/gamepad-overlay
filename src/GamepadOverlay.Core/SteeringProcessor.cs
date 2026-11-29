namespace GamepadOverlay.Core;

/// <summary>
/// Deadzone and center-hysteresis handling for the steering axis.
/// </summary>
/// <remarks>
/// The configured deadzone is the threshold used to leave the center. Once the
/// stick has left it, 1 percentage point of hysteresis keeps the axis engaged
/// so small physical jitter around the threshold cannot flicker between zero
/// and a value. The axis disengages only after falling a full point below the
/// deadzone.
/// </remarks>
public sealed class SteeringProcessor
{
    public const double MaxDeadzonePercent = 50.0;
    public const double HysteresisPercent = 1.0;

    private double _deadzonePercent = 3.0;
    private bool _engaged;

    public double DeadzonePercent
    {
        get => _deadzonePercent;
        set
        {
            double clamped = double.IsFinite(value) ? Math.Clamp(value, 0.0, MaxDeadzonePercent) : 0.0;
            if (Math.Abs(clamped - _deadzonePercent) > double.Epsilon)
            {
                _deadzonePercent = clamped;
                _engaged = false;
            }
        }
    }

    public double Process(short rawX)
    {
        double percent = InputNormalization.StickXPercent(rawX);
        double magnitude = Math.Abs(percent);
        double releaseThreshold = Math.Max(0.0, _deadzonePercent - HysteresisPercent);

        if (!_engaged)
        {
            if (magnitude <= _deadzonePercent)
            {
                return 0.0;
            }

            _engaged = true;
        }

        if (magnitude <= releaseThreshold)
        {
            _engaged = false;
            return 0.0;
        }

        double range = 100.0 - releaseThreshold;
        double scaled = range <= 0.0
            ? 100.0
            : (magnitude - releaseThreshold) * 100.0 / range;

        return InputNormalization.ClampSteering(Math.CopySign(scaled, percent));
    }

    public void Reset() => _engaged = false;
}
