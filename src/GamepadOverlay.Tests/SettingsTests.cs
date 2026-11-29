using System.Text.Json;
using System.Text.Json.Serialization;
using GamepadOverlay.Core;
using Xunit;

namespace GamepadOverlay.Tests;

public class SettingsTests
{
    [Fact]
    public void Defaults_AreSane()
    {
        var settings = new AppSettings();
        settings.Normalize();

        Assert.Equal(0.85, settings.Opacity);
        Assert.Equal(236.0, settings.OverlayWidth);
        Assert.Equal(196.0, settings.OverlayHeight);
        Assert.True(settings.ClickThrough);
        Assert.Equal(-1, settings.ControllerIndex);
        Assert.Equal(3, settings.DeadzonePercent);
        Assert.Equal(HotkeyConfig.Default, settings.Hotkey);
        Assert.True(settings.Hotkey.IsValid);
    }

    [Fact]
    public void Normalize_ClampsAndRepairsInvalidValues()
    {
        var settings = new AppSettings
        {
            Opacity = double.NaN,
            OverlayWidth = 10,
            OverlayHeight = 5000,
            ControllerIndex = 99,
            DeadzonePercent = -4,
            Hotkey = new HotkeyConfig(HotkeyModifiers.None, 0),
        };

        settings.Normalize();

        Assert.Equal(0.85, settings.Opacity);
        Assert.Equal(AppSettings.MinOverlayWidth, settings.OverlayWidth);
        Assert.Equal(AppSettings.MaxOverlayHeight, settings.OverlayHeight);
        Assert.Equal(-1, settings.ControllerIndex);
        Assert.Equal(0, settings.DeadzonePercent);
        Assert.Equal(HotkeyConfig.Default, settings.Hotkey);
    }

    [Fact]
    public void Normalize_StripsUnknownHotkeyModifiers()
    {
        var settings = new AppSettings
        {
            Hotkey = new HotkeyConfig((HotkeyModifiers)0x100 | HotkeyModifiers.Control, 0x41),
        };

        settings.Normalize();

        Assert.Equal(new HotkeyConfig(HotkeyModifiers.Control, 0x41), settings.Hotkey);
    }

    [Fact]
    public void Clone_IsIndependent()
    {
        var original = new AppSettings { Opacity = 0.5, PositionX = 7, HasPosition = true };
        AppSettings copy = original.Clone();

        copy.Opacity = 0.9;

        Assert.Equal(0.5, original.Opacity);
        Assert.Equal(0.9, copy.Opacity);
        Assert.Equal(7, copy.PositionX);
        Assert.True(copy.HasPosition);
    }

    [Fact]
    public void JsonRoundTrip_PreservesSettingsAndOmitsComputedProperties()
    {
        var options = new JsonSerializerOptions
        {
            WriteIndented = true,
            Converters = { new JsonStringEnumConverter() },
        };

        var original = new AppSettings
        {
            Opacity = 0.42,
            OverlayWidth = 310,
            OverlayHeight = 240,
            HasPosition = true,
            PositionX = -25,
            PositionY = 40,
            ClickThrough = false,
            ControllerIndex = 2,
            DeadzonePercent = 7,
            Hotkey = new HotkeyConfig(HotkeyModifiers.Alt | HotkeyModifiers.Win, 0x42),
        };

        string json = JsonSerializer.Serialize(original, options);
        Assert.DoesNotContain("IsValid", json);

        AppSettings? restored = JsonSerializer.Deserialize<AppSettings>(json, options);
        Assert.NotNull(restored);
        restored.Normalize();

        Assert.Equal(original.Opacity, restored.Opacity);
        Assert.Equal(original.OverlayWidth, restored.OverlayWidth);
        Assert.Equal(original.OverlayHeight, restored.OverlayHeight);
        Assert.Equal(original.HasPosition, restored.HasPosition);
        Assert.Equal(original.PositionX, restored.PositionX);
        Assert.Equal(original.PositionY, restored.PositionY);
        Assert.Equal(original.ClickThrough, restored.ClickThrough);
        Assert.Equal(original.ControllerIndex, restored.ControllerIndex);
        Assert.Equal(original.DeadzonePercent, restored.DeadzonePercent);
        Assert.Equal(original.Hotkey, restored.Hotkey);
    }
}
