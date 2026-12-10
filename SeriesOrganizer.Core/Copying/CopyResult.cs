namespace SeriesOrganizer.Core.Copying;

/// <summary>Typed reason codes for a copy that was rejected before any write. Carries no localized text.</summary>
public enum CopyIssueCode
{
    None,

    /// <summary>No source folder was given.</summary>
    SourceNotSpecified,

    /// <summary>The source folder does not exist.</summary>
    SourceNotFound,

    /// <summary>No destination folder was given.</summary>
    DestinationNotSpecified,

    /// <summary>The destination is the source itself or located inside it.</summary>
    DestinationInsideSource
}

/// <summary>A file or folder that could not be copied, with the reason.</summary>
public sealed record CopyError(string Path, string Message);

/// <summary>The structured outcome of a copy run.</summary>
public sealed class CopyResult
{
    public CopyResult(CopyIssueCode issue, int copiedFiles, int skippedFiles, long bytesCopied, IEnumerable<CopyError> errors)
    {
        ArgumentNullException.ThrowIfNull(errors);

        Issue = issue;
        CopiedFiles = copiedFiles;
        SkippedFiles = skippedFiles;
        BytesCopied = bytesCopied;
        Errors = errors.ToList();
    }

    /// <summary>The reason the copy was rejected, or <see cref="CopyIssueCode.None"/> when it ran.</summary>
    public CopyIssueCode Issue { get; }

    public int CopiedFiles { get; }

    /// <summary>Files left alone because the destination copy was already up to date.</summary>
    public int SkippedFiles { get; }

    public long BytesCopied { get; }

    public IReadOnlyList<CopyError> Errors { get; }

    public bool Succeeded => Issue == CopyIssueCode.None && Errors.Count == 0;

    internal static CopyResult Rejected(CopyIssueCode issue) => new(issue, 0, 0, 0, Array.Empty<CopyError>());
}
