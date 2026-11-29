using System.Globalization;

namespace GamepadOverlay.Core.Appearance;

/// <summary>
/// Built-in appearance presets. Each access returns fresh instances so callers
/// cannot mutate the shipped presets. Built-in names are reserved and cannot be
/// used by custom profiles.
/// </summary>
public static class AppearancePresets
{
    public const string DefaultName = "Default";
    public const string MinimalName = "Minimal";
    public const string DarkName = "Dark";
    public const string LightName = "Light";
    public const string HighContrastName = "High Contrast";
    public const string NeonName = "Neon";

    public const string DefaultCustomName = "Custom appearance";
    public const string CustomNameSuffix = " (custom)";

    public static IReadOnlyList<string> Names { get; } = Array.AsReadOnly(new[]
    {
        DefaultName,
        MinimalName,
        DarkName,
        LightName,
        HighContrastName,
        NeonName,
    });

    /// <summary>Fresh, normalized copies of every built-in preset.</summary>
    public static IReadOnlyList<AppearanceProfile> All
    {
        get
        {
            var profiles = new List<AppearanceProfile>(Names.Count)
            {
                CreateDefault(),
                CreateMinimal(),
                CreateDark(),
                CreateLight(),
                CreateHighContrast(),
                CreateNeon(),
            };

            return profiles;
        }
    }

    public static bool IsBuiltInName(string? name)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            return false;
        }

        string trimmed = name.Trim();
        foreach (string presetName in Names)
        {
            if (string.Equals(presetName, trimmed, StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
        }

        return false;
    }

    public static bool TryGet(string? name, out AppearanceProfile? profile)
    {
        profile = null;
        if (string.IsNullOrWhiteSpace(name))
        {
            return false;
        }

        string trimmed = name.Trim();
        foreach (AppearanceProfile candidate in All)
        {
            if (string.Equals(candidate.Name, trimmed, StringComparison.OrdinalIgnoreCase))
            {
                profile = candidate;
                return true;
            }
        }

        return false;
    }

    /// <summary>
    /// Returns a custom profile name that does not collide with a built-in
    /// preset or an optional collection of existing names. Built-in names get a
    /// " (custom)" suffix; further collisions get a numeric suffix.
    /// </summary>
    public static string CreateFreeCustomName(
        string? requestedName,
        IEnumerable<string>? existingNames = null)
    {
        string name = AppearanceProfile.NormalizeName(requestedName);
        if (name.Length == 0)
        {
            name = DefaultCustomName;
        }

        if (IsBuiltInName(name))
        {
            name = AppendSuffix(name, CustomNameSuffix);
        }

        string root = name;
        int suffix = 2;
        while (IsBuiltInName(name) || IsNameTaken(name, existingNames))
        {
            name = AppendSuffix(root, " " + suffix.ToString(CultureInfo.InvariantCulture));
            suffix++;
        }

        return name;
    }

    private static bool IsNameTaken(string name, IEnumerable<string>? existingNames)
    {
        if (existingNames is null)
        {
            return false;
        }

        foreach (string existingName in existingNames)
        {
            if (!string.IsNullOrWhiteSpace(existingName) &&
                string.Equals(existingName.Trim(), name, StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
        }

        return false;
    }

    private static string AppendSuffix(string name, string suffix)
    {
        int maxBaseLength = AppearanceProfile.MaxNameLength - suffix.Length;
        if (maxBaseLength < 1)
        {
            maxBaseLength = 1;
        }

        string trimmed = name.Length > maxBaseLength ? name[..maxBaseLength] : name;
        trimmed = trimmed.TrimEnd();
        if (trimmed.Length == 0)
        {
            trimmed = DefaultCustomName;
        }

        return trimmed + suffix;
    }

    private static AppearanceProfile CreateDefault() =>
        Create(DefaultName, static _ => { });

    private static AppearanceProfile CreateMinimal() =>
        Create(MinimalName, static appearance =>
        {
            appearance.BackgroundColor = RgbaColor.Parse("#FF101216");
            appearance.BackgroundOpacity = 0.35;
            appearance.BorderThickness = 0.0;
            appearance.CornerRadius = 4.0;
            appearance.Padding = 6.0;
            appearance.Spacing = 2.0;
            appearance.FontSize = 11.0;
            appearance.FontWeight = FontWeightOption.Normal;
            appearance.ShowLabels = false;
            appearance.ShowPercentages = false;
            appearance.ShadowEnabled = false;
            appearance.Width = 200.0;
            appearance.Height = 150.0;

            foreach (IndicatorKind kind in new[]
                     {
                         IndicatorKind.Throttle,
                         IndicatorKind.Brake,
                         IndicatorKind.Steering,
                     })
            {
                IndicatorAppearance indicator = appearance.GetIndicator(kind);
                indicator.Style = IndicatorStyle.Line;
                indicator.BorderThickness = 0.0;
                indicator.Thickness = 3.0;
                indicator.CornerRadius = 3.0;
                indicator.TextSpacing = 0.0;
                indicator.ShowLabel = false;
                indicator.ShowPercent = false;
                indicator.BackgroundColor = RgbaColor.Parse("#18FFFFFF");
                indicator.BackgroundOpacity = 1.0;
                indicator.FontSize = 11.0;
                indicator.FontWeight = FontWeightOption.Normal;
            }

            IndicatorAppearance throttle = appearance.Throttle;
            throttle.Width = 14.0;
            throttle.Height = 74.0;

            IndicatorAppearance brake = appearance.Brake;
            brake.Width = 14.0;
            brake.Height = 74.0;

            IndicatorAppearance steering = appearance.Steering;
            steering.Width = 180.0;
            steering.Height = 14.0;
            steering.Thickness = 4.0;
        });

    private static AppearanceProfile CreateDark() =>
        Create(DarkName, static appearance =>
        {
            appearance.BackgroundColor = RgbaColor.Parse("#FF05070A");
            appearance.BackgroundOpacity = 0.96;
            appearance.OverlayOpacity = 0.9;
            appearance.BorderColor = RgbaColor.Parse("#FF1F2937");
            appearance.CornerRadius = 12.0;
            appearance.Padding = 14.0;
            appearance.Spacing = 6.0;
            appearance.AccentColor = RgbaColor.Parse("#FF818CF8");
            appearance.PrimaryTextColor = RgbaColor.Parse("#FFE5E7EB");
            appearance.SecondaryTextColor = RgbaColor.Parse("#FF9CA3AF");
            appearance.FillColor = RgbaColor.Parse("#FF22C55E");
            appearance.IndicatorBackgroundColor = RgbaColor.Parse("#1FFFFFFF");
            appearance.ShadowEnabled = true;
            appearance.ShadowOpacity = 0.45;
            appearance.ShadowBlur = 16.0;
            appearance.ShadowDepth = 6.0;
            appearance.Width = 240.0;
            appearance.Height = 200.0;

            ApplyIndicatorColors(
                appearance.Throttle,
                fill: RgbaColor.Parse("#FF22C55E"),
                gradientEnd: RgbaColor.Parse("#FF16A34A"),
                background: RgbaColor.Parse("#1FFFFFFF"),
                border: RgbaColor.Parse("#26FFFFFF"),
                text: RgbaColor.Parse("#FFE5E7EB"));
            ApplyIndicatorColors(
                appearance.Brake,
                fill: RgbaColor.Parse("#FFF59E0B"),
                gradientEnd: RgbaColor.Parse("#FFD97706"),
                background: RgbaColor.Parse("#1FFFFFFF"),
                border: RgbaColor.Parse("#26FFFFFF"),
                text: RgbaColor.Parse("#FFE5E7EB"));
            ApplyIndicatorColors(
                appearance.Steering,
                fill: RgbaColor.Parse("#FF3B82F6"),
                gradientEnd: RgbaColor.Parse("#FF2563EB"),
                background: RgbaColor.Parse("#1FFFFFFF"),
                border: RgbaColor.Parse("#26FFFFFF"),
                text: RgbaColor.Parse("#FFE5E7EB"));
        });

    private static AppearanceProfile CreateLight() =>
        Create(LightName, static appearance =>
        {
            appearance.BackgroundColor = RgbaColor.Parse("#FFF4F6FA");
            appearance.BackgroundOpacity = 0.98;
            appearance.OverlayOpacity = 0.95;
            appearance.BorderColor = RgbaColor.Parse("#33000000");
            appearance.CornerRadius = 16.0;
            appearance.Padding = 14.0;
            appearance.Spacing = 6.0;
            appearance.AccentColor = RgbaColor.Parse("#FF2563EB");
            appearance.PrimaryTextColor = RgbaColor.Parse("#FF111827");
            appearance.SecondaryTextColor = RgbaColor.Parse("#FF6B7280");
            appearance.FillColor = RgbaColor.Parse("#FF16A34A");
            appearance.IndicatorBackgroundColor = RgbaColor.Parse("#14000000");
            appearance.DisconnectedTextColor = RgbaColor.Parse("#FFB45309");
            appearance.ShadowColor = RgbaColor.Black;
            appearance.ShadowEnabled = true;
            appearance.ShadowOpacity = 0.18;
            appearance.ShadowBlur = 18.0;
            appearance.ShadowDepth = 6.0;
            appearance.Width = 240.0;
            appearance.Height = 200.0;

            ApplyIndicatorColors(
                appearance.Throttle,
                fill: RgbaColor.Parse("#FF16A34A"),
                gradientEnd: RgbaColor.Parse("#FF22C55E"),
                background: RgbaColor.Parse("#14000000"),
                border: RgbaColor.Parse("#1F000000"),
                text: RgbaColor.Parse("#FF111827"));
            ApplyIndicatorColors(
                appearance.Brake,
                fill: RgbaColor.Parse("#FFD97706"),
                gradientEnd: RgbaColor.Parse("#FFF59E0B"),
                background: RgbaColor.Parse("#14000000"),
                border: RgbaColor.Parse("#1F000000"),
                text: RgbaColor.Parse("#FF111827"));
            ApplyIndicatorColors(
                appearance.Steering,
                fill: RgbaColor.Parse("#FF2563EB"),
                gradientEnd: RgbaColor.Parse("#FF3B82F6"),
                background: RgbaColor.Parse("#14000000"),
                border: RgbaColor.Parse("#1F000000"),
                text: RgbaColor.Parse("#FF111827"));
        });

    private static AppearanceProfile CreateHighContrast() =>
        Create(HighContrastName, static appearance =>
        {
            appearance.BackgroundColor = RgbaColor.Black;
            appearance.BackgroundOpacity = 1.0;
            appearance.OverlayOpacity = 1.0;
            appearance.BorderColor = RgbaColor.White;
            appearance.BorderThickness = 2.0;
            appearance.CornerRadius = 0.0;
            appearance.Padding = 10.0;
            appearance.Spacing = 6.0;
            appearance.AccentColor = RgbaColor.Parse("#FF00FFFF");
            appearance.PrimaryTextColor = RgbaColor.White;
            appearance.SecondaryTextColor = RgbaColor.White;
            appearance.FillColor = RgbaColor.Parse("#FF00FF00");
            appearance.IndicatorBackgroundColor = RgbaColor.Parse("#FF333333");
            appearance.DisconnectedTextColor = RgbaColor.Parse("#FFFFFF00");
            appearance.FontSize = 15.0;
            appearance.FontWeight = FontWeightOption.Bold;
            appearance.TextOpacity = 1.0;
            appearance.ShadowEnabled = false;
            appearance.Width = 248.0;
            appearance.Height = 204.0;

            ApplyIndicatorColors(
                appearance.Throttle,
                fill: RgbaColor.Parse("#FF00FF00"),
                gradientEnd: RgbaColor.Parse("#FF00FF00"),
                background: RgbaColor.Parse("#FF333333"),
                border: RgbaColor.White,
                text: RgbaColor.White);
            ApplyIndicatorColors(
                appearance.Brake,
                fill: RgbaColor.Parse("#FFFFFF00"),
                gradientEnd: RgbaColor.Parse("#FFFFFF00"),
                background: RgbaColor.Parse("#FF333333"),
                border: RgbaColor.White,
                text: RgbaColor.White);
            ApplyIndicatorColors(
                appearance.Steering,
                fill: RgbaColor.Parse("#FF00B7FF"),
                gradientEnd: RgbaColor.Parse("#FF00B7FF"),
                background: RgbaColor.Parse("#FF333333"),
                border: RgbaColor.White,
                text: RgbaColor.White);

            foreach (IndicatorKind kind in new[]
                     {
                         IndicatorKind.Throttle,
                         IndicatorKind.Brake,
                         IndicatorKind.Steering,
                     })
            {
                IndicatorAppearance indicator = appearance.GetIndicator(kind);
                indicator.BorderThickness = 2.0;
                indicator.CornerRadius = 0.0;
                indicator.FontSize = 15.0;
                indicator.FontWeight = FontWeightOption.Bold;
                indicator.ShowLabel = true;
                indicator.ShowPercent = true;
            }
        });

    private static AppearanceProfile CreateNeon() =>
        Create(NeonName, static appearance =>
        {
            appearance.BackgroundColor = RgbaColor.Parse("#FF07020F");
            appearance.BackgroundOpacity = 0.92;
            appearance.OverlayOpacity = 0.92;
            appearance.BorderColor = RgbaColor.Parse("#FFFF2BD6");
            appearance.CornerRadius = 14.0;
            appearance.Padding = 14.0;
            appearance.Spacing = 6.0;
            appearance.AccentColor = RgbaColor.Parse("#FFFF2BD6");
            appearance.PrimaryTextColor = RgbaColor.White;
            appearance.SecondaryTextColor = RgbaColor.Parse("#FFB8A4FF");
            appearance.FillColor = RgbaColor.Parse("#FF00F5D4");
            appearance.IndicatorBackgroundColor = RgbaColor.Parse("#2600F5D4");
            appearance.DisconnectedTextColor = RgbaColor.Parse("#FFFF2BD6");
            appearance.ShadowColor = RgbaColor.Parse("#FFFF2BD6");
            appearance.ShadowEnabled = true;
            appearance.ShadowOpacity = 0.55;
            appearance.ShadowBlur = 18.0;
            appearance.ShadowDepth = 4.0;
            appearance.Width = 246.0;
            appearance.Height = 206.0;

            ApplyIndicatorColors(
                appearance.Throttle,
                fill: RgbaColor.Parse("#FF00F5D4"),
                gradientEnd: RgbaColor.Parse("#FF00B3FF"),
                background: RgbaColor.Parse("#2600F5D4"),
                border: RgbaColor.Parse("#6600F5D4"),
                text: RgbaColor.Parse("#FF7DFFF5"),
                style: IndicatorStyle.Gradient);
            ApplyIndicatorColors(
                appearance.Brake,
                fill: RgbaColor.Parse("#FFFF2BD6"),
                gradientEnd: RgbaColor.Parse("#FFFF7B00"),
                background: RgbaColor.Parse("#26FF2BD6"),
                border: RgbaColor.Parse("#66FF2BD6"),
                text: RgbaColor.Parse("#FFFFB8F0"),
                style: IndicatorStyle.Gradient);
            ApplyIndicatorColors(
                appearance.Steering,
                fill: RgbaColor.Parse("#FF00B3FF"),
                gradientEnd: RgbaColor.Parse("#FF7B2BFF"),
                background: RgbaColor.Parse("#2600B3FF"),
                border: RgbaColor.Parse("#6600B3FF"),
                text: RgbaColor.Parse("#FF9BD8FF"),
                style: IndicatorStyle.Gradient);
            appearance.Steering.ShowLabel = true;
        });

    private static AppearanceProfile Create(string name, Action<OverlayAppearance> configure)
    {
        var appearance = OverlayAppearance.CreateDefault();
        configure(appearance);
        appearance.Normalize();

        var profile = new AppearanceProfile
        {
            Name = name,
            Appearance = appearance,
            IsBuiltIn = true,
        };
        profile.Normalize();
        return profile;
    }

    private static void ApplyIndicatorColors(
        IndicatorAppearance indicator,
        RgbaColor fill,
        RgbaColor gradientEnd,
        RgbaColor background,
        RgbaColor border,
        RgbaColor text,
        IndicatorStyle style = IndicatorStyle.Solid)
    {
        indicator.FillColor = fill;
        indicator.FillGradientEndColor = gradientEnd;
        indicator.BackgroundColor = background;
        indicator.BorderColor = border;
        indicator.TextColor = text;
        indicator.LabelColor = fill;
        indicator.Style = style;
    }
}
