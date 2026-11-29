using GamepadOverlay.Core.Telemetry;

namespace GamepadOverlay.App.Telemetry;

/// <summary>
/// App-side owner of live telemetry state: the bounded history, the session
/// recorder and the session player. It never polls the controller; the app
/// feeds it one <see cref="TelemetrySample"/> per received frame.
/// </summary>
public sealed class TelemetryService
{
    private readonly TelemetryHistory _history = new(TelemetryHistory.DefaultCapacity);
    private readonly SessionPlayer _player = new();

    private TelemetrySettings _settings = new();
    private SessionRecorder _recorder;
    private int _recorderMaxSamples;
    private double? _lastRecordedSeconds;
    private double _elapsedSeconds;
    private bool _pausedRecordingForCollection;

    public TelemetryService()
    {
        _recorderMaxSamples = MaxSamplesFor(_settings);
        _recorder = CreateRecorder(_recorderMaxSamples);
        _recorder.StateChanged += OnRecorderStateChanged;
    }

    /// <summary>Raised when the recorder starts, pauses, resumes or stops.</summary>
    public event Action? RecordingStateChanged;

    public TelemetryHistory History => _history;

    public SessionRecorder Recorder => _recorder;

    public SessionPlayer Player => _player;

    public TelemetrySettings Settings => _settings;

    /// <summary>Latest sample accepted while collection was enabled.</summary>
    public TelemetrySample? Latest { get; private set; }

    /// <summary>Largest sample time observed, in seconds since app start.</summary>
    public double ElapsedSeconds => _elapsedSeconds;

    /// <summary>Applies a snapshot of the persisted telemetry settings.</summary>
    public void ApplySettings(TelemetrySettings? settings)
    {
        _settings = settings?.Clone() ?? new TelemetrySettings();
        _settings.Normalize();

        int desiredMaxSamples = MaxSamplesFor(_settings);
        if (_recorder.State == RecordingState.Idle && desiredMaxSamples != _recorderMaxSamples)
        {
            _recorder.StateChanged -= OnRecorderStateChanged;
            _recorderMaxSamples = desiredMaxSamples;
            _recorder = CreateRecorder(desiredMaxSamples);
            _recorder.StateChanged += OnRecorderStateChanged;
            _lastRecordedSeconds = null;
            _pausedRecordingForCollection = false;
        }

        if (!_settings.CollectionEnabled)
        {
            // Disabling collection must also stop showing stale live data.
            _history.Clear();
            Latest = null;
            _lastRecordedSeconds = null;

            if (_recorder.State == RecordingState.Recording)
            {
                // Pause instead of silently accepting no samples; resuming the
                // collection later continues the session without a time jump.
                _pausedRecordingForCollection = true;
                _recorder.Pause();
            }
        }
        else if (_pausedRecordingForCollection)
        {
            _pausedRecordingForCollection = false;
            if (_recorder.State == RecordingState.Paused)
            {
                _recorder.Resume();
            }
        }
    }

    /// <summary>
    /// Adds one sample to the live history and, when recording, to the session
    /// recorder. Recorder sampling is gated by the current configured interval
    /// so changing it takes effect immediately.
    /// </summary>
    public void Add(TelemetrySample sample)
    {
        if (!_settings.CollectionEnabled)
        {
            return;
        }

        _elapsedSeconds = Math.Max(_elapsedSeconds, sample.TimeSeconds);
        _history.Add(sample);
        Latest = sample;

        if (_recorder.State != RecordingState.Recording)
        {
            return;
        }

        double intervalSeconds = _settings.SampleIntervalMilliseconds / 1000.0;
        if (_lastRecordedSeconds is double last &&
            sample.TimeSeconds - last < intervalSeconds - 0.000001)
        {
            return;
        }

        if (_recorder.TryAdd(sample))
        {
            _lastRecordedSeconds = sample.TimeSeconds;
        }
    }

    /// <summary>Clears live history and the latest sample.</summary>
    public void ClearHistory()
    {
        _history.Clear();
        Latest = null;
    }

    /// <summary>Resets recorder sampling gates after a manual start.</summary>
    public void ResetRecorderGate() => _lastRecordedSeconds = null;

    /// <summary>
    /// Samples used for analytics and observations: the loaded session when
    /// one is present, otherwise a snapshot of live history.
    /// </summary>
    public IReadOnlyList<TelemetrySample> GetAnalysisSamples()
    {
        SessionDocument? session = _player.Session;
        if (session is not null)
        {
            var samples = new TelemetrySample[session.Samples.Count];
            for (int i = 0; i < samples.Length; i++)
            {
                samples[i] = session.Samples[i].ToSample();
            }

            return samples;
        }

        return _history.Snapshot();
    }

    public TelemetryStatistics CalculateStatistics(IReadOnlyList<TelemetrySample> samples) =>
        TelemetryAnalytics.Calculate(samples);

    public IReadOnlyList<TelemetryObservation> AnalyzeObservations(
        IReadOnlyList<TelemetrySample> samples,
        TelemetryStatistics statistics) =>
        TelemetryObservations.Analyze(samples, statistics);

    private void OnRecorderStateChanged()
    {
        if (_recorder.State != RecordingState.Recording)
        {
            _lastRecordedSeconds = null;
        }

        RecordingStateChanged?.Invoke();
    }

    private static SessionRecorder CreateRecorder(int maxSamples) =>
        new(maxSamples, sampleIntervalMilliseconds: 0.0);

    /// <summary>
    /// Recording length is expressed in minutes, while the recorder caps by
    /// sample count. Keep files within the serializer's accepted sample limit.
    /// </summary>
    private static int MaxSamplesFor(TelemetrySettings settings)
    {
        double interval = Math.Max(1.0, settings.SampleIntervalMilliseconds);
        double samples = settings.MaxRecordingMinutes * 60_000.0 / interval;
        return (int)Math.Clamp(Math.Ceiling(samples), 1.0, SessionSerializer.MaxSamples);
    }
}
