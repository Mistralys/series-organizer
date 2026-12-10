using System.Globalization;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using SeriesOrganizer.App.Localization;
using SeriesOrganizer.App.ViewModels;
using SeriesOrganizer.App.Views;
using SeriesOrganizer.Core.Storage;
using SeriesOrganizer.Tests.TestSupport;

namespace SeriesOrganizer.Tests.Ui;

[Collection("Localization")]
public class SettingsWindowTests
{
    private static (SettingsWindow Window, SettingsViewModel ViewModel, LocalizationService Localization, List<ThemeMode> Themes) Create(TempDirectory temp)
    {
        var store = new SettingsStore(new AppPaths(temp.Path));
        store.Settings.Language = "en";
        var localization = new LocalizationService(store, () => CultureInfo.GetCultureInfo("en"), new PrefixedGermanResources());
        var themes = new List<ThemeMode>();
        var viewModel = new SettingsViewModel(store, localization, new FakeMessageService(), mode => { themes.Add(mode); return true; });
        LocalizationService.Current = localization;
        var window = new SettingsWindow { DataContext = viewModel };
        window.Show();
        Avalonia.Threading.Dispatcher.UIThread.RunJobs();
        return (window, viewModel, localization, themes);
    }

    [AvaloniaFact]
    public void Constructs_with_its_controls_and_a_localized_title()
    {
        using var temp = new TempDirectory();
        var (window, _, _, _) = Create(temp);

        Assert.Equal("Settings", window.Title);
        Assert.NotNull(window.FindControl<ComboBox>("LanguageBox"));
        Assert.NotNull(window.FindControl<ComboBox>("ThemeBox"));
        Assert.NotNull(window.FindControl<TextBox>("ExtensionsBox"));
        Assert.Equal("Apply", window.FindControl<Button>("ApplyButton")!.Content);
        Assert.Equal("Reset to defaults", window.FindControl<Button>("ResetButton")!.Content);
        Assert.Equal("Close", window.FindControl<Button>("CloseButton")!.Content);
    }

    [AvaloniaFact]
    public void A_language_switch_updates_the_texts_live()
    {
        using var temp = new TempDirectory();
        var (window, _, localization, _) = Create(temp);

        localization.SetLanguage("de");
        Avalonia.Threading.Dispatcher.UIThread.RunJobs();

        Assert.Equal("DE:Settings", window.Title);
        Assert.Equal("DE:Close", window.FindControl<Button>("CloseButton")!.Content);
    }

    [AvaloniaFact]
    public void Choosing_options_in_the_controls_reaches_the_view_model()
    {
        using var temp = new TempDirectory();
        var (window, viewModel, _, themes) = Create(temp);

        var themeBox = window.FindControl<ComboBox>("ThemeBox")!;
        themeBox.SelectedItem = viewModel.Themes.First(t => t.Mode == ThemeMode.Light);
        var languageBox = window.FindControl<ComboBox>("LanguageBox")!;
        languageBox.SelectedItem = viewModel.Languages.First(l => l.Code == "de");
        window.FindControl<TextBox>("ExtensionsBox")!.Text = ".srt";

        Assert.Equal(ThemeMode.Light, viewModel.SelectedTheme.Mode);
        Assert.Equal(new[] { ThemeMode.Light }, themes);
        Assert.Equal("de", viewModel.SelectedLanguage.Code);
        Assert.Equal(".srt", viewModel.ProtectedExtensionsText);
    }
}
