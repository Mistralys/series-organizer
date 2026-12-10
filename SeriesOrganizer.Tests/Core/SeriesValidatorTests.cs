using SeriesOrganizer.Core.Models;
using SeriesOrganizer.Core.Storage;

namespace SeriesOrganizer.Tests.Core;

public class SeriesValidatorTests
{
    private static readonly KnownSeries[] Existing =
    {
        new("Breaking Bad", new[] { "bb", "breaking" }),
        new("Lost")
    };

    private static SeriesValidationCode Code(string? name, string? alias = null) =>
        SeriesValidator.Validate(name, alias, Existing).Code;

    [Fact]
    public void Valid_entry_is_ok()
    {
        Assert.Equal(SeriesValidationCode.Ok, Code("Fringe"));
        Assert.True(SeriesValidator.Validate("Fringe", "fr", Existing).IsValid);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Empty_name_is_rejected(string? name) =>
        Assert.Equal(SeriesValidationCode.EmptyName, Code(name));

    [Theory]
    [InlineData("a\\b")]
    [InlineData("a/b")]
    [InlineData("a:b")]
    [InlineData("a*b")]
    [InlineData("a?b")]
    [InlineData("a\"b")]
    [InlineData("a<b")]
    [InlineData("a>b")]
    [InlineData("a|b")]
    [InlineData("a\tb")]
    [InlineData("a\u0001b")]
    [InlineData(".")]
    [InlineData("..")]
    [InlineData("Show.")]
    [InlineData("Show ")]
    public void Invalid_names_are_rejected(string name) =>
        Assert.Equal(SeriesValidationCode.InvalidName, Code(name));

    [Fact]
    public void Duplicate_name_is_case_insensitive()
    {
        var result = SeriesValidator.Validate("LOST", null, Existing);

        Assert.Equal(SeriesValidationCode.DuplicateName, result.Code);
        Assert.Same(Existing[1], result.ConflictingSeries);
    }

    [Fact]
    public void Explicit_alias_conflicts_with_any_alias_of_any_series()
    {
        var result = SeriesValidator.Validate("Other", "BREAKING", Existing);

        Assert.Equal(SeriesValidationCode.AliasConflict, result.Code);
        Assert.Same(Existing[0], result.ConflictingSeries);
        Assert.Equal("BREAKING", result.ConflictingAlias);
    }

    [Fact]
    public void Effective_alias_falls_back_to_lowercased_name()
    {
        var result = SeriesValidator.Validate("BB", null, Existing);

        Assert.Equal(SeriesValidationCode.AliasConflict, result.Code);
        Assert.Equal("bb", result.ConflictingAlias);
        Assert.Same(Existing[0], result.ConflictingSeries);
    }

    [Fact]
    public void Existing_series_without_alias_conflicts_through_its_fallback()
    {
        Assert.Equal(SeriesValidationCode.AliasConflict, Code("Other", "lost"));
    }
}
