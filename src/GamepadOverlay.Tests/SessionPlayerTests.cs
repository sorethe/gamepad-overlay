using GamepadOverlay.Core;
using GamepadOverlay.Core.Telemetry;
using Xunit;

namespace GamepadOverlay.Tests;

public class SessionPlayerTests
{
    private static SessionDocument CreateDocument(params double[] times)
    {
        var document = new SessionDocument();
        foreach (double time in times)
        {
            document.Samples.Add(new SessionSample
            {
                TimeSeconds = time,
                Connected = true,
                ThrottlePercent = time * 10.0,
            });
        }

        return document;
    }

    [Fact]
    public void Load_ComputesDurationAndFirstSample()
    {
        var player = new SessionPlayer();

        player.Load(CreateDocument(0.0, 1.0, 2.0, 3.0));

        Assert.Equal(3.0, player.DurationSeconds, 9);
        Assert.False(player.IsPlaying);
        Assert.Equal(0.0, player.PositionSeconds);
        Assert.Equal(0.0, player.CurrentSample?.TimeSeconds);
    }

    [Fact]
    public void Seek_ClampsAndPicksNearestSample()
    {
        var player = new SessionPlayer();
        player.Load(CreateDocument(0.0, 1.0, 2.0, 3.0));

        player.Seek(1.4);
        Assert.Equal(1.0, player.CurrentSample?.TimeSeconds);

        player.Seek(1.6);
        Assert.Equal(2.0, player.CurrentSample?.TimeSeconds);

        player.Seek(99.0);
        Assert.Equal(3.0, player.PositionSeconds);
        Assert.Equal(3.0, player.CurrentSample?.TimeSeconds);

        player.Seek(-5.0);
        Assert.Equal(0.0, player.PositionSeconds);
        Assert.Equal(0.0, player.CurrentSample?.TimeSeconds);

        player.Seek(double.NaN);
        Assert.Equal(0.0, player.PositionSeconds);
    }

    [Fact]
    public void Advance_UsesSpeedAndStopsAtEnd()
    {
        var player = new SessionPlayer();
        player.Load(CreateDocument(0.0, 1.0, 2.0, 3.0));
        player.Speed = 2.0;

        player.Play();
        Assert.True(player.IsPlaying);

        TelemetrySample? sample = player.Advance(TimeSpan.FromSeconds(0.5));
        Assert.Equal(1.0, player.PositionSeconds, 9);
        Assert.Equal(1.0, sample?.TimeSeconds);

        sample = player.Advance(TimeSpan.FromSeconds(10.0));
        Assert.Equal(3.0, player.PositionSeconds, 9);
        Assert.False(player.IsPlaying);
        Assert.Equal(3.0, sample?.TimeSeconds);
    }

    [Fact]
    public void Pause_PreventsAdvance()
    {
        var player = new SessionPlayer();
        player.Load(CreateDocument(0.0, 1.0, 2.0));
        player.Play();
        player.Advance(TimeSpan.FromSeconds(0.5));

        player.Pause();
        player.Advance(TimeSpan.FromSeconds(2.0));

        Assert.False(player.IsPlaying);
        Assert.Equal(0.5, player.PositionSeconds, 9);
    }

    [Fact]
    public void Play_AtEnd_RestartsFromBeginning()
    {
        var player = new SessionPlayer();
        player.Load(CreateDocument(0.0, 1.0));
        player.Play();
        player.Advance(TimeSpan.FromSeconds(10.0));
        Assert.False(player.IsPlaying);

        player.Play();

        Assert.True(player.IsPlaying);
        Assert.Equal(0.0, player.PositionSeconds);
        Assert.Equal(0.0, player.CurrentSample?.TimeSeconds);
    }

    [Fact]
    public void Stop_ReturnsToStartAndStopsPlayback()
    {
        var player = new SessionPlayer();
        player.Load(CreateDocument(0.0, 1.0, 2.0));
        player.Play();
        player.Seek(1.5);

        player.Stop();

        Assert.False(player.IsPlaying);
        Assert.Equal(0.0, player.PositionSeconds);
        Assert.Equal(0.0, player.CurrentSample?.TimeSeconds);
    }

    [Fact]
    public void EmptySession_HandlesPlaySeekAndAdvance()
    {
        var player = new SessionPlayer();
        player.Load(new SessionDocument());

        Assert.Equal(0.0, player.DurationSeconds);
        Assert.Null(player.CurrentSample);

        player.Play();
        Assert.Null(player.Advance(TimeSpan.FromSeconds(1.0)));
        player.Seek(5.0);
        Assert.Equal(0.0, player.PositionSeconds);
        Assert.Null(player.CurrentSample);
    }

    [Fact]
    public void LoadNull_ClearsPlayer()
    {
        var player = new SessionPlayer();
        player.Load(CreateDocument(0.0, 1.0));

        player.Load(null);

        Assert.Null(player.Session);
        Assert.Null(player.CurrentSample);
        Assert.Equal(0.0, player.DurationSeconds);
    }

    [Theory]
    [InlineData(10.0, 4.0)]
    [InlineData(0.1, 0.25)]
    [InlineData(2.0, 2.0)]
    [InlineData(double.NaN, 1.0)]
    public void Speed_IsClamped(double input, double expected)
    {
        var player = new SessionPlayer();
        player.Speed = input;

        Assert.Equal(expected, player.Speed);
    }

    [Fact]
    public void NonZeroOrigin_UsesRelativePositions()
    {
        var player = new SessionPlayer();
        player.Load(CreateDocument(5.0, 6.0, 7.0));

        Assert.Equal(2.0, player.DurationSeconds, 9);
        Assert.Equal(5.0, player.CurrentSample?.TimeSeconds);

        player.Seek(1.0);
        Assert.Equal(6.0, player.CurrentSample?.TimeSeconds);
    }
}
