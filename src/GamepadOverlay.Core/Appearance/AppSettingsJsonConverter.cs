using System.Text.Json;
using System.Text.Json.Serialization;
using GamepadOverlay.Core.Telemetry;

namespace GamepadOverlay.Core.Appearance;

/// <summary>
/// Persists <see cref="AppSettings"/> with the appearance block as the single
/// source of truth for opacity and dimensions. Files written by older versions
/// store <c>Opacity</c>, <c>OverlayWidth</c> and <c>OverlayHeight</c> at the top
/// level; those values are migrated into <c>Appearance.Current</c> when no
/// appearance block exists. If both forms are present the appearance block
/// wins, and the legacy keys are never written again.
/// </summary>
public sealed class AppSettingsJsonConverter : JsonConverter<AppSettings>
{
    public override AppSettings Read(
        ref Utf8JsonReader reader,
        Type typeToConvert,
        JsonSerializerOptions options)
    {
        PersistedSettings persisted =
            JsonSerializer.Deserialize<PersistedSettings>(ref reader, options) ??
            throw new JsonException("Settings JSON is empty.");

        var settings = new AppSettings();

        if (persisted.Appearance is not null)
        {
            settings.Appearance = persisted.Appearance;
        }
        else
        {
            OverlayAppearance appearance = settings.Appearance.Current;
            OverlayAppearance defaults = OverlayAppearance.CreateDefault();
            bool legacyChanged = false;
            if (persisted.Opacity is double opacity)
            {
                appearance.OverlayOpacity = opacity;
                legacyChanged |= opacity != defaults.OverlayOpacity;
            }

            if (persisted.OverlayWidth is double width)
            {
                appearance.Width = width;
                legacyChanged |= width != defaults.Width;
            }

            if (persisted.OverlayHeight is double height)
            {
                appearance.Height = height;
                legacyChanged |= height != defaults.Height;
            }

            if (legacyChanged)
            {
                // The old file has no profile concept; do not claim it matches
                // the shipped Default preset when the migrated values differ.
                settings.Appearance.ActiveProfileName = null;
            }
        }

        settings.HasPosition = persisted.HasPosition;
        settings.PositionX = persisted.PositionX;
        settings.PositionY = persisted.PositionY;
        settings.ClickThrough = persisted.ClickThrough;
        settings.ControllerIndex = persisted.ControllerIndex;
        settings.DeadzonePercent = persisted.DeadzonePercent;
        settings.Hotkey = persisted.Hotkey ?? HotkeyConfig.Default;
        settings.Telemetry = persisted.Telemetry ?? new TelemetrySettings();

        return settings;
    }

    public override void Write(
        Utf8JsonWriter writer,
        AppSettings value,
        JsonSerializerOptions options)
    {
        var persisted = new PersistedSettings
        {
            Appearance = value.Appearance,
            HasPosition = value.HasPosition,
            PositionX = value.PositionX,
            PositionY = value.PositionY,
            ClickThrough = value.ClickThrough,
            ControllerIndex = value.ControllerIndex,
            DeadzonePercent = value.DeadzonePercent,
            Hotkey = value.Hotkey,
            Telemetry = value.Telemetry,
        };

        JsonSerializer.Serialize(writer, persisted, options);
    }

    private sealed class PersistedSettings
    {
        // Legacy-only fields. They are read for migration and omitted on write.
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public double? Opacity { get; set; }

        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public double? OverlayWidth { get; set; }

        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public double? OverlayHeight { get; set; }

        public AppearanceSettings? Appearance { get; set; }

        public bool HasPosition { get; set; }

        public int PositionX { get; set; }

        public int PositionY { get; set; }

        public bool ClickThrough { get; set; } = true;

        public int ControllerIndex { get; set; } = -1;

        public int DeadzonePercent { get; set; } = 3;

        public HotkeyConfig? Hotkey { get; set; } = HotkeyConfig.Default;

        public TelemetrySettings? Telemetry { get; set; }
    }
}
