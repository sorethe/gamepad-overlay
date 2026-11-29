namespace GamepadOverlay.Core.Appearance;

/// <summary>How an indicator draws its filled portion. Appearance only; never changes direction.</summary>
public enum IndicatorStyle
{
    Solid,
    Gradient,
    Line,
    Segmented,
    RoundedProgress,
}

/// <summary>Overlay layout direction.</summary>
public enum OverlayOrientation
{
    Horizontal,
    Vertical,
}

/// <summary>Alignment of the overlay content inside its background.</summary>
public enum ContentAlignment
{
    Left,
    Center,
    Right,
}

/// <summary>Alignment of labels and values within an indicator.</summary>
public enum TextAlign
{
    Left,
    Center,
    Right,
}

/// <summary>Font weight choices exposed without depending on WPF types.</summary>
public enum FontWeightOption
{
    Light,
    Normal,
    SemiBold,
    Bold,
}

/// <summary>The three indicators the overlay can display.</summary>
public enum IndicatorKind
{
    Throttle,
    Brake,
    Steering,
}
