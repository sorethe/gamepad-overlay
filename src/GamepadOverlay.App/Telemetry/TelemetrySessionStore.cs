using System.Text;
using GamepadOverlay.Core.Telemetry;

namespace GamepadOverlay.App.Telemetry;

public sealed record SessionFileInfo(
    string FilePath,
    string Name,
    DateTimeOffset CreatedAt,
    int ControllerIndex,
    double DurationSeconds,
    int SampleCount)
{
    public string DisplayName
    {
        get
        {
            string name = string.IsNullOrWhiteSpace(Name)
                ? Path.GetFileNameWithoutExtension(FilePath)
                : Name;
            return name;
        }
    }

    public string Summary
    {
        get
        {
            string controller = ControllerIndex >= 0
                ? $"Controller {ControllerIndex + 1}"
                : "Controller unknown";
            return $"{CreatedAt.ToLocalTime():yyyy-MM-dd HH:mm}  ·  " +
                   $"{DurationSeconds:0.0}s  ·  {SampleCount} samples  ·  {controller}";
        }
    }
}

/// <summary>
/// Reads and writes recorded sessions under
/// <c>%APPDATA%\GamepadOverlay\sessions</c>. All methods are safe to call
/// from a background task and never throw for missing or corrupt files.
/// </summary>
internal static class TelemetrySessionStore
{
    // The serializer caps characters; this byte cap rejects absurd files
    // before they are read into memory.
    private const long MaxFileBytes = (long)SessionSerializer.MaxJsonLength * 4;

    public static string DirectoryPath =>
        Path.Combine(SettingsStore.DirectoryPath, "sessions");

    public static async Task<(List<SessionFileInfo> Sessions, int Corrupt, string? LastError)> ListAsync()
    {
        var sessions = new List<SessionFileInfo>();
        int corrupt = 0;
        string? lastError = null;

        string directory = DirectoryPath;
        if (!Directory.Exists(directory))
        {
            return (sessions, corrupt, lastError);
        }

        string[] files;
        try
        {
            files = Directory.GetFiles(directory, "*.json");
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return (sessions, corrupt, ex.Message);
        }

        Array.Sort(files, StringComparer.OrdinalIgnoreCase);

        foreach (string file in files)
        {
            try
            {
                if (new FileInfo(file).Length > MaxFileBytes)
                {
                    corrupt++;
                    lastError = "Session file is too large.";
                    continue;
                }

                string json = await File.ReadAllTextAsync(file).ConfigureAwait(false);
                if (!SessionSerializer.TryDeserialize(json, out SessionDocument? document, out string error) ||
                    document is null)
                {
                    corrupt++;
                    lastError = error;
                    continue;
                }

                sessions.Add(new SessionFileInfo(
                    file,
                    document.Name ?? Path.GetFileNameWithoutExtension(file),
                    document.CreatedAt,
                    document.ControllerIndex,
                    document.DurationSeconds,
                    document.Samples.Count));
            }
            catch (Exception ex) when (
                ex is IOException or UnauthorizedAccessException or NotSupportedException or
                    ArgumentException or System.Text.Json.JsonException)
            {
                corrupt++;
                lastError = ex.Message;
            }
        }

        sessions.Sort((left, right) => right.CreatedAt.CompareTo(left.CreatedAt));
        return (sessions, corrupt, lastError);
    }

    public static async Task<(SessionDocument? Document, string Error)> LoadAsync(string filePath)
    {
        try
        {
            if (new FileInfo(filePath).Length > MaxFileBytes)
            {
                return (null, "Session file is too large.");
            }

            string json = await File.ReadAllTextAsync(filePath).ConfigureAwait(false);
            if (!SessionSerializer.TryDeserialize(json, out SessionDocument? document, out string error) ||
                document is null)
            {
                return (null, error);
            }

            return (document, string.Empty);
        }
        catch (Exception ex) when (
            ex is IOException or UnauthorizedAccessException or NotSupportedException or
                ArgumentException or System.Text.Json.JsonException)
        {
            return (null, ex.Message);
        }
    }

    public static async Task<(string? Path, string Error)> SaveAsync(SessionDocument document)
    {
        try
        {
            Directory.CreateDirectory(DirectoryPath);
            string json = SessionSerializer.Serialize(document);
            string baseName = MakeSafeFileName(document.Name);
            string stamp = document.CreatedAt == default
                ? DateTimeOffset.Now.ToString("yyyyMMdd-HHmmss")
                : document.CreatedAt.ToLocalTime().ToString("yyyyMMdd-HHmmss");

            string path = Path.Combine(DirectoryPath, $"{stamp}-{baseName}.json");
            int suffix = 2;
            while (File.Exists(path))
            {
                path = Path.Combine(DirectoryPath, $"{stamp}-{baseName}-{suffix}.json");
                suffix++;
            }

            await WriteAtomicAsync(path, json).ConfigureAwait(false);
            return (path, string.Empty);
        }
        catch (Exception ex) when (
            ex is IOException or UnauthorizedAccessException or NotSupportedException or
                ArgumentException or System.Text.Json.JsonException)
        {
            return (null, ex.Message);
        }
    }

    public static async Task<string> SaveToPathAsync(SessionDocument document, string filePath)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(filePath) ?? DirectoryPath);
        string json = SessionSerializer.Serialize(document);
        await WriteAtomicAsync(filePath, json).ConfigureAwait(false);
        return filePath;
    }

    public static Task<bool> DeleteAsync(string filePath)
    {
        try
        {
            File.Delete(filePath);
            return Task.FromResult(true);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return Task.FromResult(false);
        }
    }

    private static async Task WriteAtomicAsync(string path, string json)
    {
        string temporaryPath = path + ".tmp";
        await File.WriteAllTextAsync(temporaryPath, json, new UTF8Encoding(false)).ConfigureAwait(false);
        File.Move(temporaryPath, path, overwrite: true);
    }

    private static string MakeSafeFileName(string? name)
    {
        var builder = new StringBuilder();
        foreach (char character in name ?? string.Empty)
        {
            if (char.IsLetterOrDigit(character) || character is '-' or '_')
            {
                builder.Append(character);
            }
            else if (character is ' ' or '.')
            {
                builder.Append('-');
            }

            if (builder.Length >= 48)
            {
                break;
            }
        }

        string result = builder.ToString().Trim('-');
        return result.Length == 0 ? "session" : result;
    }
}
