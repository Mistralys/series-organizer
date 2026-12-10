using SeriesOrganizer.Core.Models;
using SeriesOrganizer.Core.Scanning;

namespace SeriesOrganizer.Tests.Core;

public class SeriesMatcherTests
{
    [Fact]
    public void Normalize_replaces_dots_and_lowercases()
    {
        Assert.Equal("the flash s01e01", SeriesMatcher.Normalize("The.Flash.S01E01"));
    }

    [Fact]
    public void Alias_does_not_match_inside_a_word()
    {
        Assert.False(SeriesMatcher.ContainsAlias("mother s01e01", "the"));
    }

    [Fact]
    public void Alias_forward_scans_past_non_boundary_occurrence()
    {
        Assert.True(SeriesMatcher.ContainsAlias("mother the s01e01", "the"));
    }

    [Theory]
    [InlineData("the s01e01")]
    [InlineData("s01e01 the")]
    [InlineData("the")]
    public void Alias_matches_at_start_and_end(string text)
    {
        Assert.True(SeriesMatcher.ContainsAlias(text, "the"));
    }

    [Fact]
    public void Strip_removes_only_boundary_aligned_occurrences()
    {
        var result = SeriesMatcher.StripAliases("the mother the s01e01", new[] { "the" });

        Assert.Equal(" mother  s01e01", result);
    }

    [Fact]
    public void First_series_then_first_alias_wins()
    {
        var a = new KnownSeries("A", new[] { "alpha" });
        var b = new KnownSeries("B", new[] { "beta", "alpha" });

        Assert.Same(a, SeriesMatcher.FindSeries(new[] { a, b }, "beta alpha"));
        Assert.Same(b, SeriesMatcher.FindSeries(new[] { b, a }, "alpha"));
    }

    [Fact]
    public void Upper_case_alias_matches_normalized_input()
    {
        var flash = new KnownSeries("Flash", new[] { "TheFlash" });

        Assert.Same(flash, SeriesMatcher.FindSeries(new[] { flash }, SeriesMatcher.Normalize("TheFlash.S01E01")));
    }

    [Fact]
    public void No_match_returns_null()
    {
        Assert.Null(SeriesMatcher.FindSeries(new[] { new KnownSeries("X") }, "something else"));
    }
}
