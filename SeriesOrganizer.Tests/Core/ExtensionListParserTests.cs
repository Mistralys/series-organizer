using SeriesOrganizer.Core.Media;
using SeriesOrganizer.Core.Storage;

namespace SeriesOrganizer.Tests.Core;

public class ExtensionListParserTests
{
    [Fact]
    public void Splits_on_all_separators_and_normalises()
    {
        var result = ExtensionListParser.Parse("EXE, .dll;bat\ncmd\t sh");

        Assert.Equal(new[] { "exe", "dll", "bat", "cmd", "sh" }, result.Extensions);
        Assert.Empty(result.Invalid);
    }

    [Fact]
    public void Drops_duplicates_keeping_input_order()
    {
        Assert.Equal(new[] { "b", "a" }, ExtensionListParser.Parse("b a .B A").Extensions);
    }

    [Theory]
    [InlineData("a/b")]
    [InlineData("abcdefghijklmnopq")]
    [InlineData("...")]
    [InlineData("a.b")]
    public void Reports_invalid_tokens_verbatim(string token)
    {
        var result = ExtensionListParser.Parse("ok " + token);

        Assert.Equal(new[] { "ok" }, result.Extensions);
        Assert.Equal(new[] { token }, result.Invalid);
    }

    [Fact]
    public void Sixteen_characters_is_valid()
    {
        Assert.Equal(new[] { "abcdefghijklmnop" }, ExtensionListParser.Parse("abcdefghijklmnop").Extensions);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("  , ;\n")]
    public void Empty_input_yields_empty_lists(string? text)
    {
        var result = ExtensionListParser.Parse(text);

        Assert.Empty(result.Extensions);
        Assert.Empty(result.Invalid);
    }

    [Fact]
    public void Format_round_trips_through_parse()
    {
        var parsed = ExtensionListParser.Parse(".EXE;dll sh").Extensions;

        var text = ExtensionListParser.Format(parsed);

        Assert.Equal("exe, dll, sh", text);
        Assert.Equal(parsed, ExtensionListParser.Parse(text).Extensions);
    }

    [Fact]
    public void Parser_and_settings_setter_agree()
    {
        var input = new[] { " .EXE ", "Dll", "exe", "", "..sh" };
        var settings = new AppSettings { CleanupProtectedExtensions = input };

        var parsed = ExtensionListParser.Parse(string.Join(" ", input));

        Assert.Equal(settings.CleanupProtectedExtensions, parsed.Extensions);
    }
}
