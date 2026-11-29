using GamepadOverlay.Core.Appearance;

namespace GamepadOverlay.Core.Telemetry;

/// <summary>
/// Persisted telemetry dashboard settings. <see cref="Normalize"/> restores
/// defaults for non-finite numbers and clamps every bounded value, so callers
/// can normalize after loading settings or before saving.
/// </summary>
public sealed class TelemetrySettings
{
    public const double MinHistorySeconds = 3.0;
    public const double MaxHistorySeconds = 120.0;
    public const double DefaultHistorySeconds = 15.0;
    public const double MinSampleIntervalMilliseconds = 10.0;
    public const double MaxSampleIntervalMilliseconds = 200.0;
    public const double DefaultSampleIntervalMilliseconds = 20.0;
    public const double MinDashboardOpacity = 0.3;
    public const double MaxDashboardOpacity = 1.0;
    public const double MinDashboardWidth = 760.0;
    public const double MaxDashboardWidth = 2560.0;
    public const double DefaultDashboardWidth = 1000.0;
    public const double MinDashboardHeight = 520.0;
    public const double MaxDashboardHeight = 1600.0;
    public const double DefaultDashboardHeight = 720.0;
    public const double MinLayoutDensity = 0.8;
    public const double MaxLayoutDensity = 1.4;
    public const int MinAllowedRecordingMinutes = 1;
    public const int MaxAllowedRecordingMinutes = 120;
    public const int DefaultRecordingMinutes = 30;

    /// <summary>Whether live samples are collected and displayed.</summary>
    public bool CollectionEnabled { get; set; } = true;

    /// <summary>Show the throttle trace.</summary>
    public bool ShowThrottle { get; set; } = true;

    /// <summary>Show the brake trace.</summary>
    public bool ShowBrake { get; set; } = true;

    /// <summary>Show the steering trace.</summary>
    public bool ShowSteering { get; set; } = true;

    /// <summary>Show the combined throttle/brake trace.</summary>
    public bool ShowCombined { get; set; } = true;

    /// <summary>Live history window in seconds (3-120).</summary>
    public double HistorySeconds { get; set; } = DefaultHistorySeconds;

    /// <summary>Preferred sampling interval in milliseconds (10-200).</summary>
    public double SampleIntervalMilliseconds { get; set; } = DefaultSampleIntervalMilliseconds;

    /// <summary>Dashboard window opacity (0.3-1.0).</summary>
    public double DashboardOpacity { get; set; } = MaxDashboardOpacity;

    /// <summary>Whether the dashboard has a saved screen position.</summary>
    public bool HasDashboardPosition { get; set; }

    /// <summary>Saved dashboard screen X coordinate.</summary>
    public int DashboardX { get; set; }

    /// <summary>Saved dashboard screen Y coordinate.</summary>
    public int DashboardY { get; set; }

    /// <summary>Dashboard width in device-independent pixels (760-2560).</summary>
    public double DashboardWidth { get; set; } = DefaultDashboardWidth;

    /// <summary>Dashboard height in device-independent pixels (520-1600).</summary>
    public double DashboardHeight { get; set; } = DefaultDashboardHeight;

    /// <summary>Layout density multiplier (0.8-1.4).</summary>
    public double LayoutDensity { get; set; } = 1.0;

    public RgbaColor BackgroundColor { get; set; } = RgbaColor.Parse("#FF16181D");

    public RgbaColor SurfaceColor { get; set; } = RgbaColor.Parse("#FF22252C");

    public RgbaColor TextColor { get; set; } = RgbaColor.Parse("#FFF3F4F6");

    public RgbaColor MutedTextColor { get; set; } = RgbaColor.Parse("#FF9CA3AF");

    public RgbaColor GridColor { get; set; } = RgbaColor.Parse("#33FFFFFF");

    public RgbaColor ThrottleColor { get; set; } = RgbaColor.Parse("#FF22C55E");

    public RgbaColor BrakeColor { get; set; } = RgbaColor.Parse("#FFF59E0B");

    public RgbaColor SteeringColor { get; set; } = RgbaColor.Parse("#FF3B82F6");

    public RgbaColor CombinedColor { get; set; } = RgbaColor.Parse("#FFA855F7");

    /// <summary>Whether completed recording sessions are saved automatically.</summary>
    public bool AutoSaveSessions { get; set; } = true;

    /// <summary>Maximum recording length in minutes (1-120).</summary>
    public int MaxRecordingMinutes { get; set; } = DefaultRecordingMinutes;

    /// <summary>Clamps bounded values and restores defaults for non-finite numbers.</summary>
    public void Normalize()
    {
        HistorySeconds = Clamp(
            HistorySeconds,
            MinHistorySeconds,
            MaxHistorySeconds,
            DefaultHistorySeconds);
        SampleIntervalMilliseconds = Clamp(
            SampleIntervalMilliseconds,
            MinSampleIntervalMilliseconds,
            MaxSampleIntervalMilliseconds,
            DefaultSampleIntervalMilliseconds);
        DashboardOpacity = Clamp(
            DashboardOpacity,
            MinDashboardOpacity,
            MaxDashboardOpacity,
            1.0);
        DashboardWidth = Clamp(
            DashboardWidth,
            MinDashboardWidth,
            MaxDashboardWidth,
            DefaultDashboardWidth);
        DashboardHeight = Clamp(
            DashboardHeight,
            MinDashboardHeight,
            MaxDashboardHeight,
            DefaultDashboardHeight);
        LayoutDensity = Clamp(LayoutDensity, MinLayoutDensity, MaxLayoutDensity, 1.0);
        MaxRecordingMinutes = Math.Clamp(
            MaxRecordingMinutes,
            MinAllowedRecordingMinutes,
            MaxAllowedRecordingMinutes);
    }

    /// <summary>Returns an independent copy of these settings.</summary>
    public TelemetrySettings Clone() => (TelemetrySettings)MemberwiseClone();

    private static double Clamp(double value, double min, double max, double fallback) =>
        double.IsFinite(value) ? Math.Clamp(value, min, max) : fallback;
}
