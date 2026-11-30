namespace GamepadOverlay.Core.Telemetry;

/// <summary>
/// Pure sample-window checks used by the live graph. An end time of zero is a
/// valid window: a recorded session can start at t=0 and be paused at the
/// start, so zero must show its first sample instead of an empty state.
/// </summary>
public static class TelemetryGraphData
{
    public const double DefaultWindowSeconds = 15.0;

    /// <summary>
    /// True when at least one connected, finite sample falls inside the
    /// window ending at <paramref name="endTime"/>.
    /// </summary>
    public static bool HasSamplesInWindow(
        ReadOnlySpan<TelemetrySample> samples,
        double windowSeconds,
        double endTime)
    {
        double window = double.IsFinite(windowSeconds) && windowSeconds > 0.0
            ? windowSeconds
            : DefaultWindowSeconds;
        double end = double.IsFinite(endTime) ? endTime : 0.0;
        double start = end - window;
        double stop = start + window;

        foreach (TelemetrySample sample in samples)
        {
            if (sample.Connected &&
                double.IsFinite(sample.TimeSeconds) &&
                sample.TimeSeconds >= start &&
                sample.TimeSeconds <= stop)
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>
    /// Position inside the window: 0 at the left edge, 1 at the right edge.
    /// A session sample at t=0 with the window ending at 0 therefore lands on
    /// the right edge rather than being treated as missing.
    /// </summary>
    public static double WindowFraction(
        double timeSeconds,
        double startSeconds,
        double windowSeconds)
    {
        if (!double.IsFinite(timeSeconds) ||
            !double.IsFinite(startSeconds) ||
            !double.IsFinite(windowSeconds) ||
            windowSeconds <= 0.0)
        {
            return 0.0;
        }

        return (timeSeconds - startSeconds) / windowSeconds;
    }
}
