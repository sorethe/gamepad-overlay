using System.Text.Json;
using System.Text.Json.Serialization;
using GamepadOverlay.Core;
using GamepadOverlay.Core.Appearance;
using GamepadOverlay.Core.Telemetry;
using Xunit;

namespace GamepadOverlay.Tests;

public class TelemetrySettingsTests
{
    private static JsonSerializerOptions CreateOptions() => new()
    {
        WriteIndented = true,
        Converters = { new JsonStringEnumConverter() },
    };

    [Fact]
    public void Defaults_MatchDocumentedValues()
    {
        var settings = new TelemetrySettings();
        settings.Normalize();

        Assert.True(settings.CollectionEnabled);
        Assert.True(settings.ShowThrottle);
        Assert.True(settings.ShowBrake);
        Assert.True(settings.ShowSteering);
        Assert.True(settings.ShowCombined);
        Assert.Equal(15.0, settings.HistorySeconds);
        Assert.Equal(20.0, settings.SampleIntervalMilliseconds);
        Assert.Equal(1.0, settings.DashboardOpacity);
        Assert.False(settings.HasDashboardPosition);
        Assert.Equal(1000.0, settings.DashboardWidth);
        Assert.Equal(720.0, settings.DashboardHeight);
        Assert.Equal(1.0, settings.LayoutDensity);
        Assert.Equal(RgbaColor.Parse("#FF16181D"), settings.BackgroundColor);
        Assert.Equal(RgbaColor.Parse("#FF22252C"), settings.SurfaceColor);
        Assert.Equal(RgbaColor.Parse("#FFF3F4F6"), settings.TextColor);
        Assert.Equal(RgbaColor.Parse("#FF9CA3AF"), settings.MutedTextColor);
        Assert.Equal(RgbaColor.Parse("#33FFFFFF"), settings.GridColor);
        Assert.Equal(RgbaColor.Parse("#FF22C55E"), settings.ThrottleColor);
        Assert.Equal(RgbaColor.Parse("#FFF59E0B"), settings.BrakeColor);
        Assert.Equal(RgbaColor.Parse("#FF3B82F6"), settings.SteeringColor);
        Assert.Equal(RgbaColor.Parse("#FFA855F7"), settings.CombinedColor);
        Assert.True(settings.AutoSaveSessions);
        Assert.Equal(30, settings.MaxRecordingMinutes);
    }

    [Fact]
    public void Normalize_ClampsBoundedValues()
    {
        var settings = new TelemetrySettings
        {
            HistorySeconds = 1.0,
            SampleIntervalMilliseconds = 1000.0,
            DashboardOpacity = 0.1,
            DashboardWidth = 100.0,
            DashboardHeight = 9000.0,
            LayoutDensity = 5.0,
            MaxRecordingMinutes = 0,
        };

        settings.Normalize();

        Assert.Equal(3.0, settings.HistorySeconds);
        Assert.Equal(200.0, settings.SampleIntervalMilliseconds);
        Assert.Equal(0.3, settings.DashboardOpacity);
        Assert.Equal(760.0, settings.DashboardWidth);
        Assert.Equal(1600.0, settings.DashboardHeight);
        Assert.Equal(1.4, settings.LayoutDensity);
        Assert.Equal(1, settings.MaxRecordingMinutes);
    }

    [Fact]
    public void Normalize_NonFiniteRestoresDefaults()
    {
        var settings = new TelemetrySettings
        {
            HistorySeconds = double.NaN,
            SampleIntervalMilliseconds = double.PositiveInfinity,
            DashboardOpacity = double.NaN,
            DashboardWidth = double.NegativeInfinity,
            DashboardHeight = double.NaN,
            LayoutDensity = double.PositiveInfinity,
            MaxRecordingMinutes = 500,
        };

        settings.Normalize();

        Assert.Equal(15.0, settings.HistorySeconds);
        Assert.Equal(20.0, settings.SampleIntervalMilliseconds);
        Assert.Equal(1.0, settings.DashboardOpacity);
        Assert.Equal(1000.0, settings.DashboardWidth);
        Assert.Equal(720.0, settings.DashboardHeight);
        Assert.Equal(1.0, settings.LayoutDensity);
        Assert.Equal(120, settings.MaxRecordingMinutes);
    }

    [Fact]
    public void Clone_IsIndependent()
    {
        var settings = new TelemetrySettings
        {
            HistorySeconds = 42.0,
            HasDashboardPosition = true,
            DashboardX = 12,
            DashboardY = -4,
        };

        TelemetrySettings copy = settings.Clone();
        copy.HistorySeconds = 7.0;
        copy.DashboardX = 99;

        Assert.Equal(42.0, settings.HistorySeconds);
        Assert.Equal(12, settings.DashboardX);
        Assert.Equal(7.0, copy.HistorySeconds);
        Assert.Equal(99, copy.DashboardX);
    }

    [Fact]
    public void AppSettings_JsonRoundTrip_PreservesTelemetry()
    {
        JsonSerializerOptions options = CreateOptions();
        var original = new AppSettings();
        original.Telemetry.HistorySeconds = 33.0;
        original.Telemetry.SampleIntervalMilliseconds = 50.0;
        original.Telemetry.DashboardOpacity = 0.75;
        original.Telemetry.LayoutDensity = 1.25;
        original.Telemetry.HasDashboardPosition = true;
        original.Telemetry.DashboardX = 120;
        original.Telemetry.DashboardY = 80;
        original.Telemetry.DashboardWidth = 1440.0;
        original.Telemetry.DashboardHeight = 900.0;
        original.Telemetry.ShowCombined = false;
        original.Telemetry.AutoSaveSessions = false;
        original.Telemetry.MaxRecordingMinutes = 45;
        original.Telemetry.ThrottleColor = RgbaColor.Parse("#FF112233");
        original.Telemetry.BackgroundColor = RgbaColor.Parse("#80101010");

        string json = JsonSerializer.Serialize(original, options);
        Assert.Contains("Telemetry", json);
        Assert.Contains("HistorySeconds", json);

        AppSettings? restored = JsonSerializer.Deserialize<AppSettings>(json, options);
        Assert.NotNull(restored);
        restored.Normalize();

        Assert.Equal(33.0, restored.Telemetry.HistorySeconds);
        Assert.Equal(50.0, restored.Telemetry.SampleIntervalMilliseconds);
        Assert.Equal(0.75, restored.Telemetry.DashboardOpacity);
        Assert.Equal(1.25, restored.Telemetry.LayoutDensity);
        Assert.True(restored.Telemetry.HasDashboardPosition);
        Assert.Equal(120, restored.Telemetry.DashboardX);
        Assert.Equal(80, restored.Telemetry.DashboardY);
        Assert.Equal(1440.0, restored.Telemetry.DashboardWidth);
        Assert.Equal(900.0, restored.Telemetry.DashboardHeight);
        Assert.False(restored.Telemetry.ShowCombined);
        Assert.False(restored.Telemetry.AutoSaveSessions);
        Assert.Equal(45, restored.Telemetry.MaxRecordingMinutes);
        Assert.Equal(RgbaColor.Parse("#FF112233"), restored.Telemetry.ThrottleColor);
        Assert.Equal(RgbaColor.Parse("#80101010"), restored.Telemetry.BackgroundColor);
    }

    [Fact]
    public void AppSettings_LegacyJsonWithoutTelemetry_GetsDefaults()
    {
        AppSettings? restored = JsonSerializer.Deserialize<AppSettings>("{}", CreateOptions());

        Assert.NotNull(restored);
        restored.Normalize();
        Assert.NotNull(restored.Telemetry);
        Assert.Equal(15.0, restored.Telemetry.HistorySeconds);
        Assert.Equal(1000.0, restored.Telemetry.DashboardWidth);
        Assert.True(restored.Telemetry.CollectionEnabled);
    }

    [Fact]
    public void AppSettings_Clone_CopiesTelemetryIndependently()
    {
        var settings = new AppSettings();
        settings.Telemetry.HistorySeconds = 60.0;

        AppSettings clone = settings.Clone();
        clone.Telemetry.HistorySeconds = 10.0;

        Assert.Equal(60.0, settings.Telemetry.HistorySeconds);
        Assert.Equal(10.0, clone.Telemetry.HistorySeconds);
    }
}
