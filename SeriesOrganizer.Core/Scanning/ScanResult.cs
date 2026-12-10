using SeriesOrganizer.Core.Models;

namespace SeriesOrganizer.Core.Scanning;

/// <summary>Typed reason codes for problems met during a scan. Carries no localized text.</summary>
public enum ScanIssueCode
{
    /// <summary>No root folder was given.</summary>
    RootFolderNotSpecified,

    /// <summary>The root folder does not exist.</summary>
    RootFolderNotFound,

    /// <summary>Enumerating the root folder failed.</summary>
    EnumerationFailed
}

/// <summary>A problem met during a scan, identified by code and the path it concerns.</summary>
public sealed record ScanIssue(ScanIssueCode Code, string? Path = null, string? Detail = null);

/// <summary>The structured outcome of a scan. The scan time is added by the caller.</summary>
public sealed class ScanResult
{
    public ScanResult(IEnumerable<Episode> episodes, IEnumerable<string> unrecognizedFiles, IEnumerable<ScanIssue> issues)
    {
        ArgumentNullException.ThrowIfNull(episodes);
        ArgumentNullException.ThrowIfNull(unrecognizedFiles);
        ArgumentNullException.ThrowIfNull(issues);

        Episodes = episodes.ToList();
        UnrecognizedFiles = unrecognizedFiles.ToList();
        Issues = issues.ToList();
    }

    public IReadOnlyList<Episode> Episodes { get; }

    /// <summary>Full paths of video files that matched no known series.</summary>
    public IReadOnlyList<string> UnrecognizedFiles { get; }

    public IReadOnlyList<ScanIssue> Issues { get; }
}
