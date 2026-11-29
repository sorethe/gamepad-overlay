namespace GamepadOverlay.Core.Telemetry;

/// <summary>
/// Plays back a recorded <see cref="SessionDocument"/>. Playback is driven by
/// explicit <see cref="Advance"/> calls so it stays deterministic and testable;
/// no timers are created here.
/// </summary>
public sealed class SessionPlayer
{
    public const double MinSpeed = 0.25;
    public const double MaxSpeed = 4.0;

    private TelemetrySample[] _samples = [];
    private double _originSeconds;
    private double _position;
    private double _speed = 1.0;
    private bool _isPlaying;
    private TelemetrySample? _current;

    /// <summary>The loaded session, or <c>null</c> when nothing is loaded.</summary>
    public SessionDocument? Session { get; private set; }

    /// <summary>Whether <see cref="Advance"/> currently moves the position.</summary>
    public bool IsPlaying => _isPlaying;

    /// <summary>Playback position in seconds from the start of the session.</summary>
    public double PositionSeconds => _position;

    /// <summary>Session length in seconds.</summary>
    public double DurationSeconds { get; private set; }

    /// <summary>Playback rate, clamped to 0.25-4.0.</summary>
    public double Speed
    {
        get => _speed;
        set => _speed = double.IsFinite(value)
            ? Math.Clamp(value, MinSpeed, MaxSpeed)
            : 1.0;
    }

    /// <summary>Sample nearest the current position, or <c>null</c> for an empty session.</summary>
    public TelemetrySample? CurrentSample => _current;

    /// <summary>Loads and normalizes a session, resetting playback to the start.</summary>
    public void Load(SessionDocument? document)
    {
        _isPlaying = false;
        _position = 0.0;
        Session = document;

        if (document is null)
        {
            _samples = [];
            _originSeconds = 0.0;
            DurationSeconds = 0.0;
            _current = null;
            return;
        }

        document.Normalize();

        var samples = new List<TelemetrySample>(document.Samples.Count);
        foreach (SessionSample? sample in document.Samples)
        {
            if (sample is not null)
            {
                samples.Add(sample.ToSample());
            }
        }

        _samples = samples.ToArray();
        _originSeconds = _samples.Length == 0 ? 0.0 : _samples[0].TimeSeconds;
        DurationSeconds = _samples.Length == 0
            ? 0.0
            : Math.Max(0.0, _samples[^1].TimeSeconds - _originSeconds);
        _current = _samples.Length == 0 ? null : _samples[0];
    }

    /// <summary>Starts or resumes playback; replays from the start when already at the end.</summary>
    public void Play()
    {
        if (_samples.Length == 0)
        {
            _isPlaying = false;
            return;
        }

        if (_position >= DurationSeconds && DurationSeconds > 0.0)
        {
            _position = 0.0;
            _current = _samples[0];
        }

        _isPlaying = true;
    }

    /// <summary>Stops advancing without changing the position.</summary>
    public void Pause() => _isPlaying = false;

    /// <summary>Stops playback and returns to the first sample.</summary>
    public void Stop()
    {
        _isPlaying = false;
        _position = 0.0;
        _current = _samples.Length == 0 ? null : _samples[0];
    }

    /// <summary>Moves to <paramref name="seconds"/>, clamped to the session bounds.</summary>
    public void Seek(double seconds)
    {
        if (!double.IsFinite(seconds))
        {
            seconds = 0.0;
        }

        _position = Math.Clamp(seconds, 0.0, DurationSeconds);
        _current = FindNearest(_originSeconds + _position);
    }

    /// <summary>
    /// Advances playback by <paramref name="elapsed"/> multiplied by
    /// <see cref="Speed"/> and returns the nearest sample. Stops at the end.
    /// </summary>
    public TelemetrySample? Advance(TimeSpan elapsed)
    {
        if (!_isPlaying || _samples.Length == 0)
        {
            return _current;
        }

        double seconds = Math.Max(0.0, elapsed.TotalSeconds) * _speed;
        _position += seconds;

        if (_position >= DurationSeconds)
        {
            _position = DurationSeconds;
            _isPlaying = false;
        }

        _current = FindNearest(_originSeconds + _position);
        return _current;
    }

    private TelemetrySample? FindNearest(double targetSeconds)
    {
        if (_samples.Length == 0)
        {
            return null;
        }

        int low = 0;
        int high = _samples.Length - 1;
        while (low < high)
        {
            int mid = low + ((high - low) / 2);
            if (_samples[mid].TimeSeconds < targetSeconds)
            {
                low = mid + 1;
            }
            else
            {
                high = mid;
            }
        }

        if (low > 0)
        {
            double after = _samples[low].TimeSeconds;
            double before = _samples[low - 1].TimeSeconds;
            if (Math.Abs(before - targetSeconds) <= Math.Abs(after - targetSeconds))
            {
                low--;
            }
        }

        return _samples[low];
    }
}
