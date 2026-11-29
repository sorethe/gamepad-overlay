namespace GamepadOverlay.Core.Appearance;

/// <summary>
/// Strict validation used for imported profiles. Normalization is tolerant and
/// clamps values; import instead rejects clearly out-of-range data so a bad file
/// cannot silently change the user's appearance.
/// </summary>
internal static class AppearanceValidation
{
    public static bool TryValidate(OverlayAppearance appearance, out string error)
    {
        error = string.Empty;

        if (!TryRange(appearance.Width, OverlayAppearance.MinWidth, OverlayAppearance.MaxWidth, "Width", out error) ||
            !TryRange(appearance.Height, OverlayAppearance.MinHeight, OverlayAppearance.MaxHeight, "Height", out error) ||
            !TryRange(appearance.OverlayOpacity, OverlayAppearance.MinOverlayOpacity, OverlayAppearance.MaxOverlayOpacity, "OverlayOpacity", out error) ||
            !TryRange(appearance.BackgroundOpacity, OverlayAppearance.MinBackgroundOpacity, OverlayAppearance.MaxBackgroundOpacity, "BackgroundOpacity", out error) ||
            !TryRange(appearance.TextOpacity, OverlayAppearance.MinTextOpacity, OverlayAppearance.MaxTextOpacity, "TextOpacity", out error) ||
            !TryRange(appearance.Scale, OverlayAppearance.MinScale, OverlayAppearance.MaxScale, "Scale", out error) ||
            !TryRange(appearance.Padding, OverlayAppearance.MinPadding, OverlayAppearance.MaxPadding, "Padding", out error) ||
            !TryRange(appearance.Spacing, OverlayAppearance.MinSpacing, OverlayAppearance.MaxSpacing, "Spacing", out error) ||
            !TryRange(appearance.CornerRadius, OverlayAppearance.MinCornerRadius, OverlayAppearance.MaxCornerRadius, "CornerRadius", out error) ||
            !TryRange(appearance.BorderThickness, OverlayAppearance.MinBorderThickness, OverlayAppearance.MaxBorderThickness, "BorderThickness", out error) ||
            !TryRange(appearance.ShadowOpacity, OverlayAppearance.MinShadowOpacity, OverlayAppearance.MaxShadowOpacity, "ShadowOpacity", out error) ||
            !TryRange(appearance.ShadowBlur, OverlayAppearance.MinShadowBlur, OverlayAppearance.MaxShadowBlur, "ShadowBlur", out error) ||
            !TryRange(appearance.ShadowDepth, OverlayAppearance.MinShadowDepth, OverlayAppearance.MaxShadowDepth, "ShadowDepth", out error) ||
            !TryRange(appearance.FontSize, OverlayAppearance.MinFontSize, OverlayAppearance.MaxFontSize, "FontSize", out error))
        {
            return false;
        }

        if (!Enum.IsDefined(appearance.OverlayOrientation))
        {
            error = "OverlayOrientation is not a known value.";
            return false;
        }

        if (!Enum.IsDefined(appearance.ContentAlignment))
        {
            error = "ContentAlignment is not a known value.";
            return false;
        }

        if (!Enum.IsDefined(appearance.TextAlign))
        {
            error = "TextAlign is not a known value.";
            return false;
        }

        if (!Enum.IsDefined(appearance.FontWeight))
        {
            error = "FontWeight is not a known value.";
            return false;
        }

        if (string.IsNullOrWhiteSpace(appearance.FontFamily))
        {
            error = "FontFamily cannot be empty.";
            return false;
        }

        if (appearance.FontFamily.Length > OverlayAppearance.MaxFontFamilyLength)
        {
            error = $"FontFamily is longer than {OverlayAppearance.MaxFontFamilyLength} characters.";
            return false;
        }

        if (!IsValidStatusText(appearance.NoControllerText, "NoControllerText", out error) ||
            !IsValidStatusText(appearance.NoValueText, "NoValueText", out error))
        {
            return false;
        }

        if (appearance.IndicatorOrder is null || appearance.IndicatorOrder.Count > 3)
        {
            error = "IndicatorOrder must contain at most the three known indicators.";
            return false;
        }

        var seen = new HashSet<IndicatorKind>();
        foreach (IndicatorKind kind in appearance.IndicatorOrder)
        {
            if (!Enum.IsDefined(kind) || !seen.Add(kind))
            {
                error = "IndicatorOrder contains an unknown or duplicate indicator.";
                return false;
            }
        }

        if (!TryValidateIndicator(appearance.Throttle, "Throttle", out error) ||
            !TryValidateIndicator(appearance.Brake, "Brake", out error) ||
            !TryValidateIndicator(appearance.Steering, "Steering", out error))
        {
            return false;
        }

        return true;
    }

    private static bool TryValidateIndicator(
        IndicatorAppearance indicator,
        string name,
        out string error)
    {
        error = string.Empty;

        if (!TryRange(indicator.Width, IndicatorAppearance.MinWidth, IndicatorAppearance.MaxWidth, $"{name}.Width", out error) ||
            !TryRange(indicator.Height, IndicatorAppearance.MinHeight, IndicatorAppearance.MaxHeight, $"{name}.Height", out error) ||
            !TryRange(indicator.Thickness, IndicatorAppearance.MinThickness, IndicatorAppearance.MaxThickness, $"{name}.Thickness", out error) ||
            !TryRange(indicator.CornerRadius, IndicatorAppearance.MinCornerRadius, IndicatorAppearance.MaxCornerRadius, $"{name}.CornerRadius", out error) ||
            !TryRange(indicator.BorderThickness, IndicatorAppearance.MinBorderThickness, IndicatorAppearance.MaxBorderThickness, $"{name}.BorderThickness", out error) ||
            !TryRange(indicator.FontSize, IndicatorAppearance.MinFontSize, IndicatorAppearance.MaxFontSize, $"{name}.FontSize", out error) ||
            !TryRange(indicator.TextSpacing, IndicatorAppearance.MinTextSpacing, IndicatorAppearance.MaxTextSpacing, $"{name}.TextSpacing", out error) ||
            !TryRange(indicator.BackgroundOpacity, IndicatorAppearance.MinBackgroundOpacity, IndicatorAppearance.MaxBackgroundOpacity, $"{name}.BackgroundOpacity", out error))
        {
            return false;
        }

        if (!Enum.IsDefined(indicator.Style))
        {
            error = $"{name}.Style is not a known value.";
            return false;
        }

        if (!Enum.IsDefined(indicator.FontWeight))
        {
            error = $"{name}.FontWeight is not a known value.";
            return false;
        }

        if (!Enum.IsDefined(indicator.TextAlign))
        {
            error = $"{name}.TextAlign is not a known value.";
            return false;
        }

        if (indicator.Label is { Length: > IndicatorAppearance.MaxLabelLength })
        {
            error = $"{name}.Label is longer than {IndicatorAppearance.MaxLabelLength} characters.";
            return false;
        }

        return true;
    }

    private static bool TryRange(
        double value,
        double min,
        double max,
        string property,
        out string error)
    {
        if (!double.IsFinite(value) || value < min || value > max)
        {
            error = $"{property} must be between {min} and {max}.";
            return false;
        }

        error = string.Empty;
        return true;
    }

    private static bool IsValidStatusText(string? text, string property, out string error)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            error = $"{property} cannot be empty.";
            return false;
        }

        if (text.Length > OverlayAppearance.MaxStatusTextLength)
        {
            error = $"{property} is longer than {OverlayAppearance.MaxStatusTextLength} characters.";
            return false;
        }

        error = string.Empty;
        return true;
    }
}
