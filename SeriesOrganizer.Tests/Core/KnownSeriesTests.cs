using SeriesOrganizer.Core.Models;

namespace SeriesOrganizer.Tests.Core;

public class KnownSeriesTests
{
    [Fact]
    public void Aliases_fall_back_to_lowercased_name()
    {
        var series = new KnownSeries("My Show");

        Assert.Equal(new[] { "my show" }, series.Aliases);
    }

    [Fact]
    public void Aliases_fall_back_when_empty_list_given()
    {
        var series = new KnownSeries("Show", Array.Empty<string>());

        Assert.Equal(new[] { "show" }, series.Aliases);
    }

    [Fact]
    public void Configured_aliases_are_exposed_as_list()
    {
        var series = new KnownSeries("Show", new[] { "a", "b" });

        Assert.Equal(new[] { "a", "b" }, series.Aliases);
    }
}
