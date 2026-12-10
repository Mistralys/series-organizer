using SeriesOrganizer.Core.Copying;
using SeriesOrganizer.Tests.TestSupport;

namespace SeriesOrganizer.Tests.Core;

public class LibraryCopierTests
{
    private static string Write(string path, string content = "x", DateTime? time = null)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllText(path, content);
        if (time != null)
        {
            File.SetLastWriteTimeUtc(path, time.Value);
        }

        return path;
    }

    private sealed class ListProgress : IProgress<CopyProgress>
    {
        public List<CopyProgress> Items { get; } = new();

        public void Report(CopyProgress value) => Items.Add(value);
    }

    [Fact]
    public void Copies_nested_tree_and_empty_directories()
    {
        using var dir = new TempDirectory();
        Write(dir.Combine("src", "a.mkv"));
        Write(dir.Combine("src", "Show", "S01", "b.mkv"));
        Directory.CreateDirectory(dir.Combine("src", "Empty", "Deeper"));

        var result = LibraryCopier.Copy(dir.Combine("src"), dir.Combine("dst"), cancellationToken: TestContext.Current.CancellationToken);

        Assert.True(result.Succeeded);
        Assert.Equal(2, result.CopiedFiles);
        Assert.True(File.Exists(dir.Combine("dst", "a.mkv")));
        Assert.True(File.Exists(dir.Combine("dst", "Show", "S01", "b.mkv")));
        Assert.True(Directory.Exists(dir.Combine("dst", "Empty", "Deeper")));
    }

    [Fact]
    public void Equal_size_and_close_timestamp_is_skipped_otherwise_copied()
    {
        using var dir = new TempDirectory();
        var t = new DateTime(2024, 1, 1, 12, 0, 0, DateTimeKind.Utc);
        Write(dir.Combine("src", "same.mkv"), "abc", t);
        Write(dir.Combine("src", "size.mkv"), "abcd", t);
        Write(dir.Combine("src", "time.mkv"), "abc", t);
        Write(dir.Combine("dst", "same.mkv"), "XYZ", t.AddSeconds(2));
        Write(dir.Combine("dst", "size.mkv"), "abc", t);
        Write(dir.Combine("dst", "time.mkv"), "XYZ", t.AddSeconds(3));

        var result = LibraryCopier.Copy(dir.Combine("src"), dir.Combine("dst"), cancellationToken: TestContext.Current.CancellationToken);

        Assert.Equal(1, result.SkippedFiles);
        Assert.Equal(2, result.CopiedFiles);
        Assert.Equal("XYZ", File.ReadAllText(dir.Combine("dst", "same.mkv")));
        Assert.Equal("abcd", File.ReadAllText(dir.Combine("dst", "size.mkv")));
        Assert.Equal("abc", File.ReadAllText(dir.Combine("dst", "time.mkv")));
    }

    [Fact]
    public void Extra_destination_files_are_never_deleted()
    {
        using var dir = new TempDirectory();
        Write(dir.Combine("src", "a.mkv"));
        Write(dir.Combine("dst", "extra.mkv"));
        Write(dir.Combine("dst", "old", "extra2.mkv"));

        LibraryCopier.Copy(dir.Combine("src"), dir.Combine("dst"), cancellationToken: TestContext.Current.CancellationToken);

        Assert.True(File.Exists(dir.Combine("dst", "extra.mkv")));
        Assert.True(File.Exists(dir.Combine("dst", "old", "extra2.mkv")));
    }

    [Fact]
    public void Progress_reports_current_file_and_totals()
    {
        using var dir = new TempDirectory();
        var a = Write(dir.Combine("src", "a.mkv"), "12");
        var b = Write(dir.Combine("src", "b.mkv"), "345");
        var progress = new ListProgress();

        LibraryCopier.Copy(dir.Combine("src"), dir.Combine("dst"), progress, TestContext.Current.CancellationToken);

        Assert.Equal(2, progress.Items.Count);
        Assert.Equal(new CopyProgress(a, 1, 2, 2, 5), progress.Items[0]);
        Assert.Equal(new CopyProgress(b, 2, 2, 5, 5), progress.Items[1]);
    }

    [Fact]
    public void Per_file_error_is_collected_and_copy_continues()
    {
        using var dir = new TempDirectory();
        Write(dir.Combine("src", "a.mkv"));
        Write(dir.Combine("src", "b.mkv"));
        Directory.CreateDirectory(dir.Combine("dst", "a.mkv")); // a directory squats on the first target

        var result = LibraryCopier.Copy(dir.Combine("src"), dir.Combine("dst"), cancellationToken: TestContext.Current.CancellationToken);

        Assert.False(result.Succeeded);
        Assert.Equal(dir.Combine("src", "a.mkv"), Assert.Single(result.Errors).Path);
        Assert.Equal(1, result.CopiedFiles);
        Assert.True(File.Exists(dir.Combine("dst", "b.mkv")));
    }

    [Fact]
    public void Cancellation_stops_between_files()
    {
        using var dir = new TempDirectory();
        Write(dir.Combine("src", "a.mkv"));
        Write(dir.Combine("src", "b.mkv"));
        using var cts = new CancellationTokenSource();
        var progress = new CancelOnReport(cts);

        Assert.Throws<OperationCanceledException>(() =>
            LibraryCopier.Copy(dir.Combine("src"), dir.Combine("dst"), progress, cts.Token));

        Assert.True(File.Exists(dir.Combine("dst", "a.mkv")));
        Assert.False(File.Exists(dir.Combine("dst", "b.mkv")));
    }

    private sealed class CancelOnReport(CancellationTokenSource cts) : IProgress<CopyProgress>
    {
        public void Report(CopyProgress value) => cts.Cancel();
    }

    [Fact]
    public void Missing_source_and_unspecified_paths_are_rejected()
    {
        using var dir = new TempDirectory();

        Assert.Equal(CopyIssueCode.SourceNotFound, LibraryCopier.Copy(dir.Combine("nope"), dir.Combine("dst"), cancellationToken: TestContext.Current.CancellationToken).Issue);
        Assert.Equal(CopyIssueCode.SourceNotSpecified, LibraryCopier.Copy(null, dir.Combine("dst"), cancellationToken: TestContext.Current.CancellationToken).Issue);
        Assert.Equal(CopyIssueCode.DestinationNotSpecified, LibraryCopier.Copy(dir.Path, " ", cancellationToken: TestContext.Current.CancellationToken).Issue);
        Assert.False(Directory.Exists(dir.Combine("dst")));
    }

    [Theory]
    [InlineData("")]
    [InlineData("inner")]
    [InlineData("inner/deeper")]
    public void Destination_equal_to_or_inside_source_is_rejected_before_writing(string relative)
    {
        using var dir = new TempDirectory();
        Write(dir.Combine("src", "a.mkv"));
        var destination = relative.Length == 0 ? dir.Combine("src") : dir.Combine("src", relative);

        var result = LibraryCopier.Copy(dir.Combine("src"), destination + Path.DirectorySeparatorChar, cancellationToken: TestContext.Current.CancellationToken);

        Assert.Equal(CopyIssueCode.DestinationInsideSource, result.Issue);
        Assert.False(result.Succeeded);
        Assert.False(Directory.Exists(dir.Combine("src", "inner")));
    }

    [Fact]
    public void Sibling_sharing_a_name_prefix_is_not_inside_the_source()
    {
        using var dir = new TempDirectory();
        Write(dir.Combine("src", "a.mkv"));

        var result = LibraryCopier.Copy(dir.Combine("src"), dir.Combine("src-backup"), cancellationToken: TestContext.Current.CancellationToken);

        Assert.True(result.Succeeded);
        Assert.True(File.Exists(dir.Combine("src-backup", "a.mkv")));
    }
}
