using System.Globalization;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace SeriesOrganizer.Core.Storage;

/// <summary>Why a stored file could not be used as-is.</summary>
public enum LoadIssue
{
    None,

    /// <summary>The content was invalid; it was renamed to <c>{file}.corrupt-{timestamp}</c> and defaults are in use.</summary>
    Corrupt,

    /// <summary>The file exists but could not be read; defaults are in use and the file is never overwritten.</summary>
    Unreadable
}

public enum JsonReadStatus
{
    Ok,
    Missing,
    Corrupt,
    Unreadable
}

/// <summary>The side-effect-free outcome of reading a JSON file.</summary>
public sealed record JsonReadResult<T>(JsonReadStatus Status, T? Value, string? Error = null) where T : class;

/// <summary>
/// A JSON file holding one object of type <typeparamref name="T"/>: tolerant loading (absent, corrupt and
/// unreadable files each have a defined outcome) and atomic saving.
/// </summary>
public sealed class JsonFileStore<T> where T : class, new()
{
    private static readonly JsonSerializerOptions Options = new()
    {
        WriteIndented = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        ReadCommentHandling = JsonCommentHandling.Skip,
        AllowTrailingCommas = true,
        Converters = { new JsonStringEnumConverter(JsonNamingPolicy.CamelCase) }
    };

    public JsonFileStore(string path)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(path);

        Path = path;
    }

    public string Path { get; }

    /// <summary>The issue found by the last <see cref="Load"/>.</summary>
    public LoadIssue LoadIssue { get; private set; }

    /// <summary>Reads the file without touching it. Never throws for file or content problems.</summary>
    public static JsonReadResult<T> TryRead(string path)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(path);

        try
        {
            if (!File.Exists(path))
            {
                return new JsonReadResult<T>(JsonReadStatus.Missing, null);
            }

            var value = JsonSerializer.Deserialize<T>(File.ReadAllBytes(path), Options);

            return value == null
                ? new JsonReadResult<T>(JsonReadStatus.Corrupt, null, "The file holds a null value.")
                : new JsonReadResult<T>(JsonReadStatus.Ok, value);
        }
        catch (Exception ex) when (ex is JsonException or NotSupportedException)
        {
            return new JsonReadResult<T>(JsonReadStatus.Corrupt, null, ex.Message);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return new JsonReadResult<T>(JsonReadStatus.Unreadable, null, ex.Message);
        }
    }

    /// <summary>
    /// Loads the value: defaults for an absent file; for a corrupt file, the file is renamed aside and defaults
    /// are returned; for an unreadable file, defaults are returned and saving is disabled for this store.
    /// </summary>
    public T Load()
    {
        var read = TryRead(Path);

        switch (read.Status)
        {
            case JsonReadStatus.Ok:
                LoadIssue = LoadIssue.None;
                return read.Value!;

            case JsonReadStatus.Corrupt:
                LoadIssue = TryBackUpCorrupt() ? LoadIssue.Corrupt : LoadIssue.Unreadable;
                return new T();

            case JsonReadStatus.Unreadable:
                LoadIssue = LoadIssue.Unreadable;
                return new T();

            default:
                LoadIssue = LoadIssue.None;
                return new T();
        }
    }

    /// <summary>
    /// Writes the value through a temporary file and an atomic replace. Returns false, writing nothing, when the
    /// existing file was unreadable at load time.
    /// </summary>
    /// <exception cref="IOException">The write failed; the previous file is unchanged.</exception>
    /// <exception cref="UnauthorizedAccessException">The write was denied; the previous file is unchanged.</exception>
    public bool Save(T value)
    {
        ArgumentNullException.ThrowIfNull(value);

        if (LoadIssue == LoadIssue.Unreadable)
        {
            return false;
        }

        var bytes = JsonSerializer.SerializeToUtf8Bytes(value, Options);
        var directory = System.IO.Path.GetDirectoryName(System.IO.Path.GetFullPath(Path))!;
        Directory.CreateDirectory(directory);

        var temp = System.IO.Path.Combine(directory, System.IO.Path.GetFileName(Path) + ".tmp-" + Guid.NewGuid().ToString("N"));

        try
        {
            File.WriteAllBytes(temp, bytes);
            File.Move(temp, Path, overwrite: true);
        }
        catch
        {
            TryDelete(temp);
            throw;
        }

        return true;
    }

    private bool TryBackUpCorrupt()
    {
        var stamp = DateTime.UtcNow.ToString("yyyyMMddHHmmss", CultureInfo.InvariantCulture);
        var target = Path + ".corrupt-" + stamp;

        for (var i = 1; File.Exists(target); i++)
        {
            target = Path + ".corrupt-" + stamp + "-" + i.ToString(CultureInfo.InvariantCulture);
        }

        try
        {
            File.Move(Path, target);

            return true;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return false;
        }
    }

    private static void TryDelete(string path)
    {
        try
        {
            File.Delete(path);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            // Best effort: the original failure is the one worth reporting.
        }
    }
}
