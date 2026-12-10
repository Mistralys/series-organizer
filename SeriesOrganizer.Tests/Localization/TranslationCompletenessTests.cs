using System.Text.RegularExpressions;
using System.Xml.Linq;
using SeriesOrganizer.App.Localization;
using SeriesOrganizer.Core.Copying;

namespace SeriesOrganizer.Tests.Localization;

/// <summary>Structural quality gates for the satellite catalogs; wording quality still needs a human.</summary>
[Collection("Localization")]
public partial class TranslationCompletenessTests
{
    /// <summary>Keys whose translation is legitimately identical to English (per language code).</summary>
    private static readonly Dictionary<string, HashSet<string>> UntranslatedAllowlist = new(StringComparer.Ordinal)
    {
        ["de"] = new(StringComparer.Ordinal)
        {
            "App_Title", "Main_Column_Name", "Main_Column_Episode", "Organize_FailedLine", "Common_Ok",
            "Series_Column_Name", "Series_Field_Name", "Cleanup_Confirm_Folder", "Copy_Result_Error", "Settings_Theme_System",
        },
        ["fr"] = new(StringComparer.Ordinal) { "App_Title", "Common_Ok" },
    };

    public static TheoryData<string> Languages() =>
        new(LanguageCatalog.Codes.Where(c => c != "en"));

    private static string LocalizationDirectory()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null && !Directory.Exists(Path.Combine(dir.FullName, "SeriesOrganizer.App")))
        {
            dir = dir.Parent;
        }

        return dir is null
            ? throw new InvalidOperationException("SeriesOrganizer.App directory not found above the test output.")
            : Path.Combine(dir.FullName, "SeriesOrganizer.App", "Localization");
    }

    private static Dictionary<string, string> Load(string? language)
    {
        var file = language is null ? "Strings.resx" : $"Strings.{language}.resx";
        return XDocument.Load(Path.Combine(LocalizationDirectory(), file)).Root!.Elements("data")
            .ToDictionary(e => (string)e.Attribute("name")!, e => (string?)e.Element("value") ?? string.Empty, StringComparer.Ordinal);
    }

    [GeneratedRegex(@"\{(\d+)(?:[,:][^}]*)?\}")]
    private static partial Regex Placeholder();

    private static string Placeholders(string value) =>
        string.Join(",", Placeholder().Matches(value).Select(m => m.Groups[1].Value).Distinct().OrderBy(x => x, StringComparer.Ordinal));

    private static int LineCount(string value) => value.Replace("\r\n", "\n").Split('\n').Length;

    [Theory]
    [MemberData(nameof(Languages))]
    public void Key_set_equals_english(string language)
    {
        var english = Load(null).Keys.ToHashSet(StringComparer.Ordinal);
        var translated = Load(language).Keys.ToHashSet(StringComparer.Ordinal);

        Assert.Empty(english.Except(translated).OrderBy(x => x, StringComparer.Ordinal));
        Assert.Empty(translated.Except(english).OrderBy(x => x, StringComparer.Ordinal));
    }

    [Theory]
    [MemberData(nameof(Languages))]
    public void Values_are_not_empty(string language)
    {
        var empty = Load(language).Where(p => string.IsNullOrWhiteSpace(p.Value)).Select(p => p.Key).ToList();
        Assert.Empty(empty);
    }

    [Theory]
    [MemberData(nameof(Languages))]
    public void Placeholder_sets_match_english(string language)
    {
        var english = Load(null);
        var differing = Load(language)
            .Where(p => english.TryGetValue(p.Key, out var en) && Placeholders(en) != Placeholders(p.Value))
            .Select(p => $"{p.Key}: expected [{Placeholders(english[p.Key])}] got [{Placeholders(p.Value)}]")
            .ToList();

        Assert.Empty(differing);
    }

    [Theory]
    [MemberData(nameof(Languages))]
    public void Plural_pairs_are_complete(string language)
    {
        var keys = Load(language).Keys.ToHashSet(StringComparer.Ordinal);
        var unpaired = keys
            .Where(k => k.EndsWith("_One", StringComparison.Ordinal) || k.EndsWith("_Other", StringComparison.Ordinal))
            .Where(k => !keys.Contains(k.EndsWith("_One", StringComparison.Ordinal) ? k[..^4] + "_Other" : k[..^6] + "_One"))
            .ToList();

        Assert.Empty(unpaired);
    }

    [Theory]
    [MemberData(nameof(Languages))]
    public void Line_counts_match_english(string language)
    {
        var english = Load(null);
        var differing = Load(language)
            .Where(p => english.TryGetValue(p.Key, out var en) && LineCount(en) != LineCount(p.Value))
            .Select(p => $"{p.Key}: expected {LineCount(english[p.Key])} lines got {LineCount(p.Value)}")
            .ToList();

        Assert.Empty(differing);
    }

    [Theory]
    [MemberData(nameof(Languages))]
    public void Values_differ_from_english_unless_allowlisted(string language)
    {
        var english = Load(null);
        var allowed = UntranslatedAllowlist[language];
        var untranslated = Load(language)
            .Where(p => english.TryGetValue(p.Key, out var en) && en == p.Value && !allowed.Contains(p.Key))
            .Select(p => p.Key)
            .ToList();

        Assert.Empty(untranslated);
    }

    [Fact]
    public void Every_copy_issue_code_has_an_english_key()
    {
        var english = Load(null);
        var missing = Enum.GetValues<CopyIssueCode>()
            .Where(c => c != CopyIssueCode.None)
            .Select(c => $"Copy_Issue_{c}")
            .Where(k => !english.ContainsKey(k))
            .ToList();

        Assert.Empty(missing);
    }

    [Fact]
    public void Every_non_english_catalog_language_has_a_satellite_resx()
    {
        var missing = LanguageCatalog.Codes
            .Where(c => c != "en")
            .Where(c => !File.Exists(Path.Combine(LocalizationDirectory(), $"Strings.{c}.resx")))
            .ToList();

        Assert.Empty(missing);
    }
}
