using SeriesOrganizer.App.Localization;

namespace SeriesOrganizer.Tests.Localization;

public class LanguageCatalogTests
{
    [Fact]
    public void Contains_exactly_en_de_fr_with_native_names()
    {
        Assert.Equal(new[] { "en", "de", "fr" }, LanguageCatalog.Codes);
        Assert.Equal("English", LanguageCatalog.Find("en")!.NativeName);
        Assert.Equal("Deutsch", LanguageCatalog.Find("de")!.NativeName);
        Assert.Equal("Français", LanguageCatalog.Find("fr")!.NativeName);
        Assert.Equal(PluralRule.OneIsZeroOrOne, LanguageCatalog.Find("fr")!.PluralRule);
        Assert.Equal(PluralRule.OneIsExactlyOne, LanguageCatalog.Find("de")!.PluralRule);
    }

    [Theory]
    [InlineData("DE", "de")]
    [InlineData(" fr ", "fr")]
    public void Find_is_case_insensitive(string code, string expected)
    {
        Assert.Equal(expected, LanguageCatalog.Find(code)!.Code);
    }

    [Theory]
    [InlineData("xx")]
    [InlineData("")]
    [InlineData(null)]
    public void Find_returns_null_for_unknown(string? code)
    {
        Assert.Null(LanguageCatalog.Find(code));
    }

    [Theory]
    [InlineData("en", 0, "Other")]
    [InlineData("en", 1, "One")]
    [InlineData("en", 2, "Other")]
    [InlineData("de", 0, "Other")]
    [InlineData("de", 1, "One")]
    [InlineData("de", 2, "Other")]
    [InlineData("fr", 0, "One")]
    [InlineData("fr", 1, "One")]
    [InlineData("fr", 2, "Other")]
    [InlineData("xx", 0, "Other")]
    [InlineData("xx", 1, "One")]
    [InlineData("xx", 2, "Other")]
    public void PluralSuffix_follows_language_rule(string language, long count, string expected)
    {
        Assert.Equal(expected, LanguageCatalog.PluralSuffix(language, count));
    }
}
