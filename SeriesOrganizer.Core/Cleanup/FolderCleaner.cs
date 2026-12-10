using SeriesOrganizer.Core.Media;
using SeriesOrganizer.Core.Models;

namespace SeriesOrganizer.Core.Cleanup;

/// <summary>Finds and deletes folders that hold no video or preserved files.</summary>
public static class FolderCleaner
{
    private const string BundleSuffix = ".app";

    private static readonly EnumerationOptions Options = new()
    {
        IgnoreInaccessible = true,
        AttributesToSkip = 0
    };

    /// <summary>
    /// Lists, in a single bottom-up pass, every subfolder of <paramref name="root"/> below which no video
    /// or preserved file exists at any depth. Children precede their parents; the root is never listed.
    /// Directory symlinks and junctions are neither followed nor listed. Each listed folder records the
    /// protected files below it (extension in <paramref name="protectedExtensions"/>, or a directory named
    /// <c>*.app</c>) as paths relative to that folder, in ordinal order.
    /// </summary>
    /// <exception cref="OperationCanceledException">The token was cancelled.</exception>
    public static IReadOnlyList<EmptyFolder> FindEmptyFolders(
        string root,
        IEnumerable<string> protectedExtensions,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(root);
        ArgumentNullException.ThrowIfNull(protectedExtensions);

        var result = new List<EmptyFolder>();
        if (!Directory.Exists(root))
        {
            return result;
        }

        var protectedSet = new HashSet<string>(
            protectedExtensions.Select(e => e.TrimStart('.')).Where(e => e.Length > 0),
            StringComparer.OrdinalIgnoreCase);

        Visit(root, root, protectedSet, result, cancellationToken, isRoot: true);

        return result;
    }

    /// <summary>
    /// Recursively deletes the given folders. A folder already removed with its parent counts as deleted;
    /// other failures are collected and do not stop the run.
    /// </summary>
    public static CleanupResult Delete(IEnumerable<EmptyFolder> folders)
    {
        ArgumentNullException.ThrowIfNull(folders);

        var deleted = new List<EmptyFolder>();
        var failed = new List<CleanupFailure>();

        foreach (var folder in folders)
        {
            try
            {
                if (Directory.Exists(folder.Path))
                {
                    Directory.Delete(folder.Path, recursive: true);
                }

                deleted.Add(folder);
            }
            catch (DirectoryNotFoundException)
            {
                deleted.Add(folder);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                failed.Add(new CleanupFailure(folder, ex.Message));
            }
        }

        return new CleanupResult(deleted, failed);
    }

    /// <summary>Returns whether a keep file exists at or below the folder; appends protected files to the list.</summary>
    private static bool Visit(
        string folder,
        string root,
        HashSet<string> protectedSet,
        List<EmptyFolder> result,
        CancellationToken cancellationToken,
        bool isRoot,
        List<string>? protectedFiles = null)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var hasKeep = false;
        var ownProtected = new List<string>();

        // An unreadable folder may hide content, so it is treated as non-empty (never offered for deletion).
        var files = SafeEnumerate(() => Directory.EnumerateFiles(folder, "*", Options));
        var directories = SafeEnumerate(() => Directory.EnumerateDirectories(folder, "*", Options));
        if (files == null || directories == null)
        {
            hasKeep = true;
        }

        foreach (var file in files ?? new List<string>())
        {
            var extension = Path.GetExtension(file);

            if (MediaExtensions.IsKeep(extension))
            {
                hasKeep = true;
            }

            if (protectedSet.Contains(extension.TrimStart('.')))
            {
                ownProtected.Add(Path.GetFileName(file));
            }
        }

        foreach (var sub in directories ?? new List<string>())
        {
            cancellationToken.ThrowIfCancellationRequested();

            if (IsLink(sub))
            {
                continue;
            }

            var name = Path.GetFileName(sub);
            if (name.EndsWith(BundleSuffix, StringComparison.OrdinalIgnoreCase))
            {
                ownProtected.Add(name);
                continue;
            }

            var childProtected = new List<string>();
            if (Visit(sub, root, protectedSet, result, cancellationToken, isRoot: false, childProtected))
            {
                hasKeep = true;
            }

            ownProtected.AddRange(childProtected.Select(p => Path.Combine(name, p)));
        }

        ownProtected.Sort(StringComparer.Ordinal);
        protectedFiles?.AddRange(ownProtected);

        if (!isRoot && !hasKeep)
        {
            var entry = new EmptyFolder(folder, root);
            entry.SetProtectedFiles(ownProtected);
            result.Add(entry);
        }

        return hasKeep;
    }

    private static bool IsLink(string directory)
    {
        try
        {
            var info = new DirectoryInfo(directory);

            return info.LinkTarget != null || info.Attributes.HasFlag(FileAttributes.ReparsePoint);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return true;
        }
    }

    private static List<string>? SafeEnumerate(Func<IEnumerable<string>> source)
    {
        try
        {
            return source().ToList();
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return null;
        }
    }
}
