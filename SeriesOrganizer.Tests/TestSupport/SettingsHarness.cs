using SeriesOrganizer.Core.Storage;

namespace SeriesOrganizer.Tests.TestSupport;

/// <summary>Builds <see cref="AppPaths"/> that provoke real settings I/O problems without a test seam.</summary>
internal static class SettingsHarness
{
    /// <summary>
    /// Paths whose configuration directory is occupied by a regular file: loading sees a missing settings file,
    /// while saving throws an <see cref="IOException"/>.
    /// </summary>
    public static AppPaths CreateWithOccupiedSettingsDirectory(TempDirectory temp)
    {
        var paths = new AppPaths(temp.Path);
        File.WriteAllText(paths.ConfigDirectory, "not a directory");

        return paths;
    }

    /// <summary>
    /// Writes a settings file and keeps it exclusively locked until the returned handle is disposed, so a
    /// <see cref="SettingsStore"/> created meanwhile finds it unreadable and disables saving.
    /// </summary>
    public static FileStream LockSettingsFile(AppPaths paths)
    {
        Directory.CreateDirectory(paths.ConfigDirectory);

        return new FileStream(paths.SettingsFile, FileMode.Create, FileAccess.ReadWrite, FileShare.None);
    }
}
