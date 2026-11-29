using System.Text.Json.Serialization;

namespace GamepadOverlay.Core.Telemetry;

/// <summary>
/// One recorded telemetry sample. JSON names are intentionally short and
/// stable (<c>t,c,lt,rt,sx,sy,rx,ry,b,i</c>) so session files stay compact.
/// </summary>
public sealed class SessionSample
{
    [JsonPropertyName("t")]
    public double TimeSeconds { get; set; }

    [JsonPropertyName("c")]
    public bool Connected { get; set; }

    [JsonPropertyName("lt")]
    public double ThrottlePercent { get; set; }

    [JsonPropertyName("rt")]
    public double BrakePercent { get; set; }

    [JsonPropertyName("sx")]
    public double SteeringPercent { get; set; }

    [JsonPropertyName("sy")]
    public double LeftStickYPercent { get; set; }

    [JsonPropertyName("rx")]
    public double RightStickXPercent { get; set; }

    [JsonPropertyName("ry")]
    public double RightStickYPercent { get; set; }

    [JsonPropertyName("b")]
    public GamepadButtons Buttons { get; set; }

    [JsonPropertyName("i")]
    public int ControllerIndex { get; set; }

    /// <summary>Copies a live telemetry sample into its persisted shape.</summary>
    public static SessionSample From(TelemetrySample sample) => new()
    {
        TimeSeconds = sample.TimeSeconds,
        Connected = sample.Connected,
        ThrottlePercent = sample.ThrottlePercent,
        BrakePercent = sample.BrakePercent,
        SteeringPercent = sample.SteeringPercent,
        LeftStickYPercent = sample.LeftStickYPercent,
        RightStickXPercent = sample.RightStickXPercent,
        RightStickYPercent = sample.RightStickYPercent,
        Buttons = sample.Buttons,
        ControllerIndex = sample.ControllerIndex,
    };

    /// <summary>Converts back to a normalized live sample.</summary>
    public TelemetrySample ToSample() => new(
        TimeSeconds,
        Connected,
        ThrottlePercent,
        BrakePercent,
        SteeringPercent,
        LeftStickYPercent,
        RightStickXPercent,
        RightStickYPercent,
        Buttons,
        ControllerIndex);

    /// <summary>Clamps values into the ranges a live sample guarantees.</summary>
    public void Normalize()
    {
        TimeSeconds = double.IsFinite(TimeSeconds) ? Math.Max(0.0, TimeSeconds) : 0.0;
        ThrottlePercent = InputNormalization.ClampPercent(ThrottlePercent);
        BrakePercent = InputNormalization.ClampPercent(BrakePercent);
        SteeringPercent = InputNormalization.ClampSteering(SteeringPercent);
        LeftStickYPercent = InputNormalization.ClampSteering(LeftStickYPercent);
        RightStickXPercent = InputNormalization.ClampSteering(RightStickXPercent);
        RightStickYPercent = InputNormalization.ClampSteering(RightStickYPercent);
    }
}

/// <summary>
/// Versioned, self-describing recording of one telemetry session. Use
/// <see cref="SessionSerializer"/> to persist it.
/// </summary>
public sealed class SessionDocument
{
    /// <summary>Canonical value of <see cref="Format"/> in every session file.</summary>
    public const string FormatName = "GamepadOverlay.Session";

    /// <summary>Highest schema version this build understands.</summary>
    public const int CurrentSchemaVersion = 1;

    private List<SessionSample>? _samples = new();

    [JsonPropertyName("format")]
    public string Format { get; set; } = FormatName;

    [JsonPropertyName("schemaVersion")]
    public int SchemaVersion { get; set; } = CurrentSchemaVersion;

    [JsonPropertyName("name")]
    public string? Name { get; set; }

    [JsonPropertyName("createdAt")]
    public DateTimeOffset CreatedAt { get; set; }

    [JsonPropertyName("controllerIndex")]
    public int ControllerIndex { get; set; }

    [JsonPropertyName("sampleIntervalMilliseconds")]
    public double SampleIntervalMilliseconds { get; set; } = 20.0;

    [JsonPropertyName("durationSeconds")]
    public double DurationSeconds { get; set; }

    [JsonPropertyName("samples")]
    public List<SessionSample> Samples
    {
        get => _samples ??= new List<SessionSample>();
        set => _samples = value ?? new List<SessionSample>();
    }

    /// <summary>
    /// Normalizes sample values into their valid ranges and recomputes
    /// <see cref="DurationSeconds"/> from the stored samples.
    /// </summary>
    public void Normalize()
    {
        Format = FormatName;
        if (SchemaVersion is < 1 or > CurrentSchemaVersion)
        {
            SchemaVersion = CurrentSchemaVersion;
        }

        if (!double.IsFinite(SampleIntervalMilliseconds) || SampleIntervalMilliseconds <= 0.0)
        {
            SampleIntervalMilliseconds = 20.0;
        }

        foreach (SessionSample? sample in Samples)
        {
            sample?.Normalize();
        }

        DurationSeconds = Samples.Count == 0
            ? 0.0
            : Math.Max(0.0, Samples[^1].TimeSeconds - Samples[0].TimeSeconds);
    }
}
