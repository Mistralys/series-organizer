using SeriesOrganizer.Core.Cleanup;
using SeriesOrganizer.Core.Media;
using SeriesOrganizer.Core.Models;
using SeriesOrganizer.Tests.TestSupport;

namespace SeriesOrganizer.Tests.Core;

public class FolderCleanerTests
{
    private static readonly string[] Protected = { "exe", "sh" };

    private static void Touch(TempDirectory dir, params string[] segments)
    {
        var path = dir.Combine(segments);
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllText(path, "");
    }

    private static List<string> Names(IEnumerable<EmptyFolder> folders, TempDirectory dir) =>
        folders.Select(f => Path.GetRelativePath(dir.Path, f.Path)).ToList();

    [Fact]
    public void Lists_folder_with_only_non_keep_files_and_never_the_root()
    {
        using var dir = new TempDirectory();
        Touch(dir, "A", "notes.txt");
        Touch(dir, "A", "x.nfo");
        Touch(dir, "A", "x.srt");

        var found = FolderCleaner.FindEmptyFolders(dir.Path, Protected, TestContext.Current.CancellationToken);

        Assert.Equal(new[] { "A" }, Names(found, dir));
    }

    [Fact]
    public void Video_or_iso_at_depth_keeps_folder_and_ancestors_and_children_precede_parents()
    {
        using var dir = new TempDirectory();
        Touch(dir, "Keep", "b", "c", "movie.mkv");
        Touch(dir, "Iso", "b", "c", "disc.ISO");
        Touch(dir, "Empty", "b", "c", "n.txt");

        var found = Names(FolderCleaner.FindEmptyFolders(dir.Path, Protected, TestContext.Current.CancellationToken), dir);

        Assert.DoesNotContain(found, n => n.StartsWith("Keep") || n.StartsWith("Iso"));
        var e = Path.Combine("Empty");
        var eb = Path.Combine("Empty", "b");
        var ebc = Path.Combine("Empty", "b", "c");
        Assert.Equal(new[] { ebc, eb, e }, found);
    }

    [Fact]
    public void Identically_named_folders_in_different_branches()
    {
        using var dir = new TempDirectory();
        Touch(dir, "X", "Sub", "a.txt");
        Touch(dir, "Y", "Sub", "b.mkv");

        var found = Names(FolderCleaner.FindEmptyFolders(dir.Path, Protected, TestContext.Current.CancellationToken), dir);

        Assert.Equal(new[] { Path.Combine("X", "Sub"), "X" }, found);
    }

    [Fact]
    public void Directory_symlink_is_not_followed()
    {
        using var dir = new TempDirectory();
        Touch(dir, "outside", "movie.mkv");
        Directory.CreateDirectory(dir.Combine("lib", "Empty"));
        try
        {
            Directory.CreateSymbolicLink(dir.Combine("lib", "link"), dir.Combine("outside"));
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or PlatformNotSupportedException)
        {
            return;
        }

        var found = FolderCleaner.FindEmptyFolders(dir.Combine("lib"), Protected, TestContext.Current.CancellationToken);

        Assert.Equal(new[] { dir.Combine("lib", "Empty") }, found.Select(f => f.Path));
    }

    [Fact]
    public void Protected_file_flags_folder_and_ancestors_with_relative_paths()
    {
        using var dir = new TempDirectory();
        Touch(dir, "tool", "SETUP.EXE");
        Touch(dir, "tool", "sub", "run.sh");
        Touch(dir, "plain", "a.txt");

        var found = FolderCleaner.FindEmptyFolders(dir.Path, Protected, TestContext.Current.CancellationToken);

        var tool = found.Single(f => f.Name == "tool");
        Assert.Equal(2, tool.ProtectedCount);
        Assert.Equal(new[] { "SETUP.EXE", Path.Combine("sub", "run.sh") }, tool.ProtectedFiles);
        Assert.Equal(1, found.Single(f => f.Name == "sub").ProtectedCount);
        Assert.Equal(0, found.Single(f => f.Name == "plain").ProtectedCount);
    }

    [Fact]
    public void App_bundle_directory_flags_parents()
    {
        using var dir = new TempDirectory();
        Directory.CreateDirectory(dir.Combine("Apps", "Foo.app", "Contents"));
        Touch(dir, "Apps", "Foo.app", "Contents", "readme.txt");

        var found = FolderCleaner.FindEmptyFolders(dir.Path, Array.Empty<string>(), TestContext.Current.CancellationToken);

        var apps = Assert.Single(found);
        Assert.Equal("Apps", apps.Name);
        Assert.Equal(new[] { "Foo.app" }, apps.ProtectedFiles);
    }

    [Fact]
    public void Empty_protected_set_flags_nothing()
    {
        using var dir = new TempDirectory();
        Touch(dir, "tool", "setup.exe");

        var found = FolderCleaner.FindEmptyFolders(dir.Path, Array.Empty<string>(), TestContext.Current.CancellationToken);

        Assert.Equal(0, Assert.Single(found).ProtectedCount);
    }

    [Fact]
    public void Default_protected_set_is_accepted()
    {
        using var dir = new TempDirectory();
        Touch(dir, "tool", "setup.exe");

        var found = FolderCleaner.FindEmptyFolders(dir.Path, MediaExtensions.DefaultProtectedExtensions, TestContext.Current.CancellationToken);

        Assert.Equal(1, Assert.Single(found).ProtectedCount);
    }

    [Fact]
    public void Cancellation_throws()
    {
        using var dir = new TempDirectory();
        Touch(dir, "A", "a.txt");
        using var cts = new CancellationTokenSource();
        cts.Cancel();

        Assert.Throws<OperationCanceledException>(() => FolderCleaner.FindEmptyFolders(dir.Path, Protected, cts.Token));
    }

    [Fact]
    public void Delete_handles_parent_and_listed_child_in_either_order()
    {
        using var dir = new TempDirectory();
        Touch(dir, "P", "C", "a.txt");
        var found = FolderCleaner.FindEmptyFolders(dir.Path, Protected, TestContext.Current.CancellationToken);

        var result = FolderCleaner.Delete(found.Reverse());

        Assert.Equal(2, result.Deleted.Count);
        Assert.Empty(result.Failed);
        Assert.False(Directory.Exists(dir.Combine("P")));
    }

    [Fact]
    public void Delete_reports_failures_without_stopping()
    {
        if (OperatingSystem.IsWindows() || Environment.UserName == "root")
        {
            return; // Needs a permission denial that cannot be produced portably.
        }

        using var dir = new TempDirectory();
        Touch(dir, "Locked", "Inner", "a.txt");
        Touch(dir, "Free", "a.txt");
        var locked = new EmptyFolder(dir.Combine("Locked", "Inner"), dir.Path);
        var free = new EmptyFolder(dir.Combine("Free"), dir.Path);
        var original = File.GetUnixFileMode(dir.Combine("Locked"));
        File.SetUnixFileMode(dir.Combine("Locked"), UnixFileMode.UserRead | UnixFileMode.UserExecute);

        try
        {
            var result = FolderCleaner.Delete(new[] { locked, free });

            Assert.Equal(new[] { free }, result.Deleted);
            Assert.Equal(locked, Assert.Single(result.Failed).Folder);
        }
        finally
        {
            File.SetUnixFileMode(dir.Combine("Locked"), original);
        }
    }
}
