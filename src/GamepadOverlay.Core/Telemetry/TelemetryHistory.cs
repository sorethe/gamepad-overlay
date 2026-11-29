namespace GamepadOverlay.Core.Telemetry;

/// <summary>
/// Bounded ring buffer of the most recent telemetry samples. Adding beyond
/// <see cref="Capacity"/> overwrites the oldest sample, so memory use stays
/// fixed regardless of how long the overlay runs.
/// </summary>
public sealed class TelemetryHistory
{
    public const int MinCapacity = 100;
    public const int MaxCapacity = 60000;
    public const int DefaultCapacity = 12000;

    private readonly TelemetrySample[] _buffer;
    private int _start;
    private int _count;

    /// <summary>Creates a history holding between 100 and 60000 samples.</summary>
    public TelemetryHistory(int capacity = DefaultCapacity)
    {
        Capacity = Math.Clamp(capacity, MinCapacity, MaxCapacity);
        _buffer = new TelemetrySample[Capacity];
    }

    /// <summary>Maximum number of samples retained.</summary>
    public int Capacity { get; }

    /// <summary>Number of samples currently retained.</summary>
    public int Count => _count;

    /// <summary>Most recently added sample, or <c>null</c> when empty.</summary>
    public TelemetrySample? Latest => _count == 0
        ? null
        : _buffer[IndexFromOldest(_count - 1)];

    /// <summary>Adds a sample, overwriting the oldest one when the buffer is full.</summary>
    public void Add(TelemetrySample sample)
    {
        if (_count < Capacity)
        {
            _buffer[IndexFromOldest(_count)] = sample;
            _count++;
            return;
        }

        _buffer[_start] = sample;
        _start = (_start + 1) % Capacity;
    }

    /// <summary>Removes every retained sample.</summary>
    public void Clear()
    {
        _start = 0;
        _count = 0;
    }

    /// <summary>Copies the retained samples oldest-first into a new array.</summary>
    public TelemetrySample[] Snapshot()
    {
        if (_count == 0)
        {
            return [];
        }

        var result = new TelemetrySample[_count];
        for (int i = 0; i < _count; i++)
        {
            result[i] = _buffer[IndexFromOldest(i)];
        }

        return result;
    }

    /// <summary>
    /// Copies samples whose timestamps fall within <paramref name="windowSeconds"/>
    /// of the latest sample. Non-positive or NaN windows return an empty array;
    /// positive infinity returns all retained samples.
    /// </summary>
    public TelemetrySample[] Snapshot(double windowSeconds)
    {
        if (double.IsNaN(windowSeconds) || windowSeconds < 0.0)
        {
            return [];
        }

        if (double.IsPositiveInfinity(windowSeconds))
        {
            return Snapshot();
        }

        if (_count == 0)
        {
            return [];
        }

        TelemetrySample latest = _buffer[IndexFromOldest(_count - 1)];
        double cutoff = latest.TimeSeconds - windowSeconds;

        int matches = 0;
        for (int i = 0; i < _count; i++)
        {
            if (_buffer[IndexFromOldest(i)].TimeSeconds >= cutoff)
            {
                matches++;
            }
        }

        if (matches == 0)
        {
            return [];
        }

        var result = new TelemetrySample[matches];
        int target = 0;
        for (int i = 0; i < _count; i++)
        {
            TelemetrySample sample = _buffer[IndexFromOldest(i)];
            if (sample.TimeSeconds >= cutoff)
            {
                result[target++] = sample;
            }
        }

        return result;
    }

    private int IndexFromOldest(int offset) => (_start + offset) % Capacity;
}
