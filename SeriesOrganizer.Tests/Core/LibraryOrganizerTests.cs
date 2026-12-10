using SeriesOrganizer.Core.Models;
using SeriesOrganizer.Core.Organizing;
using SeriesOrganizer.Tests.TestSupport;

namespace SeriesOrganizer.Tests.Core;

public class LibraryOrganizerTests
{
    private static Episode Make(TempDirectory dir, string file, string name = "Show", short season = 1, short ep = 1)
    {
        var path = dir.Combine("src", file);
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllText(path, "x");

        return new Episode(path, name, season, ep);
    }

    [Fact]
    public void Moves_to_name_season_folder_and_creates_directories()
    {
        using var dir = new TempDirectory();
        var episode = Make(dir, "a.mkv");
        var target = dir.Combine("lib");

        var result = LibraryOrganizer.Organize(new[] { episode }, target, cancellationToken: TestContext.Current.CancellationToken);

        var expected = Path.Combine(target, "Show", "S01", "a.mkv");
        Assert.Equal(1, result.MovedCount);
        Assert.True(File.Exists(expected));
        Assert.False(File.Exists(episode.FilePath));
    }

    [Fact]
    public void Existing_target_is_skipped_and_untouched()
    {
        using var dir = new TempDirectory();
        var episode = Make(dir, "a.mkv");
        var existing = episode.GetTargetPath(dir.Combine("lib"));
        Directory.CreateDirectory(Path.GetDirectoryName(existing)!);
        File.WriteAllText(existing, "original");

        var result = LibraryOrganizer.Organize(new[] { episode }, dir.Combine("lib"), cancellationToken: TestContext.Current.CancellationToken);

        Assert.Equal(1, result.SkippedCount);
        Assert.Equal("original", File.ReadAllText(existing));
        Assert.True(File.Exists(episode.FilePath));
    }

    [Fact]
    public void Failure_is_reported_and_later_episodes_still_move()
    {
        using var dir = new TempDirectory();
        var missing = new Episode(dir.Combine("src", "gone.mkv"), "Show", 1, 1);
        var good = Make(dir, "b.mkv", ep: 2);

        var result = LibraryOrganizer.Organize(new[] { missing, good }, dir.Combine("lib"), cancellationToken: TestContext.Current.CancellationToken);

        Assert.Equal(1, result.FailedCount);
        Assert.False(string.IsNullOrEmpty(result.Failed[0].Error));
        Assert.Equal(1, result.MovedCount);
        Assert.Equal(0, result.SkippedCount);
    }

    [Fact]
    public void Cancellation_stops_after_current_file()
    {
        using var dir = new TempDirectory();
        var first = Make(dir, "a.mkv");
        var second = Make(dir, "b.mkv", ep: 2);
        using var cts = new CancellationTokenSource();
        var progress = new SyncProgress(() => cts.Cancel());

        Assert.Throws<OperationCanceledException>(() =>
            LibraryOrganizer.Organize(new[] { first, second }, dir.Combine("lib"), progress, cts.Token));

        Assert.True(File.Exists(first.GetTargetPath(dir.Combine("lib"))));
        Assert.True(File.Exists(second.FilePath));
    }

    private sealed class SyncProgress(Action onReport) : IProgress<OrganizeProgress>
    {
        public void Report(OrganizeProgress value) => onReport();
    }
}
