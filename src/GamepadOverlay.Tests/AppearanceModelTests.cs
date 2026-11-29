using System.Text.Json;
using GamepadOverlay.Core;
using GamepadOverlay.Core.Appearance;
using Xunit;

namespace GamepadOverlay.Tests;

public class AppearanceModelTests
{
    [Theory]
    [InlineData("#FFF", 255, 255, 255, 255)]
    [InlineData("#123", 0x11, 0x22, 0x33, 255)]
    [InlineData("4ADE80", 0x4A, 0xDE, 0x80, 255)]
    [InlineData("#4ade80", 0x4A, 0xDE, 0x80, 255)]
    [InlineData("#FF4ADE80", 0x4A, 0xDE, 0x80, 255)]
    [InlineData("80FF0000", 255, 0, 0, 0x80)]
    public void RgbaColor_TryParse_AcceptsSupportedForms(
        string text,
        byte r,
        byte g,
        byte b,
        byte a)
    {
        Assert.True(RgbaColor.TryParse(text, out RgbaColor color));
        Assert.Equal(new RgbaColor(r, g, b, a), color);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("#")]
    [InlineData("#12")]
    [InlineData("#12345")]
    [InlineData("#1234567")]
    [InlineData("#123456789")]
    [InlineData("#GGGGGG")]
    [InlineData("##123456")]
    [InlineData("red")]
    public void RgbaColor_TryParse_RejectsBadInputWithoutThrowing(string? text)
    {
        Assert.False(RgbaColor.TryParse(text, out _));
    }

    [Fact]
    public void RgbaColor_FormatsCanonicalAarrggbbAndSupportsAlphaOperations()
    {
        var color = new RgbaColor(0x0A, 0x0B, 0x0C, 0x0D);

        Assert.Equal("#0D0A0B0C", color.ToString());
        Assert.Equal(new RgbaColor(0x0A, 0x0B, 0x0C, 0x80), color.WithAlpha(0x80));
        Assert.Equal(new RgbaColor(0x0A, 0x0B, 0x0C, 0x06), color.WithAlpha(0x0D).ScaleAlpha(0.5));
        Assert.Equal(color, RgbaColor.Parse(color.ToString()));
        Assert.True(color == RgbaColor.Parse(color.ToString()));
        Assert.True(color != RgbaColor.Parse("#FF0A0B0C"));
    }

    [Fact]
    public void DefaultAppearance_ReproducesCurrentVisualLook()
    {
        OverlayAppearance appearance = OverlayAppearance.CreateDefault();

        Assert.Equal(236.0, appearance.Width);
        Assert.Equal(196.0, appearance.Height);
        Assert.Equal(0.85, appearance.OverlayOpacity);
        Assert.Equal(13.0, appearance.CornerRadius);
        Assert.Equal(1.0, appearance.BorderThickness);
        Assert.Equal("Segoe UI", appearance.FontFamily);
        Assert.Equal(RgbaColor.Parse("#FF4ADE80"), appearance.Throttle.FillColor);
        Assert.Equal(RgbaColor.Parse("#FFFBBF24"), appearance.Brake.FillColor);
        Assert.Equal(RgbaColor.Parse("#FF60A5FA"), appearance.Steering.FillColor);
        Assert.Equal(RgbaColor.Parse("#24FFFFFF"), appearance.Throttle.EffectiveBackgroundColor);
        Assert.Equal(RgbaColor.Parse("#EE0B0E14"), appearance.EffectiveBackgroundColor);
        Assert.False(appearance.Throttle.UseGlobalFill);
        Assert.False(appearance.Throttle.UseGlobalBackground);
        Assert.False(appearance.Throttle.UseGlobalBorder);
        Assert.False(appearance.Throttle.UseGlobalText);
        Assert.False(appearance.Throttle.UseGlobalLabel);
        Assert.Equal(RgbaColor.Parse("#FF4ADE80"), appearance.Throttle.LabelColor);
        Assert.Equal(RgbaColor.Parse("#FFFBBF24"), appearance.Brake.LabelColor);
        Assert.Equal(RgbaColor.Parse("#FF60A5FA"), appearance.Steering.LabelColor);
        Assert.Equal(
            new[] { IndicatorKind.Throttle, IndicatorKind.Brake, IndicatorKind.Steering },
            appearance.IndicatorOrder);
    }

    [Fact]
    public void Normalize_ClampsRepairsAndSanitizesEverything()
    {
        OverlayAppearance appearance = OverlayAppearance.CreateDefault();
        appearance.Width = -10.0;
        appearance.Height = 9999.0;
        appearance.OverlayOpacity = 4.0;
        appearance.BackgroundOpacity = double.NegativeInfinity;
        appearance.TextOpacity = double.NaN;
        appearance.Scale = double.NaN;
        appearance.Padding = double.PositiveInfinity;
        appearance.Spacing = -3.0;
        appearance.CornerRadius = -1.0;
        appearance.BorderThickness = 99.0;
        appearance.ShadowBlur = double.NaN;
        appearance.ShadowDepth = 99.0;
        appearance.FontSize = double.NaN;
        appearance.FontFamily = "   ";
        appearance.OverlayOrientation = (OverlayOrientation)99;
        appearance.ContentAlignment = (ContentAlignment)99;
        appearance.TextAlign = (TextAlign)99;
        appearance.FontWeight = (FontWeightOption)99;
        appearance.IndicatorOrder = new List<IndicatorKind>
        {
            IndicatorKind.Throttle,
            IndicatorKind.Throttle,
            (IndicatorKind)99,
            IndicatorKind.Steering,
        };

        appearance.Throttle = null!;
        appearance.Throttle.Width = double.NaN;
        appearance.Throttle.Height = -5.0;
        appearance.Throttle.Thickness = 999.0;
        appearance.Throttle.CornerRadius = double.NaN;
        appearance.Throttle.FontSize = -1.0;
        appearance.Throttle.BackgroundOpacity = 5.0;
        appearance.Throttle.TextSpacing = double.NaN;
        appearance.Throttle.Style = (IndicatorStyle)99;
        appearance.Throttle.FontWeight = (FontWeightOption)99;
        appearance.Throttle.TextAlign = (TextAlign)99;
        appearance.Throttle.Label = "  " + new string('x', 100);

        appearance.Normalize();

        Assert.Equal(OverlayAppearance.MinWidth, appearance.Width);
        Assert.Equal(OverlayAppearance.MaxHeight, appearance.Height);
        Assert.Equal(OverlayAppearance.MaxOverlayOpacity, appearance.OverlayOpacity);
        Assert.Equal(238.0 / 255.0, appearance.BackgroundOpacity, 10);
        Assert.Equal(1.0, appearance.TextOpacity);
        Assert.Equal(1.0, appearance.Scale);
        Assert.Equal(13.0, appearance.Padding);
        Assert.Equal(0.0, appearance.Spacing);
        Assert.Equal(0.0, appearance.CornerRadius);
        Assert.Equal(OverlayAppearance.MaxBorderThickness, appearance.BorderThickness);
        Assert.Equal(12.0, appearance.ShadowBlur);
        Assert.Equal(OverlayAppearance.MaxShadowDepth, appearance.ShadowDepth);
        Assert.Equal(13.0, appearance.FontSize);
        Assert.Equal("Segoe UI", appearance.FontFamily);
        Assert.Equal(OverlayOrientation.Horizontal, appearance.OverlayOrientation);
        Assert.Equal(ContentAlignment.Center, appearance.ContentAlignment);
        Assert.Equal(TextAlign.Center, appearance.TextAlign);
        Assert.Equal(FontWeightOption.SemiBold, appearance.FontWeight);

        Assert.Equal(26.0, appearance.Throttle.Width);
        Assert.Equal(0.0, appearance.Throttle.Height);
        Assert.Equal(IndicatorAppearance.MaxThickness, appearance.Throttle.Thickness);
        Assert.Equal(0.0, appearance.Throttle.CornerRadius);
        Assert.Equal(IndicatorAppearance.MinFontSize, appearance.Throttle.FontSize);
        Assert.Equal(1.0, appearance.Throttle.BackgroundOpacity);
        Assert.Equal(0.0, appearance.Throttle.TextSpacing);
        Assert.Equal(IndicatorStyle.Solid, appearance.Throttle.Style);
        Assert.Equal(FontWeightOption.Normal, appearance.Throttle.FontWeight);
        Assert.Equal(TextAlign.Center, appearance.Throttle.TextAlign);
        Assert.Equal(IndicatorAppearance.MaxLabelLength, appearance.Throttle.Label.Length);
        Assert.Equal(
            new[] { IndicatorKind.Throttle, IndicatorKind.Steering, IndicatorKind.Brake },
            appearance.IndicatorOrder);
        Assert.NotNull(appearance.Steering);
    }

    [Fact]
    public void InheritanceFlagsAndLabelColor_CloneAndSerializeInIndicatorState()
    {
        OverlayAppearance appearance = OverlayAppearance.CreateDefault();
        appearance.Throttle.UseGlobalFill = true;
        appearance.Throttle.UseGlobalBackground = true;
        appearance.Throttle.UseGlobalBorder = true;
        appearance.Throttle.UseGlobalText = true;
        appearance.Throttle.UseGlobalLabel = true;
        appearance.Throttle.LabelColor = RgbaColor.Parse("#FF112233");

        OverlayAppearance clone = appearance.Clone();
        Assert.True(clone.Throttle.UseGlobalFill);
        Assert.True(clone.Throttle.UseGlobalBackground);
        Assert.True(clone.Throttle.UseGlobalBorder);
        Assert.True(clone.Throttle.UseGlobalText);
        Assert.True(clone.Throttle.UseGlobalLabel);
        Assert.Equal(RgbaColor.Parse("#FF112233"), clone.Throttle.LabelColor);

        clone.Throttle.UseGlobalFill = false;
        clone.Throttle.UseGlobalLabel = false;
        clone.Throttle.LabelColor = RgbaColor.Black;
        Assert.True(appearance.Throttle.UseGlobalFill);
        Assert.True(appearance.Throttle.UseGlobalLabel);
        Assert.Equal(RgbaColor.Parse("#FF112233"), appearance.Throttle.LabelColor);

        string json = JsonSerializer.Serialize(appearance, AppearanceJson.Options);
        OverlayAppearance? restored =
            JsonSerializer.Deserialize<OverlayAppearance>(json, AppearanceJson.Options);
        Assert.NotNull(restored);
        restored.Normalize();

        Assert.True(restored.Throttle.UseGlobalFill);
        Assert.True(restored.Throttle.UseGlobalBackground);
        Assert.True(restored.Throttle.UseGlobalBorder);
        Assert.True(restored.Throttle.UseGlobalText);
        Assert.True(restored.Throttle.UseGlobalLabel);
        Assert.Equal(RgbaColor.Parse("#FF112233"), restored.Throttle.LabelColor);
    }

    [Fact]
    public void Normalize_IsIdempotent()
    {
        OverlayAppearance appearance = OverlayAppearance.CreateDefault();
        appearance.Width = 123.4;
        appearance.FontFamily = string.Empty;
        appearance.Throttle.Label = new string('a', 80);
        appearance.IndicatorOrder = new List<IndicatorKind> { IndicatorKind.Brake };
        appearance.Normalize();

        string first = JsonSerializer.Serialize(appearance, AppearanceJson.Options);
        appearance.Normalize();
        string second = JsonSerializer.Serialize(appearance, AppearanceJson.Options);

        Assert.Equal(first, second);
    }

    [Fact]
    public void Normalize_TrimsLongFontFamilyAndKeepsVisibleOrderSemantics()
    {
        OverlayAppearance appearance = OverlayAppearance.CreateDefault();
        appearance.FontFamily = new string('F', 200);
        appearance.Normalize();
        Assert.Equal(OverlayAppearance.MaxFontFamilyLength, appearance.FontFamily.Length);

        appearance.Throttle.Visible = false;
        Assert.Equal(
            new[] { IndicatorKind.Brake, IndicatorKind.Steering },
            appearance.VisibleIndicators);
        Assert.Equal(3, appearance.IndicatorOrder.Count);
    }

    [Fact]
    public void BuiltInPresets_AreValidNormalizedAndVisuallyDistinct()
    {
        IReadOnlyList<AppearanceProfile> presets = AppearancePresets.All;

        Assert.Equal(6, presets.Count);
        Assert.Contains(presets, preset => preset.Name == AppearancePresets.DefaultName);
        Assert.Contains(presets, preset => preset.Name == AppearancePresets.MinimalName);
        Assert.Contains(presets, preset => preset.Name == AppearancePresets.DarkName);
        Assert.Contains(presets, preset => preset.Name == AppearancePresets.LightName);
        Assert.Contains(presets, preset => preset.Name == AppearancePresets.HighContrastName);
        Assert.Contains(presets, preset => preset.Name == AppearancePresets.NeonName);

        foreach (AppearanceProfile preset in presets)
        {
            Assert.True(preset.IsBuiltIn);
            preset.Normalize();
            Assert.False(string.IsNullOrWhiteSpace(preset.Name));
            Assert.Equal(3, preset.Appearance.IndicatorOrder.Count);

            foreach (IndicatorKind kind in Enum.GetValues<IndicatorKind>())
            {
                IndicatorAppearance indicator = preset.Appearance.GetIndicator(kind);
                Assert.False(indicator.UseGlobalFill);
                Assert.False(indicator.UseGlobalBackground);
                Assert.False(indicator.UseGlobalBorder);
                Assert.False(indicator.UseGlobalText);
                Assert.False(indicator.UseGlobalLabel);
                Assert.Equal(indicator.FillColor, indicator.LabelColor);
            }
        }

        AppearanceProfile defaultPreset =
            presets.Single(preset => preset.Name == AppearancePresets.DefaultName);
        AppearanceProfile minimalPreset =
            presets.Single(preset => preset.Name == AppearancePresets.MinimalName);
        AppearanceProfile neonPreset =
            presets.Single(preset => preset.Name == AppearancePresets.NeonName);

        string defaultJson = JsonSerializer.Serialize(defaultPreset.Appearance, AppearanceJson.Options);
        string minimalJson = JsonSerializer.Serialize(minimalPreset.Appearance, AppearanceJson.Options);
        string neonJson = JsonSerializer.Serialize(neonPreset.Appearance, AppearanceJson.Options);

        Assert.NotEqual(defaultJson, minimalJson);
        Assert.NotEqual(defaultJson, neonJson);
        Assert.NotEqual(minimalJson, neonJson);
        Assert.True(minimalPreset.Appearance.ShowLabels == false);
        Assert.Equal(IndicatorStyle.Gradient, neonPreset.Appearance.Throttle.Style);

        Assert.True(AppearancePresets.IsBuiltInName("minimal"));
        Assert.True(AppearancePresets.IsBuiltInName("HIGH CONTRAST"));
        Assert.False(AppearancePresets.IsBuiltInName("My Theme"));
        Assert.False(AppearancePresets.IsBuiltInName(""));

        AppearancePresets.All[0].Appearance.Width = 300.0;
        Assert.Equal(236.0, AppearancePresets.All[0].Appearance.Width);
    }
}
