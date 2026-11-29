namespace GamepadOverlay.Core.Appearance;

/// <summary>
/// A named, portable appearance configuration. Built-in presets and user
/// profiles share this shape so both can be exported and imported as JSON.
/// </summary>
public sealed class AppearanceProfile
{
    public const int CurrentSchemaVersion = 1;
    public const int MaxNameLength = 48;

    private OverlayAppearance? _appearance = OverlayAppearance.CreateDefault();

    /// <summary>Schema version written by this build. Newer versions are rejected on import.</summary>
    public int SchemaVersion { get; set; } = CurrentSchemaVersion;

    public string Name { get; set; } = string.Empty;

    public OverlayAppearance Appearance
    {
        get => _appearance ??= OverlayAppearance.CreateDefault();
        set => _appearance = value ?? OverlayAppearance.CreateDefault();
    }

    /// <summary>True for presets shipped with the app; user profiles are always false.</summary>
    public bool IsBuiltIn { get; set; }

    public void Normalize()
    {
        Name = NormalizeName(Name);

        if (SchemaVersion <= 0)
        {
            SchemaVersion = CurrentSchemaVersion;
        }

        Appearance.Normalize();
    }

    public AppearanceProfile Clone() => new()
    {
        SchemaVersion = SchemaVersion,
        Name = Name,
        Appearance = Appearance.Clone(),
        IsBuiltIn = IsBuiltIn,
    };

    /// <summary>Trims and bounds a profile name. Returns an empty string when nothing remains.</summary>
    public static string NormalizeName(string? name)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            return string.Empty;
        }

        string trimmed = name.Trim();
        return trimmed.Length <= MaxNameLength ? trimmed : trimmed[..MaxNameLength];
    }
}
