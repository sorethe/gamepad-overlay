using System.Text.Json.Serialization;
using GamepadOverlay.Core.Appearance;
using GamepadOverlay.Core.Telemetry;

namespace GamepadOverlay.Core;

/// <summary>
/// Persisted application settings. Values are constrained by
/// <see cref="Normalize"/>, which is applied after load and before save.
/// Appearance (including window opacity and dimensions) lives in
/// <see cref="Appearance"/>; the <see cref="Opacity"/>, <see cref="OverlayWidth"/>
/// and <see cref="OverlayHeight"/> properties are backward-compatible
/// forwarding accessors for the existing UI and are not persisted separately.
/// </summary>
[JsonConverter(typeof(AppSettingsJsonConverter))]
public sealed class AppSettings
{
    public const double MinOpacity = OverlayAppearance.MinOverlayOpacity;
    public const double MaxOpacity = OverlayAppearance.MaxOverlayOpacity;
    public const double MinOverlayWidth = OverlayAppearance.MinWidth;
    public const double MaxOverlayWidth = OverlayAppearance.MaxWidth;
    public const double MinOverlayHeight = OverlayAppearance.MinHeight;
    public const double MaxOverlayHeight = OverlayAppearance.MaxHeight;
    public const int MinDeadzonePercent = 0;
    public const int MaxDeadzonePercent = 20;
    public const int MaxControllerIndex = 3;

    private AppearanceSettings? _appearance = AppearanceSettings.CreateDefault();
    private TelemetrySettings? _telemetry = new();

    /// <summary>
    /// Current appearance, custom profiles and active profile name. This is the
    /// single persisted home for visual settings.
    /// </summary>
    public AppearanceSettings Appearance
    {
        get => _appearance ??= AppearanceSettings.CreateDefault();
        set => _appearance = value ?? AppearanceSettings.CreateDefault();
    }

    /// <summary>
    /// Persisted telemetry dashboard settings. Live telemetry sampling is
    /// driven by the app loop; this class only stores configuration.
    /// </summary>
    public TelemetrySettings Telemetry
    {
        get => _telemetry ??= new TelemetrySettings();
        set => _telemetry = value ?? new TelemetrySettings();
    }

    [JsonIgnore]
    public double Opacity
    {
        get => Appearance.Current.OverlayOpacity;
        set => Appearance.Current.OverlayOpacity = value;
    }

    [JsonIgnore]
    public double OverlayWidth
    {
        get => Appearance.Current.Width;
        set => Appearance.Current.Width = value;
    }

    [JsonIgnore]
    public double OverlayHeight
    {
        get => Appearance.Current.Height;
        set => Appearance.Current.Height = value;
    }

    public bool HasPosition { get; set; }
    public int PositionX { get; set; }
    public int PositionY { get; set; }

    public bool ClickThrough { get; set; } = true;
    public int ControllerIndex { get; set; } = -1;
    public int DeadzonePercent { get; set; } = 3;
    public HotkeyConfig Hotkey { get; set; } = HotkeyConfig.Default;

    public void Normalize()
    {
        Appearance.Normalize();
        Telemetry.Normalize();

        if (ControllerIndex is < -1 or > MaxControllerIndex)
        {
            ControllerIndex = -1;
        }

        DeadzonePercent = Math.Clamp(DeadzonePercent, MinDeadzonePercent, MaxDeadzonePercent);

        HotkeyModifiers knownModifiers =
            HotkeyModifiers.Alt | HotkeyModifiers.Control | HotkeyModifiers.Shift | HotkeyModifiers.Win;
        HotkeyModifiers modifiers = Hotkey.Modifiers & knownModifiers;
        if (modifiers == HotkeyModifiers.None || Hotkey.VirtualKey is <= 0 or >= 0x100)
        {
            Hotkey = HotkeyConfig.Default;
        }
        else
        {
            Hotkey = new HotkeyConfig(modifiers, Hotkey.VirtualKey);
        }
    }

    public AppSettings Clone() => new()
    {
        Appearance = Appearance.Clone(),
        HasPosition = HasPosition,
        PositionX = PositionX,
        PositionY = PositionY,
        ClickThrough = ClickThrough,
        ControllerIndex = ControllerIndex,
        DeadzonePercent = DeadzonePercent,
        Hotkey = Hotkey,
        Telemetry = Telemetry.Clone(),
    };
}
