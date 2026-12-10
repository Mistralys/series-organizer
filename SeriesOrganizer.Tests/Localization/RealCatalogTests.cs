using System.Globalization;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using SeriesOrganizer.App.Localization;
using SeriesOrganizer.App.ViewModels;
using SeriesOrganizer.App.Views;
using SeriesOrganizer.Core.Storage;
using SeriesOrganizer.Tests.TestSupport;

namespace SeriesOrganizer.Tests.Localization;

/// <summary>Tests against the real German and French catalogs (satellite resources), with the language pinned.</summary>
[Collection("Localization")]
public class RealCatalogTests
{
    private static LocalizationService Create(TempDirectory temp, string language)
    {
        var store = new SettingsStore(new AppPaths(temp.Path));
        store.Settings.Language = language;

        return new LocalizationService(store, () => CultureInfo.GetCultureInfo("en"));
    }

    [Theory]
    [InlineData("en", "File", "Settings...", "Close")]
    [InlineData("de", "Datei", "Einstellungen...", "Schließen")]
    [InlineData("fr", "Fichier", "Paramètres...", "Fermer")]
    public void Real_catalog_serves_translated_menu_and_button_texts(string language, string file, string settings, string close)
    {
        using var temp = new TempDirectory();
        var service = Create(temp, language);

        Assert.Equal(file, service["Menu_File"]);
        Assert.Equal(settings, service["Menu_File_Settings"]);
        Assert.Equal(close, service["Settings_Close"]);
    }

    [Fact]
    public void Plurals_follow_each_language_rule()
    {
        using var temp = new TempDirectory();

        var de = Create(temp, "de");
        Assert.Equal("0 Episoden in x gefunden.", de.FormatPlural("Status_EpisodesFound", 0, 0, "x"));
        Assert.Equal("1 Episode in x gefunden.", de.FormatPlural("Status_EpisodesFound", 1, 1, "x"));

        var fr = Create(temp, "fr");
        Assert.Equal("0 épisode trouvé dans x.", fr.FormatPlural("Status_EpisodesFound", 0, 0, "x"));
        Assert.Equal("1 épisode trouvé dans x.", fr.FormatPlural("Status_EpisodesFound", 1, 1, "x"));
        Assert.Equal("2 épisodes trouvés dans x.", fr.FormatPlural("Status_EpisodesFound", 2, 2, "x"));
    }

    [Theory]
    [InlineData("en")]
    [InlineData("de")]
    [InlineData("fr")]
    public void Missing_key_renders_bracketed_in_every_language(string language)
    {
        using var temp = new TempDirectory();

        Assert.Equal("[No_Such_Key]", Create(temp, language)["No_Such_Key"]);
    }

    [AvaloniaFact]
    public void Settings_window_selector_labels_follow_a_switch_to_french_and_back()
    {
        using var temp = new TempDirectory();
        var store = new SettingsStore(new AppPaths(temp.Path));
        store.Settings.Language = "en";
        var localization = new LocalizationService(store, () => CultureInfo.GetCultureInfo("en"));
        var viewModel = new SettingsViewModel(store, localization, new FakeMessageService(), _ => true);
        LocalizationService.Current = localization;
        var window = new SettingsWindow { DataContext = viewModel };
        window.Show();
        Avalonia.Threading.Dispatcher.UIThread.RunJobs();

        Assert.Equal("Automatic (system language)", viewModel.Languages[0].Label);
        Assert.Equal(new[] { "Dark", "Light", "System" }, viewModel.Themes.Select(t => t.Label));
        Assert.Equal("Close", window.FindControl<Button>("CloseButton")!.Content);

        localization.SetLanguage("fr");
        Avalonia.Threading.Dispatcher.UIThread.RunJobs();

        Assert.Equal("Automatique (langue du système)", viewModel.Languages[0].Label);
        Assert.Equal(new[] { "Sombre", "Clair", "Système" }, viewModel.Themes.Select(t => t.Label));
        Assert.Equal("Paramètres", window.Title);
        Assert.Equal("Fermer", window.FindControl<Button>("CloseButton")!.Content);

        localization.SetLanguage("en");
        Avalonia.Threading.Dispatcher.UIThread.RunJobs();

        Assert.Equal("Automatic (system language)", viewModel.Languages[0].Label);
        Assert.Equal(new[] { "Dark", "Light", "System" }, viewModel.Themes.Select(t => t.Label));
        Assert.Equal("Settings", window.Title);
    }

    [AvaloniaFact]
    public void Main_menu_headers_follow_a_switch_to_french_and_back()
    {
        using var temp = new TempDirectory();
        var harness = new MainHarness(temp, resources: RealCatalog.Create());
        var window = harness.CreateWindow();
        window.Show();
        var menu = NativeMenu.GetMenu(window)!;

        static IEnumerable<string?> Headers(NativeMenu m) =>
            m.Items.OfType<NativeMenuItem>()
                .SelectMany(top => new[] { top.Header }.Concat(top.Menu!.Items.OfType<NativeMenuItem>().Select(i => i.Header)));

        Assert.Equal(new[] { "File", "Settings...", "Exit", "Setup", "Add to Application Menu", "Remove from Application Menu", "Series", "Manage Series" }, Headers(menu));

        harness.Localization.SetLanguage("fr");

        Assert.Equal(new[] { "Fichier", "Paramètres...", "Quitter", "Configuration", "Ajouter au menu des applications", "Retirer du menu des applications", "Séries", "Gérer les séries" }, Headers(menu));

        harness.Localization.SetLanguage("en");

        Assert.Equal(new[] { "File", "Settings...", "Exit", "Setup", "Add to Application Menu", "Remove from Application Menu", "Series", "Manage Series" }, Headers(menu));
    }

    [AvaloniaFact]
    public void Series_window_including_datagrid_headers_follows_a_switch_to_french_and_back()
    {
        using var temp = new TempDirectory();
        var harness = new SeriesHarness(temp);
        var window = harness.CreateWindow();
        window.Show();
        Avalonia.Threading.Dispatcher.UIThread.RunJobs();
        var grid = window.FindControl<DataGrid>("SeriesGrid")!;

        Assert.Equal("Series", window.Title);
        Assert.Equal(new[] { "Name", "Aliases" }, grid.Columns.Select(c => (string)c.Header!));

        harness.Localization.SetLanguage("fr");
        Avalonia.Threading.Dispatcher.UIThread.RunJobs();

        Assert.Equal(new[] { "Nom", "Alias" }, grid.Columns.Select(c => (string)c.Header!));
        Assert.Equal("Ajouter", window.FindControl<Button>("AddButton")!.Content);

        harness.Localization.SetLanguage("en");
        Avalonia.Threading.Dispatcher.UIThread.RunJobs();

        Assert.Equal(new[] { "Name", "Aliases" }, grid.Columns.Select(c => (string)c.Header!));
        Assert.Equal("Add", window.FindControl<Button>("AddButton")!.Content);
    }
}
