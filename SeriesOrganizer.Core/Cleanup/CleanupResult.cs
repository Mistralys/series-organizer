using SeriesOrganizer.Core.Models;

namespace SeriesOrganizer.Core.Cleanup;

/// <summary>A folder that could not be deleted, with the reason.</summary>
public sealed record CleanupFailure(EmptyFolder Folder, string Error);

/// <summary>The structured outcome of deleting empty folders. Carries no localized text.</summary>
public sealed class CleanupResult
{
    public CleanupResult(IEnumerable<EmptyFolder> deleted, IEnumerable<CleanupFailure> failed)
    {
        ArgumentNullException.ThrowIfNull(deleted);
        ArgumentNullException.ThrowIfNull(failed);

        Deleted = deleted.ToList();
        Failed = failed.ToList();
    }

    /// <summary>Folders that are gone, including those already removed together with their parent.</summary>
    public IReadOnlyList<EmptyFolder> Deleted { get; }

    public IReadOnlyList<CleanupFailure> Failed { get; }
}
