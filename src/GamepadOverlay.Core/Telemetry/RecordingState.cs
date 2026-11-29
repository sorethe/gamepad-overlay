namespace GamepadOverlay.Core.Telemetry;

/// <summary>Lifecycle of a telemetry recording.</summary>
public enum RecordingState
{
    /// <summary>No session is being recorded.</summary>
    Idle,

    /// <summary>Samples are being accepted.</summary>
    Recording,

    /// <summary>The session is retained but no samples are accepted.</summary>
    Paused,
}
