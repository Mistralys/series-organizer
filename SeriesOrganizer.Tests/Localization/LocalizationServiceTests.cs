using System.ComponentModel;
using System.Globalization;
using System.Resources;
using SeriesOrganizer.App.Localization;
using SeriesOrganizer.Core.Storage;
using SeriesOrganizer.Tests.TestSupport;

namespace SeriesOrganizer.Tests.Localization;

[Collection("Localization")]
public class LocalizationServiceTests
{
    /// <summary>A catalog with distinct English and German values, so a language switch is observable.</summary>
    internal sealed class FakeResources : ResourceManager
    {
        private readonly Dictionary<string, (string En, string De)> entries = new()
        {
            ["Hello"] = ("Hello", "Hallo"),
            ["Items_One"] = ("{0} item", "{0} Eintrag"),
            ["Items_Other"] = ("{0} items", "{0} Eintraege"),
        };

        public override string? GetString(string name, CultureInfo? culture) =>
            entries.TryGetValue(name, out var value) ? (culture?.TwoLetterISOLanguageName == "de" ? value.De : value.En) : null;
    }

    private static LocalizationService Create(TempDirectory temp, string? setting, string os)
    {
        var paths = new AppPaths(temp.Path);
        var store = new SettingsStore(paths);
        store.Settings.Language = setting;
        return new LocalizationService(store, () => CultureInfo.GetCultureInfo(os), new FakeResources());
    }

    [Theory]
    [InlineData("de", "fr", "de")]
    [InlineData("fr", "en", "fr")]
    [InlineData(null, "de", "de")]
    [InlineData(null, "fr", "fr")]
    [InlineData(null, "ja", "en")]
    [InlineData("xx", "ja", "en")]
    [InlineData("xx", "de", "de")]
    [InlineData("", "fr", "fr")]
    [InlineData("DE", "en", "de")]
    [InlineData(null, null, "en")]
    public void Resolve_orders_setting_then_os_then_english(string? setting, string? os, string expected)
    {
        Assert.Equal(expected, LocalizationService.Resolve(setting, os));
    }

    [Fact]
    public void Constructor_applies_resolution()
    {
        using var temp = new TempDirectory();

        Assert.Equal("de", Create(temp, null, "de").Language);
        Assert.Equal("en", Create(temp, null, "ja").Language);
        Assert.Equal("fr", Create(temp, "fr", "de").Language);
    }

    [Fact]
    public void Indexer_returns_value_or_bracketed_key()
    {
        using var temp = new TempDirectory();
        var service = Create(temp, "en", "en");

        Assert.Equal("Hello", service["Hello"]);
        Assert.Equal("[Nope]", service["Nope"]);
    }

    [Fact]
    public void Format_and_plural_select_variants()
    {
        using var temp = new TempDirectory();
        var service = Create(temp, "en", "en");

        Assert.Equal("1 item", service.FormatPlural("Items", 1, 1));
        Assert.Equal("0 items", service.FormatPlural("Items", 0, 0));
        Assert.Equal("5 items", service.FormatPlural("Items", 5, 5));
        Assert.Equal("7 items", service.Format("Items_Other", 7));
    }

    [Fact]
    public void SupportedLanguages_equals_catalog_codes()
    {
        Assert.Equal(LanguageCatalog.Codes, LocalizationService.SupportedLanguages);
    }

    [Fact]
    public void French_zero_count_selects_one_key()
    {
        using var temp = new TempDirectory();
        var service = Create(temp, "fr", "fr");

        Assert.Equal("0 item", service.FormatPlural("Items", 0, 0));
        Assert.Equal("1 item", service.FormatPlural("Items", 1, 1));
        Assert.Equal("2 items", service.FormatPlural("Items", 2, 2));
    }

    [Fact]
    public void Language_change_raises_empty_name_and_indexer_name_and_persists()
    {
        using var temp = new TempDirectory();
        var service = Create(temp, "en", "en");
        var names = new List<string?>();
        service.PropertyChanged += (_, e) => names.Add(e.PropertyName);

        service.SetLanguage("de");

        Assert.Equal(new string?[] { string.Empty, LocalizationService.IndexerChangeName }, names);
        Assert.Equal("Hallo", service["Hello"]);
        Assert.Equal("de", new SettingsStore(new AppPaths(temp.Path)).Settings.Language);
    }

    [Fact]
    public void Setting_the_same_language_raises_nothing()
    {
        using var temp = new TempDirectory();
        var service = Create(temp, "en", "en");
        var raised = false;
        service.PropertyChanged += (_, _) => raised = true;

        service.SetLanguage("en");

        Assert.False(raised);
    }

    [Fact]
    public void SetLanguage_returns_true_when_saved()
    {
        using var temp = new TempDirectory();
        var service = Create(temp, "en", "en");

        Assert.True(service.SetLanguage("de"));
    }

    [Fact]
    public void SetLanguage_applies_but_returns_false_when_settings_file_is_unreadable()
    {
        using var temp = new TempDirectory();
        var paths = new AppPaths(temp.Path);
        using var locked = SettingsHarness.LockSettingsFile(paths);
        var store = new SettingsStore(paths);
        Assert.Equal(LoadIssue.Unreadable, store.LoadIssue);
        var service = new LocalizationService(store, () => CultureInfo.GetCultureInfo("en"), new FakeResources());
        var names = new List<string?>();
        service.PropertyChanged += (_, e) => names.Add(e.PropertyName);

        Assert.False(service.SetLanguage("de"));
        Assert.Equal("Hallo", service["Hello"]);
        Assert.Equal(2, names.Count);
    }

    [Fact]
    public void SetLanguage_applies_but_returns_false_when_the_write_fails()
    {
        using var temp = new TempDirectory();
        var store = new SettingsStore(SettingsHarness.CreateWithOccupiedSettingsDirectory(temp));
        var service = new LocalizationService(store, () => CultureInfo.GetCultureInfo("en"), new FakeResources());

        Assert.False(service.SetLanguage("de"));
        Assert.Equal("de", service.Language);
        Assert.Equal("Hallo", service["Hello"]);
    }

    [Fact]
    public void Real_catalog_serves_seeded_english_strings()
    {
        using var temp = new TempDirectory();
        var service = new LocalizationService(new SettingsStore(new AppPaths(temp.Path)), () => CultureInfo.GetCultureInfo("ja"));

        Assert.Equal("File", service["Menu_File"]);
        Assert.Equal("[Missing_Key]", service["Missing_Key"]);
        Assert.Equal("1 episode found in x.", service.FormatPlural("Status_EpisodesFound", 1, 1, "x"));
        Assert.Equal("2 episodes found in x.", service.FormatPlural("Status_EpisodesFound", 2, 2, "x"));
    }
}
