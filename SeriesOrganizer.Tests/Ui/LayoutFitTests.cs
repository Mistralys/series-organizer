using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using SeriesOrganizer.App.Localization;
using SeriesOrganizer.App.ViewModels;
using SeriesOrganizer.App.Views;
using SeriesOrganizer.Core.Storage;
using SeriesOrganizer.Tests.TestSupport;

namespace SeriesOrganizer.Tests.Ui;

/// <summary>
/// Coarse overflow guard: each window, measured at its <c>MinWidth</c> in every language, must not ask for more width.
/// Headless text metrics are approximate, so this only catches gross overflow; real rendering needs a human.
/// </summary>
[Collection("Localization")]
public class LayoutFitTests
{
    public static TheoryData<string> Languages() => new(LanguageCatalog.Codes);

    private static void AssertFits(Window window, string name, string language)
    {
        window.SizeToContent = SizeToContent.Manual;
        window.Width = window.MinWidth;
        window.Height = Math.Max(window.MinHeight, window.Height is double.NaN ? 0 : window.Height);
        window.Show();
        Avalonia.Threading.Dispatcher.UIThread.RunJobs();

        var content = (Control)window.Content!;
        content.Measure(new Size(window.MinWidth, double.PositiveInfinity));

        Assert.True(content.DesiredSize.Width <= window.MinWidth,
            $"{name} [{language}] wants {content.DesiredSize.Width} but MinWidth is {window.MinWidth}.");
    }

    [AvaloniaTheory]
    [MemberData(nameof(Languages))]
    public void Windows_fit_their_minimum_width(string language)
    {
        using var temp = new TempDirectory();

        var main = new MainHarness(temp);
        main.Localization.SetLanguage(language);
        AssertFits(main.CreateWindow(), nameof(MainWindow), language);

        var series = new SeriesHarness(temp);
        series.Localization.SetLanguage(language);
        AssertFits(series.CreateWindow(), nameof(SeriesWindow), language);

        var cleanup = new CleanupHarness(temp);
        cleanup.Localization.SetLanguage(language);
        LocalizationService.Current = cleanup.Localization;
        AssertFits(cleanup.CreateWindow(), nameof(CleanupWindow), language);

        var copy = new CopyHarness(temp);
        copy.Localization.SetLanguage(language);
        LocalizationService.Current = copy.Localization;
        AssertFits(copy.CreateWindow(), nameof(CopyWindow), language);

        LocalizationService.Current = main.Localization;
        AssertFits(new UnrecognizedWindow { DataContext = new UnrecognizedViewModel(new[] { "a.txt" }) }, nameof(UnrecognizedWindow), language);

        var store = new SettingsStore(new AppPaths(temp.Path));
        var localization = new LocalizationService(store, () => System.Globalization.CultureInfo.GetCultureInfo("en"));
        localization.SetLanguage(language);
        LocalizationService.Current = localization;
        var settings = new SettingsViewModel(store, localization, new FakeMessageService(), _ => true);
        AssertFits(new SettingsWindow { DataContext = settings }, nameof(SettingsWindow), language);
    }
}
