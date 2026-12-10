using System.Globalization;
using System.Resources;
using SeriesOrganizer.App.Localization;
using SeriesOrganizer.App.ViewModels;
using SeriesOrganizer.App.Views;
using SeriesOrganizer.Core.Storage;

namespace SeriesOrganizer.Tests.TestSupport;

/// <summary>Real <c>Strings.resx</c> text, prefixed with <c>DE:</c> for German so a language switch is observable.</summary>
internal sealed class PrefixedGermanResources : ResourceManager
{
    private readonly ResourceManager inner = new("SeriesOrganizer.App.Localization.Strings", typeof(LocalizationService).Assembly);

    public override string? GetString(string name, CultureInfo? culture)
    {
        var value = inner.GetString(name, CultureInfo.InvariantCulture);
        return value is not null && culture?.TwoLetterISOLanguageName == "de" ? "DE:" + value : value;
    }
}

/// <summary>Creates the real, satellite-backed string catalog.</summary>
internal static class RealCatalog
{
    public static ResourceManager Create() =>
        new("SeriesOrganizer.App.Localization.Strings", typeof(LocalizationService).Assembly);
}

/// <summary>A <see cref="MainViewModel"/> wired to fakes over a temporary configuration directory.</summary>
internal sealed class MainHarness
{
    public MainHarness(TempDirectory temp, bool isMacOS = false, MainViewModel.ScanFunc? scan = null,
        MainViewModel.OrganizeFunc? organize = null, Action<AppPaths>? prepare = null, ResourceManager? resources = null, FakeDesktopIntegration? desktop = null)
    {
        Paths = new AppPaths(temp.Path);
        prepare?.Invoke(Paths);

        Settings = new SettingsStore(Paths);
        Settings.Settings.Language = "en";
        Registry = new SeriesRegistry(Paths);
        Localization = new LocalizationService(Settings, () => CultureInfo.GetCultureInfo("en"), resources ?? new PrefixedGermanResources());
        Desktop = desktop ?? new FakeDesktopIntegration();
        Pickers = new FakeFolderPicker();
        Messages = new FakeMessageService();
        Windows = new FakeWindowService();
        ViewModel = new MainViewModel(Settings, Registry, Localization, Pickers, Messages, Windows,
            new FakePlatformInfo(isMacOS), Desktop, scan, organize, () => new DateTime(2026, 5, 1, 9, 5, 7));
    }

    public AppPaths Paths { get; }

    public SettingsStore Settings { get; }

    public SeriesRegistry Registry { get; }

    public LocalizationService Localization { get; }

    public FakeDesktopIntegration Desktop { get; }

    public FakeFolderPicker Pickers { get; }

    public FakeMessageService Messages { get; }

    public FakeWindowService Windows { get; }

    public MainViewModel ViewModel { get; }

    /// <summary>Creates the main window bound to <see cref="ViewModel"/>; needs the headless Avalonia platform.</summary>
    public MainWindow CreateWindow()
    {
        LocalizationService.Current = Localization;
        return new MainWindow { DataContext = ViewModel };
    }
}
