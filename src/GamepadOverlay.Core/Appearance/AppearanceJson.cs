using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.Json.Serialization.Metadata;

namespace GamepadOverlay.Core.Appearance;

/// <summary>
/// JSON options and helpers for appearance profiles. The options match the
/// settings file (indented output and string enums) so exported profiles are
/// readable and stable.
/// </summary>
public static class AppearanceJson
{
    public static JsonSerializerOptions Options { get; } = CreateOptions();

    public static string SerializeProfile(AppearanceProfile profile)
    {
        ArgumentNullException.ThrowIfNull(profile);
        AppearanceProfile clone = profile.Clone();
        clone.IsBuiltIn = false;
        clone.Normalize();
        return JsonSerializer.Serialize(clone, Options);
    }

    public static bool TryDeserializeProfile(
        string? json,
        out AppearanceProfile? profile,
        out string error)
    {
        profile = null;
        error = string.Empty;

        if (string.IsNullOrWhiteSpace(json))
        {
            error = "Profile JSON is empty.";
            return false;
        }

        AppearanceProfile? parsed;
        try
        {
            parsed = JsonSerializer.Deserialize<AppearanceProfile>(json, Options);
        }
        catch (JsonException)
        {
            error = "Profile JSON is invalid.";
            return false;
        }
        catch (NotSupportedException)
        {
            error = "Profile JSON uses an unsupported format.";
            return false;
        }

        if (parsed is null)
        {
            error = "Profile JSON does not contain a profile.";
            return false;
        }

        string name = AppearanceProfile.NormalizeName(parsed.Name);
        if (name.Length == 0)
        {
            error = "A profile name is required.";
            return false;
        }

        int rawNameLength = parsed.Name is null ? 0 : parsed.Name.Trim().Length;
        if (rawNameLength > AppearanceProfile.MaxNameLength)
        {
            error = $"Profile names cannot be longer than {AppearanceProfile.MaxNameLength} characters.";
            return false;
        }

        if (parsed.SchemaVersion < 0)
        {
            error = "Profile schema version is invalid.";
            return false;
        }

        if (parsed.SchemaVersion > AppearanceProfile.CurrentSchemaVersion)
        {
            error = $"Profile schema version {parsed.SchemaVersion} is newer than this build supports.";
            return false;
        }

        if (parsed.Appearance is null)
        {
            error = "Profile JSON does not contain appearance settings.";
            return false;
        }

        if (!AppearanceValidation.TryValidate(parsed.Appearance, out string reason))
        {
            error = $"The profile has invalid appearance settings: {reason}";
            return false;
        }

        parsed.Name = name;
        parsed.SchemaVersion = parsed.SchemaVersion == 0
            ? AppearanceProfile.CurrentSchemaVersion
            : parsed.SchemaVersion;
        parsed.IsBuiltIn = false;
        parsed.Appearance.Normalize();
        profile = parsed;
        return true;
    }

    private static JsonSerializerOptions CreateOptions()
    {
        var options = new JsonSerializerOptions
        {
            WriteIndented = true,
            PropertyNameCaseInsensitive = true,
            AllowTrailingCommas = true,
            ReadCommentHandling = JsonCommentHandling.Skip,
            NumberHandling = JsonNumberHandling.AllowNamedFloatingPointLiterals,
            TypeInfoResolver = new DefaultJsonTypeInfoResolver(),
        };
        options.Converters.Add(new JsonStringEnumConverter());
        options.MakeReadOnly();
        return options;
    }
}
