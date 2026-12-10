namespace SeriesOrganizer.Core.Organizing;

/// <summary>The outcome of organizing a single episode file.</summary>
public enum OrganizeStatus
{
    /// <summary>The file was moved to its target path.</summary>
    Moved,

    /// <summary>The target already existed; the source was left untouched.</summary>
    Skipped,

    /// <summary>Moving failed; see <see cref="OrganizeEntry.Error"/>.</summary>
    Failed
}

/// <summary>The per-file result of an organize run.</summary>
public sealed record OrganizeEntry(string SourcePath, string TargetPath, OrganizeStatus Status, string? Error = null);

/// <summary>Progress notification: <paramref name="Processed"/> of <paramref name="Total"/> files handled.</summary>
public sealed record OrganizeProgress(int Processed, int Total, OrganizeEntry Entry);

/// <summary>The structured outcome of an organize run. Carries no localized text.</summary>
public sealed class OrganizeResult
{
    public OrganizeResult(IEnumerable<OrganizeEntry> entries)
    {
        ArgumentNullException.ThrowIfNull(entries);

        Entries = entries.ToList();
    }

    public IReadOnlyList<OrganizeEntry> Entries { get; }

    public IReadOnlyList<OrganizeEntry> Moved => Filter(OrganizeStatus.Moved);

    public IReadOnlyList<OrganizeEntry> Skipped => Filter(OrganizeStatus.Skipped);

    public IReadOnlyList<OrganizeEntry> Failed => Filter(OrganizeStatus.Failed);

    public int MovedCount => Moved.Count;

    public int SkippedCount => Skipped.Count;

    public int FailedCount => Failed.Count;

    private List<OrganizeEntry> Filter(OrganizeStatus status) =>
        Entries.Where(e => e.Status == status).ToList();
}
