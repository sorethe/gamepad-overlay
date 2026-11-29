namespace GamepadOverlay.Core.Telemetry;

/// <summary>
/// Records live telemetry samples into a bounded list. Samples must be fed by
/// the caller's existing frame loop; this class never polls a controller. A
/// session-relative clock starts at zero and only advances while samples are
/// accepted, so pausing and resuming never creates a time jump.
/// </summary>
public sealed class SessionRecorder
{
    public const int DefaultMaxSamples = 180_000;
    public const double DefaultSampleIntervalMilliseconds = 20.0;
    private const double IntervalToleranceSeconds = 1e-9;

    private readonly List<SessionSample> _samples = new();
    private readonly int _maxSamples;
    private readonly double _sampleIntervalSeconds;
    private readonly double _sampleIntervalMilliseconds;
    private double _relativeSeconds;
    private double? _lastInputSeconds;
    private RecordingState _state = RecordingState.Idle;

    /// <summary>Creates a recorder that never holds more than <paramref name="maxSamples"/> samples.</summary>
    public SessionRecorder(
        int maxSamples = DefaultMaxSamples,
        double sampleIntervalMilliseconds = DefaultSampleIntervalMilliseconds)
    {
        _maxSamples = Math.Max(1, maxSamples);
        _sampleIntervalMilliseconds =
            double.IsFinite(sampleIntervalMilliseconds) && sampleIntervalMilliseconds >= 0.0
                ? sampleIntervalMilliseconds
                : DefaultSampleIntervalMilliseconds;
        _sampleIntervalSeconds = _sampleIntervalMilliseconds / 1000.0;
    }

    /// <summary>Raised after every state transition.</summary>
    public event Action? StateChanged;

    /// <summary>Current lifecycle state.</summary>
    public RecordingState State => _state;

    /// <summary>Number of samples accepted so far.</summary>
    public int SampleCount => _samples.Count;

    /// <summary>Recorded duration in seconds, excluding paused time.</summary>
    public double DurationSeconds => _relativeSeconds;

    /// <summary>True once the sample cap has been reached.</summary>
    public bool IsFull { get; private set; }

    /// <summary>Timestamp supplied to <see cref="Start"/>, or <c>null</c> when idle.</summary>
    public DateTimeOffset? StartedAt { get; private set; }

    /// <summary>Controller index recorded with the session.</summary>
    public int ControllerIndex { get; private set; }

    /// <summary>Optional session name.</summary>
    public string? Name { get; private set; }

    /// <summary>Begins a new empty session, discarding any previous recording.</summary>
    public void Start(DateTimeOffset startedAt, int controllerIndex, string? name = null)
    {
        _samples.Clear();
        _relativeSeconds = 0.0;
        _lastInputSeconds = null;
        IsFull = false;
        StartedAt = startedAt;
        ControllerIndex = controllerIndex;
        Name = NormalizeName(name);
        SetState(RecordingState.Recording);
    }

    /// <summary>
    /// Offers a sample to the recording. Returns <c>true</c> only when the
    /// sample was accepted: the recorder must be recording, the sample must be
    /// finite, at least the configured interval must have elapsed, and the
    /// sample cap must not be reached.
    /// </summary>
    public bool TryAdd(TelemetrySample sample)
    {
        if (_state != RecordingState.Recording)
        {
            return false;
        }

        if (_samples.Count >= _maxSamples)
        {
            IsFull = true;
            return false;
        }

        if (!sample.IsFinite)
        {
            return false;
        }

        if (_lastInputSeconds is double lastInput)
        {
            double delta = sample.TimeSeconds - lastInput;
            if (delta < 0.0 || delta < _sampleIntervalSeconds - IntervalToleranceSeconds)
            {
                return false;
            }

            _relativeSeconds += delta;
        }

        _lastInputSeconds = sample.TimeSeconds;

        var recorded = sample with { TimeSeconds = _relativeSeconds };
        _samples.Add(SessionSample.From(recorded));

        if (_samples.Count >= _maxSamples)
        {
            IsFull = true;
        }

        return true;
    }

    /// <summary>Stops accepting samples without discarding the session.</summary>
    public void Pause()
    {
        if (_state != RecordingState.Recording)
        {
            return;
        }

        _lastInputSeconds = null;
        SetState(RecordingState.Paused);
    }

    /// <summary>Resumes accepting samples; paused time is not added to the session clock.</summary>
    public void Resume()
    {
        if (_state != RecordingState.Paused)
        {
            return;
        }

        _lastInputSeconds = null;
        SetState(RecordingState.Recording);
    }

    /// <summary>Discards the current session and returns to <see cref="RecordingState.Idle"/>.</summary>
    public void Reset()
    {
        ClearSessionData();
        SetState(RecordingState.Idle);
    }

    /// <summary>
    /// Finishes the session, returns a normalized document (possibly empty),
    /// discards the internal samples and returns to <see cref="RecordingState.Idle"/>.
    /// </summary>
    public SessionDocument Stop()
    {
        var document = new SessionDocument
        {
            Name = Name,
            CreatedAt = StartedAt ?? DateTimeOffset.UtcNow,
            ControllerIndex = ControllerIndex,
            SampleIntervalMilliseconds = _sampleIntervalMilliseconds,
        };

        document.Samples.AddRange(_samples);
        document.Normalize();

        ClearSessionData();
        SetState(RecordingState.Idle);
        return document;
    }

    private void ClearSessionData()
    {
        _samples.Clear();
        _relativeSeconds = 0.0;
        _lastInputSeconds = null;
        IsFull = false;
        StartedAt = null;
        ControllerIndex = 0;
        Name = null;
    }

    private void SetState(RecordingState state)
    {
        if (_state == state)
        {
            return;
        }

        _state = state;
        StateChanged?.Invoke();
    }

    private static string? NormalizeName(string? name)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            return null;
        }

        string trimmed = name.Trim();
        return trimmed.Length == 0 ? null : trimmed;
    }
}
