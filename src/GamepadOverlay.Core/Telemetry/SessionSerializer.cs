using System.Text.Json;
using System.Text.Json.Serialization.Metadata;

namespace GamepadOverlay.Core.Telemetry;

/// <summary>
/// Reads and writes versioned session documents. Serialization deliberately
/// uses its own <see cref="JsonSerializerOptions"/> (camelCase, compact, no
/// string-enum converter) so session files are independent of the app's
/// settings JSON configuration.
/// </summary>
public static class SessionSerializer
{
    /// <summary>Canonical session format marker.</summary>
    public const string Format = SessionDocument.FormatName;

    /// <summary>Highest supported session schema version.</summary>
    public const int CurrentSchemaVersion = SessionDocument.CurrentSchemaVersion;

    /// <summary>Hard limit on samples accepted from a file.</summary>
    public const int MaxSamples = 500_000;

    /// <summary>Hard limit on session JSON length in characters (64 MB).</summary>
    public const int MaxJsonLength = 64 * 1024 * 1024;

    /// <summary>Options used for session documents only.</summary>
    public static JsonSerializerOptions Options { get; } = CreateOptions();

    /// <summary>Serializes a normalized copy of <paramref name="document"/> to compact JSON.</summary>
    public static string Serialize(SessionDocument document)
    {
        ArgumentNullException.ThrowIfNull(document);
        SessionDocument copy = Copy(document);
        copy.Normalize();
        return JsonSerializer.Serialize(copy, Options);
    }

    /// <summary>
    /// Parses and validates a session document. Returns <c>false</c> with a
    /// human-readable <paramref name="error"/> instead of throwing.
    /// </summary>
    public static bool TryDeserialize(
        string? json,
        out SessionDocument? document,
        out string error)
    {
        document = null;
        error = string.Empty;

        if (string.IsNullOrWhiteSpace(json))
        {
            error = "Session JSON is empty.";
            return false;
        }

        if (json.Length > MaxJsonLength)
        {
            error = "Session JSON is too large.";
            return false;
        }

        SessionDocument? parsed;
        try
        {
            using JsonDocument parsedJson = JsonDocument.Parse(
                json,
                new JsonDocumentOptions
                {
                    AllowTrailingCommas = true,
                    CommentHandling = JsonCommentHandling.Skip,
                });

            JsonElement root = parsedJson.RootElement;
            if (root.ValueKind != JsonValueKind.Object)
            {
                error = "Session JSON does not contain an object.";
                return false;
            }

            if (!TryFindProperty(root, "format", out JsonElement formatElement) ||
                formatElement.ValueKind != JsonValueKind.String ||
                !string.Equals(formatElement.GetString(), Format, StringComparison.Ordinal))
            {
                error = $"Session format must be '{Format}'.";
                return false;
            }

            if (!TryFindProperty(root, "schemaVersion", out JsonElement schemaElement) ||
                !schemaElement.TryGetInt32(out int schemaVersion))
            {
                error = "Session schema version is missing or invalid.";
                return false;
            }

            if (schemaVersion < 1)
            {
                error = $"Session schema version {schemaVersion} is invalid.";
                return false;
            }

            if (schemaVersion > CurrentSchemaVersion)
            {
                error = $"Session schema version {schemaVersion} is newer than this build supports.";
                return false;
            }

            if (!TryFindProperty(root, "samples", out JsonElement samplesElement) ||
                samplesElement.ValueKind != JsonValueKind.Array)
            {
                error = "Session JSON does not contain a samples array.";
                return false;
            }

            if (samplesElement.GetArrayLength() > MaxSamples)
            {
                error = $"Session contains more than {MaxSamples} samples.";
                return false;
            }

            parsed = root.Deserialize<SessionDocument>(Options);
        }
        catch (JsonException)
        {
            error = "Session JSON is invalid.";
            return false;
        }
        catch (NotSupportedException)
        {
            error = "Session JSON uses an unsupported format.";
            return false;
        }

        if (parsed is null)
        {
            error = "Session JSON does not contain a session.";
            return false;
        }

        if (parsed.Samples.Count > MaxSamples)
        {
            error = $"Session contains more than {MaxSamples} samples.";
            return false;
        }

        double previousTime = 0.0;
        bool first = true;
        foreach (SessionSample? sample in parsed.Samples)
        {
            if (sample is null)
            {
                error = "Session contains a null sample.";
                return false;
            }

            if (!IsFiniteSample(sample))
            {
                error = "Session contains a sample with non-finite values.";
                return false;
            }

            if (sample.TimeSeconds < 0.0)
            {
                error = "Session contains a sample with a negative time.";
                return false;
            }

            if (!first && sample.TimeSeconds < previousTime)
            {
                error = "Session sample times are not monotonic.";
                return false;
            }

            previousTime = sample.TimeSeconds;
            first = false;
        }

        parsed.Normalize();
        document = parsed;
        return true;
    }

    private static bool IsFiniteSample(SessionSample sample) =>
        double.IsFinite(sample.TimeSeconds) &&
        double.IsFinite(sample.ThrottlePercent) &&
        double.IsFinite(sample.BrakePercent) &&
        double.IsFinite(sample.SteeringPercent) &&
        double.IsFinite(sample.LeftStickYPercent) &&
        double.IsFinite(sample.RightStickXPercent) &&
        double.IsFinite(sample.RightStickYPercent);

    private static SessionDocument Copy(SessionDocument document)
    {
        var copy = new SessionDocument
        {
            Format = SessionDocument.FormatName,
            SchemaVersion = document.SchemaVersion,
            Name = document.Name,
            CreatedAt = document.CreatedAt,
            ControllerIndex = document.ControllerIndex,
            SampleIntervalMilliseconds = document.SampleIntervalMilliseconds,
            DurationSeconds = document.DurationSeconds,
        };

        foreach (SessionSample? sample in document.Samples)
        {
            if (sample is null)
            {
                continue;
            }

            copy.Samples.Add(new SessionSample
            {
                TimeSeconds = sample.TimeSeconds,
                Connected = sample.Connected,
                ThrottlePercent = sample.ThrottlePercent,
                BrakePercent = sample.BrakePercent,
                SteeringPercent = sample.SteeringPercent,
                LeftStickYPercent = sample.LeftStickYPercent,
                RightStickXPercent = sample.RightStickXPercent,
                RightStickYPercent = sample.RightStickYPercent,
                Buttons = sample.Buttons,
                ControllerIndex = sample.ControllerIndex,
            });
        }

        return copy;
    }

    private static bool TryFindProperty(
        JsonElement element,
        string propertyName,
        out JsonElement value)
    {
        foreach (JsonProperty property in element.EnumerateObject())
        {
            if (string.Equals(property.Name, propertyName, StringComparison.OrdinalIgnoreCase))
            {
                value = property.Value;
                return true;
            }
        }

        value = default;
        return false;
    }

    private static JsonSerializerOptions CreateOptions()
    {
        var options = new JsonSerializerOptions
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
            PropertyNameCaseInsensitive = true,
            WriteIndented = false,
            AllowTrailingCommas = true,
            ReadCommentHandling = JsonCommentHandling.Skip,
            TypeInfoResolver = new DefaultJsonTypeInfoResolver(),
        };
        options.MakeReadOnly();
        return options;
    }
}
