using GamepadOverlay.Core;
using GamepadOverlay.Core.Telemetry;
using Xunit;

namespace GamepadOverlay.Tests;

public class SessionRecorderTests
{
    private static TelemetrySample Sample(double time) =>
        new(time, true, 0.0, 0.0, 0.0, 0.0, 0.0, 0.0, GamepadButtons.None, 1);

    private static readonly DateTimeOffset StartTime =
        new(2026, 1, 2, 3, 4, 5, TimeSpan.Zero);

    [Fact]
    public void StartAndStop_ReturnDocumentAndIdleState()
    {
        var recorder = new SessionRecorder();
        recorder.Start(StartTime, 2, "  practice  ");

        Assert.Equal(RecordingState.Recording, recorder.State);
        Assert.Equal(StartTime, recorder.StartedAt);
        Assert.Equal(2, recorder.ControllerIndex);
        Assert.Equal("practice", recorder.Name);

        SessionDocument document = recorder.Stop();

        Assert.Equal(RecordingState.Idle, recorder.State);
        Assert.Equal(SessionDocument.FormatName, document.Format);
        Assert.Equal(StartTime, document.CreatedAt);
        Assert.Equal(2, document.ControllerIndex);
        Assert.Empty(document.Samples);
        Assert.Equal(0.0, document.DurationSeconds);
    }

    [Fact]
    public void TryAdd_AcceptsOnlyWhileRecording()
    {
        var recorder = new SessionRecorder();

        Assert.False(recorder.TryAdd(Sample(0.0)));

        recorder.Start(StartTime, 0);
        Assert.True(recorder.TryAdd(Sample(0.0)));

        recorder.Pause();
        Assert.False(recorder.TryAdd(Sample(1.0)));

        recorder.Resume();
        Assert.True(recorder.TryAdd(Sample(2.0)));
    }

    [Fact]
    public void TryAdd_SkipsNonFiniteSamples()
    {
        var recorder = new SessionRecorder();
        recorder.Start(StartTime, 0);

        Assert.False(recorder.TryAdd(Sample(0.0) with { ThrottlePercent = double.NaN }));
        Assert.False(recorder.TryAdd(Sample(0.0) with { TimeSeconds = double.PositiveInfinity }));
        Assert.Equal(0, recorder.SampleCount);
    }

    [Fact]
    public void TryAdd_RespectsSampleInterval()
    {
        var recorder = new SessionRecorder(1000, 20.0);
        recorder.Start(StartTime, 0);

        Assert.True(recorder.TryAdd(Sample(0.0)));
        Assert.False(recorder.TryAdd(Sample(0.01)));
        Assert.True(recorder.TryAdd(Sample(0.02)));
        Assert.Equal(2, recorder.SampleCount);
        Assert.Equal(0.02, recorder.DurationSeconds, 9);
    }

    [Fact]
    public void PauseResume_DoesNotAdvanceSessionClock()
    {
        var recorder = new SessionRecorder(1000, 20.0);
        recorder.Start(StartTime, 0);
        Assert.True(recorder.TryAdd(Sample(0.0)));
        Assert.True(recorder.TryAdd(Sample(0.02)));
        Assert.Equal(0.02, recorder.DurationSeconds, 9);

        recorder.Pause();
        Assert.Equal(0.02, recorder.DurationSeconds, 9);
        recorder.Resume();

        Assert.True(recorder.TryAdd(Sample(5.0)));
        Assert.Equal(0.02, recorder.DurationSeconds, 9);

        Assert.True(recorder.TryAdd(Sample(5.02)));
        Assert.Equal(0.04, recorder.DurationSeconds, 9);

        SessionDocument document = recorder.Stop();
        Assert.Equal(4, document.Samples.Count);
        Assert.Equal(0.04, document.DurationSeconds, 9);
    }

    [Fact]
    public void Recorder_StopsAtSampleCapAndReportsFull()
    {
        var recorder = new SessionRecorder(3, 0.0);
        recorder.Start(StartTime, 0);

        Assert.True(recorder.TryAdd(Sample(0.0)));
        Assert.True(recorder.TryAdd(Sample(1.0)));
        Assert.True(recorder.TryAdd(Sample(2.0)));
        Assert.True(recorder.IsFull);
        Assert.Equal(3, recorder.SampleCount);

        Assert.False(recorder.TryAdd(Sample(3.0)));
        Assert.Equal(3, recorder.SampleCount);
    }

    [Fact]
    public void Stop_ResetsRecorderForANewSession()
    {
        var recorder = new SessionRecorder(1000, 0.0);
        recorder.Start(StartTime, 0);
        recorder.TryAdd(Sample(0.0));
        recorder.TryAdd(Sample(0.5));

        recorder.Stop();

        Assert.Equal(0, recorder.SampleCount);
        Assert.Equal(0.0, recorder.DurationSeconds);
        Assert.False(recorder.IsFull);
        Assert.Null(recorder.StartedAt);

        recorder.Start(StartTime, 1);
        Assert.True(recorder.TryAdd(Sample(10.0)));
        SessionDocument document = recorder.Stop();
        Assert.Equal(0.0, document.Samples[0].TimeSeconds);
        Assert.Equal(0, document.DurationSeconds);
    }

    [Fact]
    public void Reset_DiscardsAndReturnsToIdle()
    {
        var recorder = new SessionRecorder();
        recorder.Start(StartTime, 0);
        recorder.TryAdd(Sample(0.0));

        recorder.Reset();

        Assert.Equal(RecordingState.Idle, recorder.State);
        Assert.Equal(0, recorder.SampleCount);
        Assert.Null(recorder.StartedAt);
    }

    [Fact]
    public void StateChanged_RaisedForEachTransition()
    {
        var recorder = new SessionRecorder();
        var states = new List<RecordingState>();
        recorder.StateChanged += () => states.Add(recorder.State);

        recorder.Start(StartTime, 0);
        recorder.Pause();
        recorder.Resume();
        recorder.Stop();

        Assert.Equal(
            new[] { RecordingState.Recording, RecordingState.Paused, RecordingState.Recording, RecordingState.Idle },
            states);
    }

    [Fact]
    public void DurationAdvancesOnlyOnAcceptedSamples()
    {
        var recorder = new SessionRecorder(1000, 20.0);
        recorder.Start(StartTime, 0);

        Assert.True(recorder.TryAdd(Sample(10.0)));
        Assert.Equal(0.0, recorder.DurationSeconds);
        Assert.True(recorder.TryAdd(Sample(10.5)));
        Assert.Equal(0.5, recorder.DurationSeconds, 9);
        Assert.False(recorder.TryAdd(Sample(10.51)));
        Assert.Equal(0.5, recorder.DurationSeconds, 9);
    }
}
