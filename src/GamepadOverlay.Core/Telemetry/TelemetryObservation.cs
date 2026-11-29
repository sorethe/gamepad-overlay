namespace GamepadOverlay.Core.Telemetry;

/// <summary>Kind of notable pattern found in a telemetry session.</summary>
public enum ObservationKind
{
    FrequentSteeringChanges,
    ThrottleVariation,
    SimultaneousPedals,
    AbruptSteering,
    SustainedInput,
}

/// <summary>
/// One deterministic, data-backed observation. Wording describes measured
/// signals only and deliberately avoids guessing about a game, vehicle or
/// driving situation.
/// </summary>
public sealed record TelemetryObservation
{
    public ObservationKind Kind { get; init; }

    public string Title { get; init; } = string.Empty;

    public string Description { get; init; } = string.Empty;

    /// <summary>Neutral explanation of why the pattern may be worth reviewing.</summary>
    public string WhyItMatters { get; init; } = string.Empty;

    /// <summary>Supporting measurements that produced the observation.</summary>
    public IReadOnlyList<string> Signals { get; init; } = [];

    /// <summary>Approximate start time of the pattern within the session.</summary>
    public double TimeSeconds { get; init; }

    /// <summary>Approximate duration of the pattern in seconds.</summary>
    public double DurationSeconds { get; init; }
}
