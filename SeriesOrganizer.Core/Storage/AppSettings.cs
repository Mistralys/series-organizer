using System.Text.Json;
using System.Text.Json.Serialization;
using SeriesOrganizer.Core.Media;

namespace SeriesOrganizer.Core.Storage;

/// <summary>The persisted user settings (<c>settings.json</c>).</summary>
public sealed class AppSettings
{
    private IReadOnlyList<string>? cleanupProtectedExtensions;

    public string? LastRootFolder { get; set; }

    public string? LastTargetFolder { get; set; }

    public string? LastCopyToFolder { get; set; }

    public ThemeMode Theme { get; set; } = ThemeMode.Dark;

    /// <summary>The UI language code; null means the system language.</summary>
    public string? Language { get; set; }

    /// <summary>
    /// Extensions of protected files, lower case without leading dot. Null means the built-in defaults apply.
    /// Assigned values are normalised.
    /// </summary>
    public IReadOnlyList<string>? CleanupProtectedExtensions
    {
        get => cleanupProtectedExtensions;
        set => cleanupProtectedExtensions = value?
            .Select(MediaExtensions.NormalizeExtension)
            .Where(e => e.Length > 0)
            .Distinct()
            .ToList();
    }

    /// <summary>Keys this version does not know, kept so a save does not drop them.</summary>
    [JsonExtensionData]
    public Dictionary<string, JsonElement>? ExtensionData { get; set; }
}
