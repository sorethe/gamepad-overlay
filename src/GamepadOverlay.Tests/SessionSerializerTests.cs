using GamepadOverlay.Core;
using GamepadOverlay.Core.Telemetry;
using Xunit;

namespace GamepadOverlay.Tests;

public class SessionSerializerTests
{
    private static SessionDocument CreateDocument()
    {
        var document = new SessionDocument
        {
            Name = "Test session",
            CreatedAt = new DateTimeOffset(2026, 5, 6, 7, 8, 9, TimeSpan.Zero),
            ControllerIndex = 1,
            SampleIntervalMilliseconds = 20.0,
            DurationSeconds = 999.0,
        };
        document.Samples.Add(new SessionSample
        {
            TimeSeconds = 0.0,
            Connected = true,
            ThrottlePercent = 25.0,
            BrakePercent = 5.0,
            SteeringPercent = -10.0,
            LeftStickYPercent = 30.0,
            RightStickXPercent = 40.0,
            RightStickYPercent = -50.0,
            Buttons = GamepadButtons.A,
            ControllerIndex = 1,
        });
        document.Samples.Add(new SessionSample
        {
            TimeSeconds = 1.5,
            Connected = false,
            ThrottlePercent = 0.0,
            BrakePercent = 0.0,
            SteeringPercent = 0.0,
            Buttons = GamepadButtons.None,
            ControllerIndex = -1,
        });
        document.Samples.Add(new SessionSample
        {
            TimeSeconds = 3.0,
            Connected = true,
            ThrottlePercent = 100.0,
            BrakePercent = 50.0,
            SteeringPercent = 75.0,
            Buttons = GamepadButtons.B | GamepadButtons.Start,
            ControllerIndex = 1,
        });
        return document;
    }

    [Fact]
    public void RoundTrip_PreservesDocumentAndUsesShortNames()
    {
        string json = SessionSerializer.Serialize(CreateDocument());

        Assert.Contains("\"t\":", json);
        Assert.Contains("\"c\":", json);
        Assert.Contains("\"lt\":", json);
        Assert.Contains("\"b\":", json);
        Assert.DoesNotContain("TimeSeconds", json);

        Assert.True(SessionSerializer.TryDeserialize(json, out SessionDocument? restored, out string error), error);
        Assert.NotNull(restored);
        Assert.True(string.IsNullOrEmpty(error));
        Assert.Equal(SessionDocument.FormatName, restored.Format);
        Assert.Equal(1, restored.SchemaVersion);
        Assert.Equal("Test session", restored.Name);
        Assert.Equal(ControllerIndexOne, restored.ControllerIndex);
        Assert.Equal(20.0, restored.SampleIntervalMilliseconds);
        Assert.Equal(3.0, restored.DurationSeconds, 9);
        Assert.Equal(3, restored.Samples.Count);
        Assert.Equal(0.0, restored.Samples[0].TimeSeconds);
        Assert.Equal(25.0, restored.Samples[0].ThrottlePercent);
        Assert.Equal(GamepadButtons.A, restored.Samples[0].Buttons);
        Assert.False(restored.Samples[1].Connected);
        Assert.Equal(GamepadButtons.B | GamepadButtons.Start, restored.Samples[2].Buttons);
        Assert.Equal(75.0, restored.Samples[2].SteeringPercent);
    }

    private const int ControllerIndexOne = 1;

    [Fact]
    public void Serialize_DoesNotMutateInputDocument()
    {
        SessionDocument document = CreateDocument();

        SessionSerializer.Serialize(document);

        Assert.Equal(999.0, document.DurationSeconds);
    }

    [Fact]
    public void TryDeserialize_WrongFormat_Rejected()
    {
        string json = SessionSerializer.Serialize(CreateDocument())
            .Replace("GamepadOverlay.Session", "SomeOther.Thing");

        Assert.False(SessionSerializer.TryDeserialize(json, out _, out string error));
        Assert.Contains("format", error);
    }

    [Fact]
    public void TryDeserialize_MissingFormatOrSchema_Rejected()
    {
        Assert.False(SessionSerializer.TryDeserialize("{}", out _, out string error));
        Assert.Contains("format", error);

        Assert.False(SessionSerializer.TryDeserialize(
            "{\"format\":\"GamepadOverlay.Session\",\"samples\":[]}",
            out _,
            out error));
        Assert.Contains("schema", error);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(2)]
    [InlineData(99)]
    public void TryDeserialize_UnsupportedSchema_Rejected(int schemaVersion)
    {
        string json = $"{{\"format\":\"GamepadOverlay.Session\",\"schemaVersion\":{schemaVersion},\"samples\":[]}}";

        Assert.False(SessionSerializer.TryDeserialize(json, out _, out string error));
        Assert.Contains("schema", error);
    }

    [Fact]
    public void TryDeserialize_CorruptJson_Rejected()
    {
        Assert.False(SessionSerializer.TryDeserialize("{not json", out _, out string error));
        Assert.False(string.IsNullOrEmpty(error));

        Assert.False(SessionSerializer.TryDeserialize("[]", out _, out error));
        Assert.False(string.IsNullOrEmpty(error));
    }

    [Fact]
    public void TryDeserialize_EmptyOrNullRejected()
    {
        Assert.False(SessionSerializer.TryDeserialize(null, out _, out string error));
        Assert.Contains("empty", error);
        Assert.False(SessionSerializer.TryDeserialize("  ", out _, out error));
        Assert.False(string.IsNullOrEmpty(error));
    }

    [Fact]
    public void TryDeserialize_NonMonotonicTimesRejected()
    {
        SessionDocument document = CreateDocument();
        document.Samples[1].TimeSeconds = 3.0;
        document.Samples[2].TimeSeconds = 1.0;
        string json = SessionSerializer.Serialize(document);

        Assert.False(SessionSerializer.TryDeserialize(json, out _, out string error));
        Assert.Contains("monotonic", error);
    }

    [Fact]
    public void TryDeserialize_TooManySamples_Rejected()
    {
        var builder = new System.Text.StringBuilder();
        builder.Append("{\"format\":\"GamepadOverlay.Session\",\"schemaVersion\":1,\"samples\":[");
        for (int i = 0; i <= SessionSerializer.MaxSamples; i++)
        {
            if (i > 0)
            {
                builder.Append(',');
            }

            builder.Append("{}");
        }

        builder.Append("]}");

        Assert.False(SessionSerializer.TryDeserialize(builder.ToString(), out _, out string error));
        Assert.Contains("more than", error);
    }

    [Fact]
    public void TryDeserialize_NullSampleRejected()
    {
        const string json =
            "{\"format\":\"GamepadOverlay.Session\",\"schemaVersion\":1,\"samples\":[null]}";

        Assert.False(SessionSerializer.TryDeserialize(json, out _, out string error));
        Assert.Contains("null sample", error);
    }

    [Fact]
    public void TryDeserialize_NonFiniteValuesRejected()
    {
        const string json =
            "{\"format\":\"GamepadOverlay.Session\",\"schemaVersion\":1,\"samples\":[{\"t\":0,\"lt\":\"NaN\"}]}";

        Assert.False(SessionSerializer.TryDeserialize(json, out _, out string error));
        Assert.False(string.IsNullOrEmpty(error));
    }

    [Fact]
    public void TryDeserialize_NegativeTimeRejected()
    {
        string json = SessionSerializer.Serialize(CreateDocument())
            .Replace("\"t\":0", "\"t\":-1");

        Assert.False(SessionSerializer.TryDeserialize(json, out _, out string error));
        Assert.Contains("negative", error);
    }

    [Fact]
    public void TryDeserialize_RecomputesDurationAndClampsValues()
    {
        const string json =
            "{\"format\":\"GamepadOverlay.Session\",\"schemaVersion\":1,\"durationSeconds\":999," +
            "\"samples\":[{\"t\":0,\"lt\":150,\"rt\":-5,\"sx\":200}," +
            "{\"t\":2,\"lt\":10},{\"t\":4,\"lt\":20}]}";

        Assert.True(SessionSerializer.TryDeserialize(json, out SessionDocument? document, out string error), error);
        Assert.NotNull(document);
        Assert.Equal(4.0, document.DurationSeconds, 9);
        Assert.Equal(100.0, document.Samples[0].ThrottlePercent);
        Assert.Equal(0.0, document.Samples[0].BrakePercent);
        Assert.Equal(100.0, document.Samples[0].SteeringPercent);
    }

    [Fact]
    public void EmptySession_RoundTrips()
    {
        var document = new SessionDocument
        {
            Name = null,
            CreatedAt = DateTimeOffset.UnixEpoch,
        };

        string json = SessionSerializer.Serialize(document);
        Assert.True(SessionSerializer.TryDeserialize(json, out SessionDocument? restored, out string error), error);
        Assert.NotNull(restored);
        Assert.Empty(restored.Samples);
        Assert.Equal(0.0, restored.DurationSeconds);
        Assert.Null(restored.Name);
    }

    [Fact]
    public void RoundTrip_PlaybackAndAnalytics_PreserveLeftTriggerThrottleRightTriggerBrake()
    {
        var model = new OverlayModel();
        var document = new SessionDocument
        {
            Name = "Trigger semantics",
            CreatedAt = new DateTimeOffset(2026, 5, 6, 7, 8, 9, TimeSpan.Zero),
            ControllerIndex = 0,
            SampleIntervalMilliseconds = 1000.0,
        };
        RawGamepadState[] states =
        [
            new(LeftTrigger: 255, RightTrigger: 0, LeftThumbX: 0, LeftThumbY: 0),
            new(LeftTrigger: 0, RightTrigger: 255, LeftThumbX: 0, LeftThumbY: 0),
        ];
        for (int i = 0; i < states.Length; i++)
        {
            ControllerFrame frame = ControllerFrame.From(0, states[i]);
            document.Samples.Add(SessionSample.From(
                TelemetrySample.From(frame, model.Update(frame), i)));
        }

        string json = SessionSerializer.Serialize(document);
        Assert.Contains("\"lt\":100", json);
        Assert.Contains("\"rt\":100", json);

        Assert.True(SessionSerializer.TryDeserialize(json, out SessionDocument? restored, out string error), error);
        Assert.NotNull(restored);
        Assert.Equal(100.0, restored.Samples[0].ThrottlePercent, 6);
        Assert.Equal(0.0, restored.Samples[0].BrakePercent, 6);
        Assert.Equal(0.0, restored.Samples[1].ThrottlePercent, 6);
        Assert.Equal(100.0, restored.Samples[1].BrakePercent, 6);

        var player = new SessionPlayer();
        player.Load(restored);
        Assert.NotNull(player.CurrentSample);
        Assert.Equal(100.0, player.CurrentSample!.Value.ThrottlePercent, 6);
        Assert.Equal(0.0, player.CurrentSample!.Value.BrakePercent, 6);

        player.Seek(1.0);
        Assert.NotNull(player.CurrentSample);
        Assert.Equal(0.0, player.CurrentSample!.Value.ThrottlePercent, 6);
        Assert.Equal(100.0, player.CurrentSample!.Value.BrakePercent, 6);

        TelemetryStatistics statistics = TelemetryAnalytics.Calculate(
            restored.Samples.Select(sample => sample.ToSample()).ToArray());
        Assert.Equal(50.0, statistics.AverageThrottle, 6);
        Assert.Equal(50.0, statistics.AverageBrake, 6);
        Assert.Equal(100.0, statistics.MaxThrottle, 6);
        Assert.Equal(100.0, statistics.MaxBrake, 6);
        Assert.Equal(1.0, statistics.BrakeDurationSeconds, 6);
        Assert.Equal(0.0, statistics.SimultaneousPedalDurationSeconds, 6);
    }

    [Fact]
    public void DeserializedSample_ConvertsToTelemetrySample()
    {
        string json = SessionSerializer.Serialize(CreateDocument());
        Assert.True(SessionSerializer.TryDeserialize(json, out SessionDocument? document, out _));

        TelemetrySample sample = document!.Samples[0].ToSample();
        Assert.Equal(25.0, sample.ThrottlePercent);
        Assert.Equal(-10.0, sample.SteeringPercent);
        Assert.Equal(GamepadButtons.A, sample.Buttons);
    }
}
