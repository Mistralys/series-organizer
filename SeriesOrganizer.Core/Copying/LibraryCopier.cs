namespace SeriesOrganizer.Core.Copying;

/// <summary>
/// Mirrors a folder tree into a destination with the semantics of the classic Windows mirror-copy tool (subfolders and empty folders): recursive, empty folders
/// included, up-to-date files skipped, nothing ever deleted from the destination.
/// </summary>
public static class LibraryCopier
{
    /// <summary>Destination files whose timestamp differs by at most this much count as unchanged.</summary>
    public static readonly TimeSpan TimestampTolerance = TimeSpan.FromSeconds(2);

    /// <summary>
    /// Copies <paramref name="source"/> into <paramref name="destination"/>. Rejections (see <see cref="CopyIssueCode"/>)
    /// happen before anything is written; per-file failures are collected and the run continues.
    /// Directory symlinks and junctions in the source are not followed.
    /// </summary>
    /// <exception cref="OperationCanceledException">The token was cancelled; files already copied stay in place.</exception>
    public static CopyResult Copy(
        string? source,
        string? destination,
        IProgress<CopyProgress>? progress = null,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(source))
        {
            return CopyResult.Rejected(CopyIssueCode.SourceNotSpecified);
        }

        if (string.IsNullOrWhiteSpace(destination))
        {
            return CopyResult.Rejected(CopyIssueCode.DestinationNotSpecified);
        }

        if (!Directory.Exists(source))
        {
            return CopyResult.Rejected(CopyIssueCode.SourceNotFound);
        }

        var sourceFull = Path.GetFullPath(source);
        var destinationFull = Path.GetFullPath(destination);
        if (IsSameOrInside(destinationFull, sourceFull))
        {
            return CopyResult.Rejected(CopyIssueCode.DestinationInsideSource);
        }

        var errors = new List<CopyError>();
        var directories = new List<string>();
        var files = new List<FileInfo>();
        Enumerate(sourceFull, directories, files, errors, cancellationToken);

        var bytesTotal = files.Sum(f => f.Length);
        long bytesDone = 0;
        long bytesCopied = 0;
        var copied = 0;
        var skipped = 0;
        var done = 0;

        foreach (var directory in directories)
        {
            cancellationToken.ThrowIfCancellationRequested();

            try
            {
                Directory.CreateDirectory(Path.Combine(destinationFull, Path.GetRelativePath(sourceFull, directory)));
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                errors.Add(new CopyError(directory, ex.Message));
            }
        }

        foreach (var file in files)
        {
            cancellationToken.ThrowIfCancellationRequested();

            var target = Path.Combine(destinationFull, Path.GetRelativePath(sourceFull, file.FullName));

            try
            {
                if (IsUpToDate(file, target))
                {
                    skipped++;
                }
                else
                {
                    Directory.CreateDirectory(Path.GetDirectoryName(target)!);
                    File.Copy(file.FullName, target, overwrite: true);
                    File.SetLastWriteTimeUtc(target, file.LastWriteTimeUtc);
                    copied++;
                    bytesCopied += file.Length;
                }
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                errors.Add(new CopyError(file.FullName, ex.Message));
            }

            done++;
            bytesDone += file.Length;
            progress?.Report(new CopyProgress(file.FullName, done, files.Count, bytesDone, bytesTotal));
        }

        return new CopyResult(CopyIssueCode.None, copied, skipped, bytesCopied, errors);
    }

    private static bool IsUpToDate(FileInfo source, string target)
    {
        var existing = new FileInfo(target);

        return existing.Exists
            && existing.Length == source.Length
            && (existing.LastWriteTimeUtc - source.LastWriteTimeUtc).Duration() <= TimestampTolerance;
    }

    private static void Enumerate(
        string directory,
        List<string> directories,
        List<FileInfo> files,
        List<CopyError> errors,
        CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        try
        {
            var info = new DirectoryInfo(directory);

            files.AddRange(info.EnumerateFiles().OrderBy(f => f.Name, StringComparer.Ordinal));

            foreach (var sub in info.EnumerateDirectories().OrderBy(d => d.Name, StringComparer.Ordinal))
            {
                if (sub.LinkTarget != null || sub.Attributes.HasFlag(FileAttributes.ReparsePoint))
                {
                    continue;
                }

                directories.Add(sub.FullName);
                Enumerate(sub.FullName, directories, files, errors, cancellationToken);
            }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            errors.Add(new CopyError(directory, ex.Message));
        }
    }

    private static bool IsSameOrInside(string candidate, string parent)
    {
        var comparison = OperatingSystem.IsLinux() ? StringComparison.Ordinal : StringComparison.OrdinalIgnoreCase;
        var parentWithSeparator = Path.TrimEndingDirectorySeparator(parent) + Path.DirectorySeparatorChar;
        var candidateWithSeparator = Path.TrimEndingDirectorySeparator(candidate) + Path.DirectorySeparatorChar;

        return candidateWithSeparator.StartsWith(parentWithSeparator, comparison);
    }
}
