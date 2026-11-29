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

        if (profile.SchemaVersion is < 0 or > AppearanceProfile.CurrentSchemaVersion)
        {
            error = "The profile schema version is not supported.";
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

        int existingIndex = FindCustomProfileIndex(name);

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

        int index = FindCustomProfileIndex(normalized);
        if (index < 0)
        {
            error = $"No appearance profile named '{normalized}' was found.";
            return false;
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

    /// <summary>
    /// Renames an existing custom profile without touching built-in presets.
    /// The operation is atomic: all validation happens before the profile or
    /// active name is changed.
    /// </summary>
    public bool RenameProfile(string? oldName, string? newName, out string error)
    {
        string oldNormalized = AppearanceProfile.NormalizeName(oldName);
        if (oldNormalized.Length == 0)
        {
            error = "Choose an appearance profile to rename.";
            return false;
        }

        if (AppearancePresets.IsBuiltInName(oldNormalized))
        {
            error = $"'{oldNormalized}' is a built-in preset and cannot be renamed.";
            return false;
        }

        int index = FindCustomProfileIndex(oldNormalized);
        if (index < 0)
        {
            error = $"No appearance profile named '{oldNormalized}' was found.";
            return false;
        }

        string rawNewName = newName?.Trim() ?? string.Empty;
        if (rawNewName.Length == 0)
        {
            error = "A profile name is required.";
            return false;
        }

        if (rawNewName.Length > AppearanceProfile.MaxNameLength)
        {
            error = $"Profile names cannot be longer than {AppearanceProfile.MaxNameLength} characters.";
            return false;
        }

        string newNormalized = AppearanceProfile.NormalizeName(rawNewName);
        if (AppearancePresets.IsBuiltInName(newNormalized))
        {
            error = $"'{newNormalized}' is a built-in preset and cannot be used.";
            return false;
        }

        for (int otherIndex = 0; otherIndex < CustomProfiles.Count; otherIndex++)
        {
            if (otherIndex == index)
            {
                continue;
            }

            AppearanceProfile? other = CustomProfiles[otherIndex];
            if (other is not null &&
                string.Equals(other.Name, newNormalized, StringComparison.OrdinalIgnoreCase))
            {
                error = $"An appearance profile named '{newNormalized}' already exists.";
                return false;
            }
        }

        bool activeWasOld = ActiveProfileName is not null &&
            string.Equals(
                AppearanceProfile.NormalizeName(ActiveProfileName),
                oldNormalized,
                StringComparison.OrdinalIgnoreCase);

        AppearanceProfile profile = CustomProfiles[index];
        profile.Name = newNormalized;
        if (activeWasOld)
        {
            ActiveProfileName = newNormalized;
        }

        error = string.Empty;
        return true;
    }

    /// <summary>
    /// Marks the current appearance as locally edited by clearing the active
    /// profile name. Property setters deliberately do not call this.
    /// </summary>
    public void MarkCurrentEdited()
    {
        ActiveProfileName = null;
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
            Name = AppearancePresets.CreateFreeCustomName(name, EnumerateCustomProfileNames()),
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
        out string error)
    {
        if (!AppearanceJson.TryDeserializeProfile(json, out profile, out error))
        {
            return false;
        }

        if (profile is null)
        {
            error = "Profile JSON does not contain a profile.";
            return false;
        }

        if (AppearancePresets.IsBuiltInName(profile.Name))
        {
            profile.Name = AppearancePresets.CreateFreeCustomName(
                profile.Name,
                EnumerateCustomProfileNames());
        }

        return true;
    }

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

    private int FindCustomProfileIndex(string name)
    {
        for (int index = 0; index < CustomProfiles.Count; index++)
        {
            AppearanceProfile? profile = CustomProfiles[index];
            if (profile is not null &&
                string.Equals(profile.Name, name, StringComparison.OrdinalIgnoreCase))
            {
                return index;
            }
        }

        return -1;
    }

    private IEnumerable<string> EnumerateCustomProfileNames()
    {
        foreach (AppearanceProfile profile in CustomProfiles)
        {
            if (profile is not null && !string.IsNullOrWhiteSpace(profile.Name))
            {
                yield return profile.Name;
            }
        }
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
