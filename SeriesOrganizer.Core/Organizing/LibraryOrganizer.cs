using SeriesOrganizer.Core.Models;

namespace SeriesOrganizer.Core.Organizing;

/// <summary>Moves recognised episodes into the <c>Target/Name/Sxx/File</c> library layout.</summary>
public static class LibraryOrganizer
{
    /// <summary>
    /// Moves each episode below <paramref name="targetFolder"/>. Existing targets are never overwritten
    /// (reported as skipped); a failing file is reported as failed and the run continues.
    /// Cancellation is honoured between files, so the current file always completes.
    /// </summary>
    /// <exception cref="OperationCanceledException">The token was cancelled; moves already made stay in place.</exception>
    public static OrganizeResult Organize(
        IEnumerable<Episode> episodes,
        string targetFolder,
        IProgress<OrganizeProgress>? progress = null,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(episodes);
        ArgumentException.ThrowIfNullOrWhiteSpace(targetFolder);

        var list = episodes.ToList();
        var entries = new List<OrganizeEntry>(list.Count);

        foreach (var episode in list)
        {
            cancellationToken.ThrowIfCancellationRequested();

            var entry = MoveEpisode(episode, targetFolder);
            entries.Add(entry);
            progress?.Report(new OrganizeProgress(entries.Count, list.Count, entry));
        }

        return new OrganizeResult(entries);
    }

    private static OrganizeEntry MoveEpisode(Episode episode, string targetFolder)
    {
        var target = episode.GetTargetPath(targetFolder);

        try
        {
            if (File.Exists(target))
            {
                return new OrganizeEntry(episode.FilePath, target, OrganizeStatus.Skipped);
            }

            Directory.CreateDirectory(Path.GetDirectoryName(target)!);
            File.Move(episode.FilePath, target);

            return new OrganizeEntry(episode.FilePath, target, OrganizeStatus.Moved);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or NotSupportedException or ArgumentException)
        {
            return new OrganizeEntry(episode.FilePath, target, OrganizeStatus.Failed, ex.Message);
        }
    }
}
