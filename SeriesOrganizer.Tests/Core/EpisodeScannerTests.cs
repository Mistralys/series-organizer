using SeriesOrganizer.Core.Models;
using SeriesOrganizer.Core.Scanning;
using SeriesOrganizer.Tests.TestSupport;

namespace SeriesOrganizer.Tests.Core;

public class EpisodeScannerTests
{
    private const int Year = 2025;

    private static readonly KnownSeries Show = new("Show", new[] { "show" });

    private static ScanResult ScanFiles(string[] files, params KnownSeries[] series)
    {
        using var dir = new TempDirectory();
        foreach (var f in files)
        {
            var path = dir.Combine(f);
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            File.WriteAllText(path, "");
        }

        return EpisodeScanner.Scan(dir.Path, series.Length == 0 ? new[] { Show } : series, Year);
    }

    [Fact]
    public void Season_episode_token_with_trailing_part()
    {
        var ep = Assert.Single(ScanFiles(new[] { "Show.Name.S01E03.720p.mkv" }, new KnownSeries("Show Name", new[] { "show name" })).Episodes);

        Assert.Equal(1, ep.SeasonNumber);
        Assert.Equal(3, ep.EpisodeNumber);
        Assert.Equal(new[] { "720p" }, ep.TrailingParts);
    }

    [Fact]
    public void Three_digit_token_and_first_match_wins_with_all_others_trailing()
    {
        var ep = Assert.Single(ScanFiles(new[] { "Show 103.mkv", "x/dummy.txt" }).Episodes);
        Assert.Equal(1, ep.SeasonNumber);
        Assert.Equal(3, ep.EpisodeNumber);

        var two = Assert.Single(ScanFiles(new[] { "Show pre S02E05 204 post.mkv" }).Episodes);
        Assert.Equal(2, two.SeasonNumber);
        Assert.Equal(5, two.EpisodeNumber);
        Assert.Equal(new[] { "pre", "204", "post" }, two.TrailingParts);
    }

    [Fact]
    public void Years_in_range_are_dropped_including_wrapped()
    {
        foreach (var name in new[] { "Show 2019 S01E01.mkv", "Show (2019) S01E01.mkv", "Show [2019] S01E01.mkv" })
        {
            var ep = Assert.Single(ScanFiles(new[] { name }).Episodes);
            Assert.Empty(ep.TrailingParts);
            Assert.DoesNotContain("..", ep.PrettyFilename);
        }
    }

    [Fact]
    public void Digits_inside_longer_tokens_and_out_of_range_years_are_kept()
    {
        var ep = Assert.Single(ScanFiles(new[] { "Show 120190 S01E01 1990.mkv" }).Episodes);

        Assert.Equal(new[] { "120190", "1990" }, ep.TrailingParts);
    }

    [Fact]
    public void Ordinary_names_are_recognized()
    {
        var ep = Assert.Single(ScanFiles(new[] { "Show.S02E10.HDTV.x264.mkv" }).Episodes);

        Assert.Equal("Show.S02E10.hdtv.x264", ep.PrettyFilename);
    }

    [Fact]
    public void Overflowing_numbers_are_not_an_episode_and_do_not_throw()
    {
        var result = ScanFiles(new[] { "Show S99999E1.mkv" });

        Assert.Empty(result.Episodes);
        Assert.Empty(result.UnrecognizedFiles);
    }

    [Fact]
    public void Non_video_skipped_and_unmatched_video_unrecognized()
    {
        var result = ScanFiles(new[] { "Show S01E01.txt", "Other S01E01.mkv" });

        Assert.Empty(result.Episodes);
        Assert.Single(result.UnrecognizedFiles);
    }

    [Fact]
    public void Hidden_files_and_dot_directories_are_scanned()
    {
        var result = ScanFiles(new[] { ".Show S01E01.mkv", ".hidden/Show S01E02.mkv" });

        Assert.Equal(2, result.Episodes.Count);
    }

    [Fact]
    public void Unreadable_subdirectory_is_skipped()
    {
        if (OperatingSystem.IsWindows() || Environment.UserName == "root")
        {
            return;
        }

        using var dir = new TempDirectory();
        File.WriteAllText(dir.Combine("Show S01E01.mkv"), "");
        var locked = dir.Combine("locked");
        Directory.CreateDirectory(locked);
        File.WriteAllText(Path.Combine(locked, "Show S01E02.mkv"), "");
        File.SetUnixFileMode(locked, UnixFileMode.None);
        try
        {
            var result = EpisodeScanner.Scan(dir.Path, new[] { Show }, Year, TestContext.Current.CancellationToken);

            Assert.Single(result.Episodes);
            Assert.Empty(result.Issues);
        }
        finally
        {
            File.SetUnixFileMode(locked, UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute);
        }
    }

    [Fact]
    public void Missing_or_empty_root_yields_issue()
    {
        var missing = EpisodeScanner.Scan(Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N")), new[] { Show }, Year, TestContext.Current.CancellationToken);
        var empty = EpisodeScanner.Scan("", new[] { Show }, Year, TestContext.Current.CancellationToken);

        Assert.Equal(ScanIssueCode.RootFolderNotFound, Assert.Single(missing.Issues).Code);
        Assert.Equal(ScanIssueCode.RootFolderNotSpecified, Assert.Single(empty.Issues).Code);
    }

    [Fact]
    public void Cancellation_stops_the_scan()
    {
        using var dir = new TempDirectory();
        File.WriteAllText(dir.Combine("Show S01E01.mkv"), "");
        using var cts = new CancellationTokenSource();
        cts.Cancel();

        Assert.Throws<OperationCanceledException>(() => EpisodeScanner.Scan(dir.Path, new[] { Show }, Year, cts.Token));
    }
}
