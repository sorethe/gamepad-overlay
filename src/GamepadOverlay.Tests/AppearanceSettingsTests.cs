using System.Text.Json;
using GamepadOverlay.Core;
using GamepadOverlay.Core.Appearance;
using Xunit;

namespace GamepadOverlay.Tests;

public class AppearanceSettingsTests
{
    [Fact]
    public void Appearance_IsNeverNullAfterNormalize()
    {
        var settings = new AppSettings { Appearance = null! };
        settings.Appearance.Current = null!;

        settings.Normalize();

        Assert.NotNull(settings.Appearance);
        Assert.NotNull(settings.Appearance.Current);
        Assert.Equal(236.0, settings.OverlayWidth);
        Assert.Equal(196.0, settings.OverlayHeight);
        Assert.Equal(0.85, settings.Opacity);
    }

    [Fact]
    public void AddReplaceAndRemoveProfiles_RespectsNamesAndBuiltIns()
    {
        var settings = new AppearanceSettings();
        var profile = new AppearanceProfile
        {
            Name = "  My Theme  ",
            Appearance = OverlayAppearance.CreateDefault(),
        };
        profile.Appearance.CornerRadius = 2.0;

        Assert.True(settings.AddOrReplaceProfile(profile, out string error), error);
        Assert.Single(settings.CustomProfiles);
        Assert.Equal("My Theme", settings.CustomProfiles[0].Name);
        Assert.False(settings.CustomProfiles[0].IsBuiltIn);
        Assert.Equal(2.0, settings.CustomProfiles[0].Appearance.CornerRadius);

        var replacement = new AppearanceProfile
        {
            Name = "my theme",
            Appearance = OverlayAppearance.CreateDefault(),
        };
        replacement.Appearance.CornerRadius = 7.0;

        Assert.True(settings.AddOrReplaceProfile(replacement, out error), error);
        Assert.Single(settings.CustomProfiles);
        Assert.Equal("my theme", settings.CustomProfiles[0].Name);
        Assert.Equal(7.0, settings.CustomProfiles[0].Appearance.CornerRadius);

        Assert.True(settings.AddOrReplaceProfile(
            new AppearanceProfile { Name = "Second" },
            out error), error);
        Assert.Equal(2, settings.CustomProfiles.Count);
        Assert.True(settings.RemoveProfile("SECOND", out error), error);
        Assert.Single(settings.CustomProfiles);

        Assert.True(settings.ApplyProfile("MY THEME", out error), error);
        Assert.Equal("my theme", settings.ActiveProfileName);

        Assert.True(settings.RemoveProfile("my theme", out error), error);
        Assert.Empty(settings.CustomProfiles);
        Assert.Null(settings.ActiveProfileName);
    }

    [Fact]
    public void AddOrReplace_RejectsBadNamesBuiltInsAndFutureSchemas()
    {
        var settings = new AppearanceSettings();

        Assert.False(settings.AddOrReplaceProfile(
            new AppearanceProfile { Name = "   " },
            out string error));
        Assert.NotEmpty(error);

        Assert.False(settings.AddOrReplaceProfile(
            new AppearanceProfile { Name = new string('x', AppearanceProfile.MaxNameLength + 1) },
            out error));
        Assert.NotEmpty(error);

        Assert.False(settings.AddOrReplaceProfile(
            new AppearanceProfile { Name = "neon" },
            out error));
        Assert.Contains("built-in", error, StringComparison.OrdinalIgnoreCase);

        Assert.False(settings.AddOrReplaceProfile(
            new AppearanceProfile
            {
                Name = "Future",
                SchemaVersion = AppearanceProfile.CurrentSchemaVersion + 1,
            },
            out error));
        Assert.NotEmpty(error);
        Assert.Empty(settings.CustomProfiles);

        Assert.False(settings.RemoveProfile("Default", out error));
        Assert.Contains("built-in", error, StringComparison.OrdinalIgnoreCase);
        Assert.False(settings.RemoveProfile("missing", out error));
    }

    [Fact]
    public void Normalize_DropsInvalidAndDuplicateCustomProfiles()
    {
        var settings = new AppearanceSettings();
        settings.CustomProfiles.Add(new AppearanceProfile { Name = "Default" });
        settings.CustomProfiles.Add(new AppearanceProfile { Name = "  " });
        settings.CustomProfiles.Add(new AppearanceProfile { Name = "Theme" });
        settings.CustomProfiles.Add(new AppearanceProfile { Name = "theme" });
        settings.CustomProfiles.Add(null!);

        settings.Normalize();

        Assert.Single(settings.CustomProfiles);
        Assert.Equal("Theme", settings.CustomProfiles[0].Name);
        Assert.False(settings.CustomProfiles[0].IsBuiltIn);
    }

    [Fact]
    public void ApplyProfile_OnlyChangesAppearanceNotFunctionalSettings()
    {
        var settings = new AppSettings
        {
            ClickThrough = false,
            ControllerIndex = 2,
            DeadzonePercent = 7,
            HasPosition = true,
            PositionX = 11,
            PositionY = 22,
            Hotkey = new HotkeyConfig(HotkeyModifiers.Alt | HotkeyModifiers.Win, 0x42),
        };

        AppSettings original = settings.Clone();

        Assert.True(settings.Appearance.ApplyProfile("Neon", out string error), error);

        Assert.Equal(original.ClickThrough, settings.ClickThrough);
        Assert.Equal(original.ControllerIndex, settings.ControllerIndex);
        Assert.Equal(original.DeadzonePercent, settings.DeadzonePercent);
        Assert.Equal(original.HasPosition, settings.HasPosition);
        Assert.Equal(original.PositionX, settings.PositionX);
        Assert.Equal(original.PositionY, settings.PositionY);
        Assert.Equal(original.Hotkey, settings.Hotkey);

        Assert.Equal("Neon", settings.Appearance.ActiveProfileName);
        Assert.NotEqual(original.OverlayWidth, settings.OverlayWidth);
        Assert.NotEqual(original.Opacity, settings.Opacity);
        Assert.Equal(246.0, settings.OverlayWidth);
        Assert.Equal(0.92, settings.Opacity);

        settings.Appearance.RestoreDefault();
        Assert.Equal(236.0, settings.OverlayWidth);
        Assert.Equal(196.0, settings.OverlayHeight);
        Assert.Equal(0.85, settings.Opacity);
        Assert.Equal(AppearancePresets.DefaultName, settings.Appearance.ActiveProfileName);
    }

    [Fact]
    public void ApplyProfile_RejectsMissingAndFutureProfiles()
    {
        var settings = new AppearanceSettings();

        Assert.False(settings.ApplyProfile("does not exist", out string error));
        Assert.NotEmpty(error);

        var future = new AppearanceProfile
        {
            Name = "Future",
            SchemaVersion = AppearanceProfile.CurrentSchemaVersion + 1,
        };
        Assert.False(settings.ApplyProfile(future, out error));
        Assert.NotEmpty(error);
    }

    [Fact]
    public void ExportAndImportProfile_RoundTripsNormalizedAppearance()
    {
        var settings = new AppearanceSettings();
        var profile = new AppearanceProfile
        {
            Name = "Round Trip",
            Appearance = OverlayAppearance.CreateDefault(),
        };
        profile.Appearance.Throttle.FillColor = RgbaColor.Parse("#12345678");
        profile.Appearance.IndicatorOrder = new List<IndicatorKind>
        {
            IndicatorKind.Steering,
            IndicatorKind.Throttle,
        };
        profile.Normalize();

        string json = settings.ExportProfileJson(profile);
        Assert.Contains("\"Name\": \"Round Trip\"", json);
        Assert.Contains("\"#12345678\"", json);

        Assert.True(settings.TryImportProfileJson(json, out AppearanceProfile? imported, out string error), error);
        Assert.NotNull(imported);
        Assert.False(imported.IsBuiltIn);
        Assert.Equal("Round Trip", imported.Name);
        Assert.Equal(
            JsonSerializer.Serialize(profile.Appearance, AppearanceJson.Options),
            JsonSerializer.Serialize(imported.Appearance, AppearanceJson.Options));
        Assert.Equal(
            new[] { IndicatorKind.Steering, IndicatorKind.Throttle, IndicatorKind.Brake },
            imported.Appearance.IndicatorOrder);

        Assert.Empty(settings.CustomProfiles);
    }

    [Fact]
    public void ExportBuiltInProfile_CanBeImportedAgain()
    {
        var settings = new AppearanceSettings();

        Assert.True(settings.TryExportProfileJson("neon", out string json, out string error), error);
        Assert.True(settings.TryImportProfileJson(json, out AppearanceProfile? imported, out error), error);
        Assert.NotNull(imported);
        Assert.Equal(
            AppearancePresets.NeonName + AppearancePresets.CustomNameSuffix,
            imported.Name);
        Assert.False(AppearancePresets.IsBuiltInName(imported.Name));
        Assert.Equal(IndicatorStyle.Gradient, imported.Appearance.Throttle.Style);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("{")]
    [InlineData("null")]
    [InlineData("[]")]
    [InlineData("{\"Name\":null}")]
    [InlineData("{\"Name\":\"\"}")]
    [InlineData("{\"Name\":\"Bad\",\"Appearance\":{\"Scale\":5}}")]
    [InlineData("{\"Name\":\"Bad\",\"Appearance\":{\"Width\":9999}}")]
    [InlineData("{\"Name\":\"Bad\",\"Appearance\":{\"FontFamily\":\"\"}}")]
    [InlineData("{\"Name\":\"Bad\",\"Appearance\":{\"OverlayOrientation\":\"Diagonal\"}}")]
    [InlineData("{\"Name\":\"Bad\",\"Appearance\":{\"BackgroundColor\":\"nope\"}}")]
    [InlineData("{\"Name\":\"Bad\",\"Appearance\":{\"Throttle\":{\"Style\":99}}}")]
    [InlineData("{\"Name\":\"Future\",\"SchemaVersion\":2}")]
    [InlineData("{\"Name\":\"Negative\",\"SchemaVersion\":-1}")]
    [InlineData("{\"Name\":\"xxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxx\"}")]
    public void TryImportProfile_RejectsInvalidInputGracefully(string json)
    {
        var settings = new AppearanceSettings();

        Assert.False(settings.TryImportProfileJson(json, out AppearanceProfile? profile, out string error));
        Assert.Null(profile);
        Assert.NotEmpty(error);
    }

    [Fact]
    public void TryImportProfile_AllowsEmptyDisconnectedWording()
    {
        const string json = """
            {
              "Name": "Quiet",
              "Appearance": {
                "NoControllerText": "",
                "NoValueText": "   "
              }
            }
            """;

        var settings = new AppearanceSettings();

        Assert.True(settings.TryImportProfileJson(json, out AppearanceProfile? profile, out string error), error);
        Assert.NotNull(profile);
        Assert.Equal(string.Empty, profile.Appearance.NoControllerText);
        Assert.Equal(string.Empty, profile.Appearance.NoValueText);
    }

    [Fact]
    public void TryExportProfile_ReturnsFalseForUnknownName()
    {
        var settings = new AppearanceSettings();

        Assert.False(settings.TryExportProfileJson("missing", out string json, out string error));
        Assert.Empty(json);
        Assert.NotEmpty(error);
    }

    [Fact]
    public void LegacySettingsJson_MigratesOpacityAndSizeWithoutLosingFunctionalSettings()
    {
        const string legacyJson = """
            {
              "Opacity": 0.42,
              "OverlayWidth": 310,
              "OverlayHeight": 240,
              "HasPosition": true,
              "PositionX": -25,
              "PositionY": 40,
              "ClickThrough": false,
              "ControllerIndex": 2,
              "DeadzonePercent": 7,
              "Hotkey": {
                "Modifiers": "Alt, Win",
                "VirtualKey": 66
              }
            }
            """;

        AppSettings settings = JsonSerializer.Deserialize<AppSettings>(legacyJson, AppearanceJson.Options)
            ?? throw new InvalidOperationException("Legacy settings did not deserialize.");

        Assert.Equal(0.42, settings.Opacity);
        Assert.Equal(310.0, settings.OverlayWidth);
        Assert.Equal(240.0, settings.OverlayHeight);
        Assert.Equal(0.42, settings.Appearance.Current.OverlayOpacity);
        Assert.Equal(310.0, settings.Appearance.Current.Width);
        Assert.Equal(240.0, settings.Appearance.Current.Height);

        Assert.True(settings.HasPosition);
        Assert.Equal(-25, settings.PositionX);
        Assert.Equal(40, settings.PositionY);
        Assert.False(settings.ClickThrough);
        Assert.Equal(2, settings.ControllerIndex);
        Assert.Equal(7, settings.DeadzonePercent);
        Assert.Equal(new HotkeyConfig(HotkeyModifiers.Alt | HotkeyModifiers.Win, 66), settings.Hotkey);

        settings.Normalize();
        string first = JsonSerializer.Serialize(settings, AppearanceJson.Options);
        settings.Normalize();
        string second = JsonSerializer.Serialize(settings, AppearanceJson.Options);
        Assert.Equal(first, second);

        using JsonDocument document = JsonDocument.Parse(second);
        JsonElement root = document.RootElement;
        Assert.True(root.TryGetProperty("Appearance", out _));
        Assert.False(root.TryGetProperty("Opacity", out _));
        Assert.False(root.TryGetProperty("OverlayWidth", out _));
        Assert.False(root.TryGetProperty("OverlayHeight", out _));
    }

    [Fact]
    public void SettingsRoundTrip_PreservesAppearanceProfilesAndFunctionalSettings()
    {
        var settings = new AppSettings
        {
            HasPosition = true,
            PositionX = 12,
            PositionY = 34,
            ClickThrough = false,
            ControllerIndex = 1,
            DeadzonePercent = 9,
            Hotkey = new HotkeyConfig(HotkeyModifiers.Control, 0x41),
        };
        settings.Appearance.Current.OverlayOpacity = 0.66;
        settings.Appearance.Current.Width = 300.0;
        settings.Appearance.Current.Height = 230.0;
        settings.Appearance.Current.Throttle.FillColor = RgbaColor.Parse("#FF112233");

        var custom = new AppearanceProfile
        {
            Name = "Mine",
            Appearance = OverlayAppearance.CreateDefault(),
        };
        custom.Appearance.BackgroundColor = RgbaColor.Parse("#FF102030");
        custom.Appearance.OverlayOpacity = 0.66;
        custom.Appearance.Width = 300.0;
        custom.Appearance.Height = 230.0;
        Assert.True(settings.Appearance.AddOrReplaceProfile(custom, out string error), error);
        Assert.True(settings.Appearance.ApplyProfile("Mine", out error), error);
        settings.Normalize();

        string json = JsonSerializer.Serialize(settings, AppearanceJson.Options);
        AppSettings restored = JsonSerializer.Deserialize<AppSettings>(json, AppearanceJson.Options)
            ?? throw new InvalidOperationException("Settings did not deserialize.");
        restored.Normalize();

        Assert.Equal(0.66, restored.Opacity);
        Assert.Equal(300.0, restored.OverlayWidth);
        Assert.Equal(230.0, restored.OverlayHeight);
        Assert.Equal(settings.Appearance.Current.BackgroundColor, restored.Appearance.Current.BackgroundColor);
        Assert.Equal("Mine", restored.Appearance.ActiveProfileName);
        Assert.Single(restored.Appearance.CustomProfiles);
        Assert.Equal("Mine", restored.Appearance.CustomProfiles[0].Name);

        Assert.True(restored.HasPosition);
        Assert.Equal(12, restored.PositionX);
        Assert.Equal(34, restored.PositionY);
        Assert.False(restored.ClickThrough);
        Assert.Equal(1, restored.ControllerIndex);
        Assert.Equal(9, restored.DeadzonePercent);
        Assert.Equal(new HotkeyConfig(HotkeyModifiers.Control, 0x41), restored.Hotkey);
    }

    [Fact]
    public void AppearanceBlockWinsOverLegacyKeysWhenBothArePresent()
    {
        const string json = """
            {
              "Opacity": 0.3,
              "OverlayWidth": 200,
              "OverlayHeight": 150,
              "Appearance": {
                "Current": {
                  "OverlayOpacity": 0.7,
                  "Width": 300,
                  "Height": 220
                },
                "CustomProfiles": [],
                "ActiveProfileName": "Default"
              }
            }
            """;

        AppSettings settings = JsonSerializer.Deserialize<AppSettings>(json, AppearanceJson.Options)
            ?? throw new InvalidOperationException("Settings did not deserialize.");
        settings.Normalize();

        Assert.Equal(0.7, settings.Opacity);
        Assert.Equal(300.0, settings.OverlayWidth);
        Assert.Equal(220.0, settings.OverlayHeight);
        Assert.Equal(0.7, settings.Appearance.Current.OverlayOpacity);
        Assert.Equal(300.0, settings.Appearance.Current.Width);
        Assert.Equal(220.0, settings.Appearance.Current.Height);
    }

    [Fact]
    public void AppSettingsClone_DeepCopiesAppearanceAndProfiles()
    {
        var original = new AppSettings();
        original.Appearance.Current.Throttle.FillColor = RgbaColor.Parse("#FF010203");
        var profile = new AppearanceProfile
        {
            Name = "Custom",
            Appearance = OverlayAppearance.CreateDefault(),
        };
        Assert.True(original.Appearance.AddOrReplaceProfile(profile, out string error), error);

        AppSettings copy = original.Clone();
        copy.Appearance.Current.Throttle.FillColor = RgbaColor.Parse("#FF040506");
        copy.Appearance.CustomProfiles[0].Appearance.Width = 300.0;

        Assert.Equal(RgbaColor.Parse("#FF010203"), original.Appearance.Current.Throttle.FillColor);
        Assert.Equal(236.0, original.Appearance.CustomProfiles[0].Appearance.Width);
        Assert.Single(original.Appearance.CustomProfiles);
    }

    [Fact]
    public void Normalize_IsIdempotentForAppSettingsWithAppearance()
    {
        var settings = new AppSettings();
        settings.Appearance.Current.Throttle.Width = double.NaN;
        settings.Appearance.Current.FontFamily = "   ";
        settings.Appearance.Current.IndicatorOrder = new List<IndicatorKind>
        {
            IndicatorKind.Brake,
            IndicatorKind.Brake,
        };
        settings.Appearance.CustomProfiles.Add(new AppearanceProfile { Name = "Default" });
        settings.Appearance.CustomProfiles.Add(new AppearanceProfile { Name = "Theme" });

        settings.Normalize();
        string first = JsonSerializer.Serialize(settings, AppearanceJson.Options);
        settings.Normalize();
        string second = JsonSerializer.Serialize(settings, AppearanceJson.Options);

        Assert.Equal(first, second);
        Assert.Equal(26.0, settings.Appearance.Current.Throttle.Width);
        Assert.Equal("Segoe UI", settings.Appearance.Current.FontFamily);
        Assert.Single(settings.Appearance.CustomProfiles);
    }

    [Fact]
    public void RenameProfile_UpdatesNameAndActiveProfile()
    {
        var settings = new AppearanceSettings();
        Assert.True(settings.AddOrReplaceProfile(
            new AppearanceProfile { Name = "Mine" },
            out string error), error);
        Assert.True(settings.ApplyProfile("mine", out error), error);
        Assert.Equal("Mine", settings.ActiveProfileName);

        Assert.True(settings.RenameProfile("MINE", "  Better  ", out error), error);

        Assert.Single(settings.CustomProfiles);
        Assert.Equal("Better", settings.CustomProfiles[0].Name);
        Assert.Equal("Better", settings.ActiveProfileName);
    }

    [Fact]
    public void RenameProfile_AllowsSameNameWithDifferentCase()
    {
        var settings = new AppearanceSettings();
        Assert.True(settings.AddOrReplaceProfile(
            new AppearanceProfile { Name = "Theme" },
            out string error), error);
        Assert.True(settings.ApplyProfile("Theme", out error), error);

        Assert.True(settings.RenameProfile("theme", "THEME", out error), error);

        Assert.Equal("THEME", settings.CustomProfiles[0].Name);
        Assert.Equal("THEME", settings.ActiveProfileName);
    }

    [Fact]
    public void RenameProfile_RejectsInvalidCasesAtomically()
    {
        var settings = new AppearanceSettings();
        Assert.True(settings.AddOrReplaceProfile(
            new AppearanceProfile { Name = "One" },
            out string error), error);
        Assert.True(settings.AddOrReplaceProfile(
            new AppearanceProfile { Name = "Two" },
            out error), error);
        Assert.True(settings.ApplyProfile("One", out error), error);

        Assert.False(settings.RenameProfile("Neon", "Anything", out error));
        Assert.NotEmpty(error);

        Assert.False(settings.RenameProfile("Missing", "Anything", out error));
        Assert.False(settings.RenameProfile("One", "Two", out error));
        Assert.False(settings.RenameProfile("One", "Neon", out error));
        Assert.False(settings.RenameProfile("One", "   ", out error));
        Assert.False(settings.RenameProfile(
            "One",
            new string('x', AppearanceProfile.MaxNameLength + 1),
            out error));

        Assert.Equal(2, settings.CustomProfiles.Count);
        Assert.Equal("One", settings.CustomProfiles[0].Name);
        Assert.Equal("Two", settings.CustomProfiles[1].Name);
        Assert.Equal("One", settings.ActiveProfileName);
    }

    [Fact]
    public void MarkCurrentEdited_ClearsActiveNameWithoutChangingAppearance()
    {
        var settings = new AppearanceSettings();
        Assert.True(settings.ApplyProfile("Neon", out string error), error);
        Assert.Equal("Neon", settings.ActiveProfileName);
        double width = settings.Current.Width;

        settings.Current.CornerRadius = 2.0;
        Assert.Equal("Neon", settings.ActiveProfileName);

        settings.MarkCurrentEdited();

        Assert.Null(settings.ActiveProfileName);
        Assert.Equal(width, settings.Current.Width);
        Assert.Equal(2.0, settings.Current.CornerRadius);
    }

    [Fact]
    public void ApplyProfile_RejectsNegativeSchemaVersion()
    {
        var settings = new AppearanceSettings();
        var profile = new AppearanceProfile
        {
            Name = "Negative",
            SchemaVersion = -1,
        };

        Assert.False(settings.ApplyProfile(profile, out string error));
        Assert.NotEmpty(error);
    }

    [Fact]
    public void CreateProfile_UsesSaneUniqueDefaultName()
    {
        var settings = new AppearanceSettings();

        Assert.Equal(AppearancePresets.DefaultCustomName, settings.CreateProfile(null).Name);
        Assert.Equal(AppearancePresets.DefaultCustomName, settings.CreateProfile("   ").Name);
        Assert.Equal("Mine", settings.CreateProfile("Mine").Name);
        Assert.Equal(
            AppearancePresets.NeonName + AppearancePresets.CustomNameSuffix,
            settings.CreateProfile("Neon").Name);

        Assert.True(settings.AddOrReplaceProfile(settings.CreateProfile(null), out string error), error);
        Assert.Equal(
            AppearancePresets.DefaultCustomName + " 2",
            settings.CreateProfile(null).Name);
    }

    [Fact]
    public void ImportingBuiltInName_AutoRenamesAndSuffixesWhenNeeded()
    {
        const string json = """
            {
              "Name": "Neon",
              "Appearance": {
                "Throttle": {
                  "Style": "Gradient"
                }
              }
            }
            """;

        Assert.True(
            AppearanceJson.TryDeserializeProfile(json, out AppearanceProfile? parsed, out string error),
            error);
        Assert.NotNull(parsed);
        Assert.Equal(AppearancePresets.NeonName, parsed!.Name);

        var settings = new AppearanceSettings();
        Assert.True(
            settings.TryImportProfileJson(json, out AppearanceProfile? first, out error),
            error);
        Assert.NotNull(first);
        Assert.Equal(
            AppearancePresets.NeonName + AppearancePresets.CustomNameSuffix,
            first!.Name);
        Assert.True(settings.AddOrReplaceProfile(first, out error), error);

        Assert.True(
            settings.TryImportProfileJson(json, out AppearanceProfile? second, out error),
            error);
        Assert.NotNull(second);
        Assert.Equal(
            AppearancePresets.NeonName + AppearancePresets.CustomNameSuffix + " 2",
            second!.Name);
        Assert.True(settings.AddOrReplaceProfile(second, out error), error);

        Assert.Equal(2, settings.CustomProfiles.Count);
        Assert.All(
            settings.CustomProfiles,
            profile => Assert.False(AppearancePresets.IsBuiltInName(profile.Name)));
    }

    [Fact]
    public void ImportingExistingCustomName_PreservesNameForOverwritePrompt()
    {
        var settings = new AppearanceSettings();
        Assert.True(settings.AddOrReplaceProfile(
            new AppearanceProfile
            {
                Name = "Mine",
                Appearance = OverlayAppearance.CreateDefault(),
            },
            out string error), error);

        const string json = """
            {
              "Name": "Mine",
              "Appearance": {
                "CornerRadius": 4
              }
            }
            """;

        Assert.True(
            settings.TryImportProfileJson(json, out AppearanceProfile? imported, out error),
            error);
        Assert.NotNull(imported);
        Assert.Equal("Mine", imported!.Name);
        Assert.Single(settings.CustomProfiles);
        Assert.Equal("Mine", settings.CustomProfiles[0].Name);
    }

    [Theory]
    [InlineData("{\"Name\":\"NoAppearance\"}")]
    [InlineData("{\"Name\":\"NullAppearance\",\"Appearance\":null}")]
    [InlineData("{\"Name\":\"ArrayAppearance\",\"Appearance\":[]}")]
    [InlineData("{\"Name\":\"StringAppearance\",\"Appearance\":\"x\"}")]
    public void ImportRejectsMissingOrNonObjectAppearance(string json)
    {
        var settings = new AppearanceSettings();

        Assert.False(
            settings.TryImportProfileJson(json, out AppearanceProfile? profile, out string error));
        Assert.Null(profile);
        Assert.NotEmpty(error);
    }
}
