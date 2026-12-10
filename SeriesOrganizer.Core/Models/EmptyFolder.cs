namespace SeriesOrganizer.Core.Models;

/// <summary>
/// A folder found during cleanup that holds no media worth keeping. Deletion is performed
/// by the folder cleaner service, not by this model.
/// </summary>
public sealed class EmptyFolder
{
    private readonly List<string> protectedFiles = new();

    public EmptyFolder(string path, string rootPath)
    {
        ArgumentNullException.ThrowIfNull(path);
        ArgumentNullException.ThrowIfNull(rootPath);

        Path = path;
        RootPath = rootPath;
    }

    public string Path { get; }

    public string RootPath { get; }

    public string Name => System.IO.Path.GetFileName(Path.TrimEnd(System.IO.Path.DirectorySeparatorChar, System.IO.Path.AltDirectorySeparatorChar));

    /// <summary>
    /// The path relative to the root, or the leaf <see cref="Name"/> when the folder is not
    /// located below the root (a sibling merely sharing a name prefix is not below it).
    /// </summary>
    public string RelativePath
    {
        get
        {
            var relative = System.IO.Path.GetRelativePath(RootPath, Path);

            if (relative == "."
                || System.IO.Path.IsPathRooted(relative)
                || relative == ".."
                || relative.StartsWith(".." + System.IO.Path.DirectorySeparatorChar, StringComparison.Ordinal)
                || relative.StartsWith(".." + System.IO.Path.AltDirectorySeparatorChar, StringComparison.Ordinal))
            {
                return Name;
            }

            return relative;
        }
    }

    /// <summary>Protected files (relative paths, stable order) that prevent safe removal of the folder.</summary>
    public IReadOnlyList<string> ProtectedFiles => protectedFiles;

    public int ProtectedCount => protectedFiles.Count;

    /// <summary>Records protected files, replacing any previously recorded ones.</summary>
    public void SetProtectedFiles(IEnumerable<string> relativePaths)
    {
        ArgumentNullException.ThrowIfNull(relativePaths);

        protectedFiles.Clear();
        protectedFiles.AddRange(relativePaths);
    }
}
