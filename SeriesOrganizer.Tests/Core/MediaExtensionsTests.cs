using SeriesOrganizer.Core.Media;

namespace SeriesOrganizer.Tests.Core;

public class MediaExtensionsTests
{
    [Fact]
    public void Video_list_is_exact()
    {
        Assert.Equal(new[] { "mkv", "avi", "mpg", "mp4", "wmv", "mpeg", "divx" }, MediaExtensions.VideoExtensions);
    }

    [Fact]
    public void Preserved_list_is_exact()
    {
        Assert.Equal(new[] { "iso", "zip", "rar", "7z", "msi" }, MediaExtensions.PreservedExtensions);
    }

    [Theory]
    [InlineData(".MKV", true)]
    [InlineData("mkv", true)]
    [InlineData(".Mp4", true)]
    [InlineData(".txt", false)]
    [InlineData("", false)]
    [InlineData(null, false)]
    public void IsVideo_is_case_insensitive(string? ext, bool expected)
    {
        Assert.Equal(expected, MediaExtensions.IsVideo(ext));
    }

    [Theory]
    [InlineData(".ISO", true)]
    [InlineData("7z", true)]
    [InlineData(".mkv", false)]
    public void IsPreserved_is_case_insensitive(string ext, bool expected)
    {
        Assert.Equal(expected, MediaExtensions.IsPreserved(ext));
    }

    [Fact]
    public void IsKeep_is_union_of_video_and_preserved()
    {
        foreach (var ext in MediaExtensions.VideoExtensions.Concat(MediaExtensions.PreservedExtensions))
        {
            Assert.True(MediaExtensions.IsKeep("." + ext.ToUpperInvariant()), ext);
        }

        Assert.False(MediaExtensions.IsKeep(".txt"));
        Assert.False(MediaExtensions.IsKeep(".exe"));
    }

    [Fact]
    public void Default_protected_list_is_exact()
    {
        Assert.Equal(
            new[] { "exe", "dll", "bat", "cmd", "com", "ps1", "sh", "jar", "appimage", "dmg", "pkg", "deb", "rpm", "apk" },
            MediaExtensions.DefaultProtectedExtensions);
    }

    [Fact]
    public void IsProtected_matches_default_set_case_insensitively()
    {
        foreach (var ext in MediaExtensions.DefaultProtectedExtensions)
        {
            Assert.True(MediaExtensions.IsProtected("." + ext.ToUpperInvariant(), MediaExtensions.DefaultProtectedExtensions), ext);
        }

        Assert.False(MediaExtensions.IsProtected(".txt", MediaExtensions.DefaultProtectedExtensions));
    }

    [Fact]
    public void IsProtected_is_false_for_everything_with_empty_set()
    {
        foreach (var ext in MediaExtensions.DefaultProtectedExtensions)
        {
            Assert.False(MediaExtensions.IsProtected("." + ext, Array.Empty<string>()), ext);
        }
    }

    [Theory]
    [InlineData("  mkv  ", "mkv")]
    [InlineData("..MKV", "mkv")]
    [InlineData(" .Exe ", "exe")]
    [InlineData("", "")]
    [InlineData(null, "")]
    public void NormalizeExtension_trims_strips_dots_and_lowercases(string? input, string expected)
    {
        Assert.Equal(expected, MediaExtensions.NormalizeExtension(input));
    }
}
