using SeriesOrganizer.Core.Models;

namespace SeriesOrganizer.Tests.Core;

public class EpisodeTests
{
    [Fact]
    public void GetTargetPath_uses_platform_combine_without_backslashes_on_unix()
    {
        var episode = new Episode(Path.Combine("src", "my.show.s01e02.mkv"), "My.Show", 1, 2);
        var target = Path.Combine("lib", "tv");

        var result = episode.GetTargetPath(target);

        Assert.Equal(Path.Combine(target, "My.Show", "S01", "my.show.s01e02.mkv"), result);
        if (!OperatingSystem.IsWindows())
        {
            Assert.DoesNotContain('\\', result);
        }
    }

    [Fact]
    public void Season_and_episode_strings_are_zero_padded()
    {
        var episode = new Episode("a.mkv", "Show", 3, 7);

        Assert.Equal("S03", episode.SeasonString);
        Assert.Equal("E07", episode.EpisodeString);
    }

    [Fact]
    public void Season_and_episode_strings_keep_two_digit_numbers()
    {
        var episode = new Episode("a.mkv", "Show", 12, 134);

        Assert.Equal("S12", episode.SeasonString);
        Assert.Equal("E134", episode.EpisodeString);
    }

    [Fact]
    public void PrettyFilename_dot_joins_name_marker_and_trailing_parts()
    {
        var episode = new Episode("a.mkv", "Some Show", 1, 2, new[] { "720p", "x264" });

        Assert.Equal("Some.Show.S01E02.720p.x264", episode.PrettyFilename);
    }

    [Fact]
    public void PrettyFilename_without_trailing_parts()
    {
        var episode = new Episode("a.mkv", "Show", 1, 2);

        Assert.Equal("Show.S01E02", episode.PrettyFilename);
    }

    [Fact]
    public void File_names_are_derived_from_source_path()
    {
        var episode = new Episode(Path.Combine("dir", "x.y.mkv"), "Show", 1, 1);

        Assert.Equal("x.y.mkv", episode.File);
        Assert.Equal("x.y", episode.FileName);
    }
}
