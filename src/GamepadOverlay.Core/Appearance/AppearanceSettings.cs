using System.Text.Json.Serialization;

namespace GamepadOverlay.Core.Appearance;

/// <summary>
/// The persisted appearance block: the current appearance, user profiles and
/// the name of the profile that was last applied. Functional settings are
/// deliberately absent, so applying or importing a profile cannot alter
/// position, click-through, controller selection, deadzone or hotkeys.
/// </summary>
public sealed class AppearanceSettings
{
    public const int MaxCustomProfiles = 64;

    private OverlayAppearance? _current = OverlayAppearance.CreateDefault();
    private List<AppearanceProfile>? _customProfiles = new();

    /// <summary>The live appearance. Editing it does not implicitly re-apply a profile.</summary>
    public OverlayAppearance Current
    {
        get => _current ??= OverlayAppearance.CreateDefault();
        set => _current = value ?? OverlayAppearance.CreateDefault();
    }

    /// <summary>User-created profiles. Built-in presets are never stored here.</summary>
    public List<AppearanceProfile> CustomProfiles
    {
        get => _customProfiles ??= new List<AppearanceProfile>();
        set => _customProfiles = value ?? new List<AppearanceProfile>();
    }

    public string? ActiveProfileName { get; set; } = AppearancePresets.DefaultName;

    public static AppearanceSettings CreateDefault() => new();

    /// <summary>Built-in presets followed by cloned custom profiles.</summary>
    [JsonIgnore]
    public IReadOnlyList<AppearanceProfile> AllProfiles
    {
        get
        {
            var profiles = new List<AppearanceProfile>(AppearancePresets.Names.Count + CustomProfiles.Count);
            profiles.AddRange(AppearancePresets.All);
            foreach (AppearanceProfile profile in CustomProfiles)
            {
                if (profile is not null)
                {
                    profiles.Add(profile.Clone());
                }
            }

            return profiles;
        }
    }

    public void Normalize()
    {
        Current.Normalize();

        var normalizedProfiles = new List<AppearanceProfile>();
        var seenNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        foreach (AppearanceProfile? profile in CustomProfiles)
        {
            if (profile is null)
            {
                continue;
            }

            profile.IsBuiltIn = false;
            string name = AppearanceProfile.NormalizeName(profile.Name);
            if (name.Length == 0 || AppearancePresets.IsBuiltInName(name))
            {
                continue;
            }

            if (!seenNames.Add(name))
            {
                continue;
            }

            if (normalizedProfiles.Count >= MaxCustomProfiles)
            {
                break;
            }

            profile.Name = name;
            if (profile.SchemaVersion <= 0)
            {
                profile.SchemaVersion = AppearanceProfile.CurrentSchemaVersion;
            }

            profile.Appearance.Normalize();
            normalizedProfiles.Add(profile);
        }

        _customProfiles = normalizedProfiles;
        ActiveProfileName = NormalizeActiveProfileName(ActiveProfileName);
    }

    public AppearanceProfile? FindProfile(string? name)
    {
        string normalized = AppearanceProfile.NormalizeName(name);
        if (normalized.Length == 0)
        {
            return null;
        }

        if (AppearancePresets.TryGet(normalized, out AppearanceProfile? preset))
        {
            return preset;
        }

        foreach (AppearanceProfile profile in CustomProfiles)
        {
            if (profile is not null &&
                string.Equals(profile.Name, normalized, StringComparison.OrdinalIgnoreCase))
            {
                return profile.Clone();
            }
        }

        return null;
    }

    public bool ApplyProfile(string? name, out string error)
    {
        string normalized = AppearanceProfile.NormalizeName(name);
        AppearanceProfile? profile = FindProfile(normalized);
        if (profile is null)
        {
            error = normalized.Length == 0
                ? "Choose an appearance profile to apply."
                : $"No appearance profile named '{normalized}' was found.";
            return false;
        }

        return ApplyProfile(profile, out error);
    }

    public bool ApplyProfile(AppearanceProfile? profile, out string error)
    {
        if (profile is null)
        {
            error = "The appearance profile is missing.";
            return false;
        }

        if (profile.SchemaVersion > AppearanceProfile.CurrentSchemaVersion)
        {
            error =
                $"Profile schema version {profile.SchemaVersion} is newer than this build supports.";
            return false;
        }

        OverlayAppearance appearance = profile.Appearance.Clone();
        appearance.Normalize();
        Current = appearance;
        string appliedName = AppearanceProfile.NormalizeName(profile.Name);
        ActiveProfileName = appliedName.Length == 0 ? null : appliedName;

        error = string.Empty;
        return true;
    }

    public bool AddOrReplaceProfile(AppearanceProfile? profile, out string error)
    {
        if (profile is null)
        {
            error = "The appearance profile is missing.";
            return false;
        }

        string rawName = profile.Name?.Trim() ?? string.Empty;
        if (rawName.Length == 0)
        {
            error = "A profile name is required.";
            return false;
        }

        if (rawName.Length > AppearanceProfile.MaxNameLength)
        {
            error = $"Profile names cannot be longer than {AppearanceProfile.MaxNameLength} characters.";
            return false;
        }

        string name = AppearanceProfile.NormalizeName(rawName);
        if (AppearancePresets.IsBuiltInName(name))
        {
            error = $"'{name}' is a built-in preset and cannot be replaced.";
            return false;
        }

        if (profile.SchemaVersion < 0 ||
            profile.SchemaVersion > AppearanceProfile.CurrentSchemaVersion)
        {
            error = "The profile schema version is not supported.";
            return false;
        }

        int existingIndex = -1;
        for (int index = 0; index < CustomProfiles.Count; index++)
        {
            AppearanceProfile? existing = CustomProfiles[index];
            if (existing is not null &&
                string.Equals(existing.Name, name, StringComparison.OrdinalIgnoreCase))
            {
                existingIndex = index;
                break;
            }
        }

        if (existingIndex < 0 && CustomProfiles.Count >= MaxCustomProfiles)
        {
            error = $"At most {MaxCustomProfiles} custom profiles can be stored.";
            return false;
        }

        AppearanceProfile copy = profile.Clone();
        copy.Name = name;
        copy.IsBuiltIn = false;
        copy.SchemaVersion = copy.SchemaVersion <= 0
            ? AppearanceProfile.CurrentSchemaVersion
            : copy.SchemaVersion;
        copy.Appearance.Normalize();

        if (existingIndex >= 0)
        {
            CustomProfiles[existingIndex] = copy;
        }
        else
        {
            CustomProfiles.Add(copy);
        }

        if (ActiveProfileName is not null &&
            string.Equals(
                AppearanceProfile.NormalizeName(ActiveProfileName),
                name,
                StringComparison.OrdinalIgnoreCase))
        {
            ActiveProfileName = name;
        }

        error = string.Empty;
        return true;
    }

    public bool RemoveProfile(string? name, out string error)
    {
        string normalized = AppearanceProfile.NormalizeName(name);
        if (normalized.Length == 0)
        {
            error = "Choose an appearance profile to remove.";
            return false;
        }

        if (AppearancePresets.IsBuiltInName(normalized))
        {
            error = $"'{normalized}' is a built-in preset and cannot be removed.";
            return false;
        }

        for (int index = 0; index < CustomProfiles.Count; index++)
        {
            AppearanceProfile? profile = CustomProfiles[index];
            if (profile is null ||
                !string.Equals(profile.Name, normalized, StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            CustomProfiles.RemoveAt(index);
            if (ActiveProfileName is not null &&
                string.Equals(
                    AppearanceProfile.NormalizeName(ActiveProfileName),
                    normalized,
                    StringComparison.OrdinalIgnoreCase))
            {
                ActiveProfileName = null;
            }

            error = string.Empty;
            return true;
        }

        error = $"No appearance profile named '{normalized}' was found.";
        return false;
    }

    /// <summary>Restores the current appearance to the shipped default; custom profiles are kept.</summary>
    public void RestoreDefault()
    {
        Current = OverlayAppearance.CreateDefault();
        Current.Normalize();
        ActiveProfileName = AppearancePresets.DefaultName;
    }

    public AppearanceProfile CreateProfile(string? name)
    {
        var profile = new AppearanceProfile
        {
            Name = AppearanceProfile.NormalizeName(name),
            Appearance = Current.Clone(),
            IsBuiltIn = false,
        };
        profile.Appearance.Normalize();
        return profile;
    }

    public string ExportProfileJson(AppearanceProfile profile)
    {
        ArgumentNullException.ThrowIfNull(profile);
        return AppearanceJson.SerializeProfile(profile);
    }

    public bool TryExportProfileJson(string? name, out string json, out string error)
    {
        AppearanceProfile? profile = FindProfile(name);
        if (profile is null)
        {
            json = string.Empty;
            error = "No appearance profile was found with that name.";
            return false;
        }

        json = AppearanceJson.SerializeProfile(profile);
        error = string.Empty;
        return true;
    }

    public bool TryImportProfileJson(
        string? json,
        out AppearanceProfile? profile,
        out string error) =>
        AppearanceJson.TryDeserializeProfile(json, out profile, out error);

    public AppearanceSettings Clone()
    {
        var clone = new AppearanceSettings
        {
            Current = Current.Clone(),
            ActiveProfileName = ActiveProfileName,
        };

        foreach (AppearanceProfile profile in CustomProfiles)
        {
            if (profile is not null)
            {
                clone.CustomProfiles.Add(profile.Clone());
            }
        }

        return clone;
    }

    private string? NormalizeActiveProfileName(string? name)
    {
        string normalized = AppearanceProfile.NormalizeName(name);
        if (normalized.Length == 0)
        {
            return null;
        }

        if (AppearancePresets.TryGet(normalized, out AppearanceProfile? preset) &&
            preset is not null)
        {
            return preset.Name;
        }

        foreach (AppearanceProfile profile in CustomProfiles)
        {
            if (profile is not null &&
                string.Equals(profile.Name, normalized, StringComparison.OrdinalIgnoreCase))
            {
                return profile.Name;
            }
        }

        return null;
    }
}
