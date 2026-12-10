namespace SeriesOrganizer.Core.Media;

/// <summary>
/// The single home for the file extension lists used by scanning and cleanup.
/// Extensions are compared case-insensitively and with or without a leading dot.
/// </summary>
public static class MediaExtensions
{
    private static readonly string[] Video = { "mkv", "avi", "mpg", "mp4", "wmv", "mpeg", "divx" };

    private static readonly string[] Preserved = { "iso", "zip", "rar", "7z", "msi" };

    private static readonly string[] Protected =
    {
        "exe", "dll", "bat", "cmd", "com", "ps1", "sh", "jar", "appimage", "dmg", "pkg", "deb", "rpm", "apk"
    };

    private static readonly HashSet<string> VideoSet = new(Video, StringComparer.OrdinalIgnoreCase);

    private static readonly HashSet<string> PreservedSet = new(Preserved, StringComparer.OrdinalIgnoreCase);

    /// <summary>Video extensions (without dot).</summary>
    public static IReadOnlyList<string> VideoExtensions => Video;

    /// <summary>Extensions of files that are kept and make a folder non-empty (without dot).</summary>
    public static IReadOnlyList<string> PreservedExtensions => Preserved;

    /// <summary>Default extensions of executable-like files that are protected from deletion (without dot).</summary>
    public static IReadOnlyList<string> DefaultProtectedExtensions => Protected;

    public static bool IsVideo(string? extension) => VideoSet.Contains(NormalizeExtension(extension));

    public static bool IsPreserved(string? extension) => PreservedSet.Contains(NormalizeExtension(extension));

    /// <summary>True for video or preserved extensions.</summary>
    public static bool IsKeep(string? extension) => IsVideo(extension) || IsPreserved(extension);

    /// <summary>True when the extension is contained in the given protected set (case-insensitive).</summary>
    public static bool IsProtected(string? extension, IEnumerable<string> extensions)
    {
        ArgumentNullException.ThrowIfNull(extensions);

        var normalized = NormalizeExtension(extension);
        if (normalized.Length == 0)
        {
            return false;
        }

        return extensions.Any(e => string.Equals(NormalizeExtension(e), normalized, StringComparison.OrdinalIgnoreCase));
    }

    /// <summary>The one normalisation rule: trim, strip leading dots, lower-case invariantly; null becomes empty.</summary>
    public static string NormalizeExtension(string? extension) =>
        (extension ?? string.Empty).Trim().TrimStart('.').ToLowerInvariant();
}
