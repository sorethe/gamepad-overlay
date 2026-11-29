namespace GamepadOverlay.Core;

/// <summary>
/// Persisted application settings. Values are constrained by
/// <see cref="Normalize"/>, which is applied after load and before save.
/// </summary>
public sealed class AppSettings
{
    public const double MinOpacity = 0.2;
    public const double MaxOpacity = 1.0;
    public const double MinOverlayWidth = 180.0;
    public const double MaxOverlayWidth = 480.0;
    public const double MinOverlayHeight = 140.0;
    public const double MaxOverlayHeight = 360.0;
    public const int MinDeadzonePercent = 0;
    public const int MaxDeadzonePercent = 20;
    public const int MaxControllerIndex = 3;

    public double Opacity { get; set; } = 0.85;
    public double OverlayWidth { get; set; } = 236.0;
    public double OverlayHeight { get; set; } = 196.0;

    public bool HasPosition { get; set; }
    public int PositionX { get; set; }
    public int PositionY { get; set; }

    public bool ClickThrough { get; set; } = true;
    public int ControllerIndex { get; set; } = -1;
    public int DeadzonePercent { get; set; } = 3;
    public HotkeyConfig Hotkey { get; set; } = HotkeyConfig.Default;

    public void Normalize()
    {
        Opacity = Clamp(Opacity, MinOpacity, MaxOpacity, 0.85);
        OverlayWidth = Clamp(OverlayWidth, MinOverlayWidth, MaxOverlayWidth, 236.0);
        OverlayHeight = Clamp(OverlayHeight, MinOverlayHeight, MaxOverlayHeight, 196.0);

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
        Opacity = Opacity,
        OverlayWidth = OverlayWidth,
        OverlayHeight = OverlayHeight,
        HasPosition = HasPosition,
        PositionX = PositionX,
        PositionY = PositionY,
        ClickThrough = ClickThrough,
        ControllerIndex = ControllerIndex,
        DeadzonePercent = DeadzonePercent,
        Hotkey = Hotkey,
    };

    private static double Clamp(double value, double min, double max, double fallback)
    {
        if (!double.IsFinite(value))
        {
            return fallback;
        }

        return Math.Clamp(value, min, max);
    }
}
