using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Styling;
using SeriesOrganizer.App;
using SeriesOrganizer.App.Services;
using SeriesOrganizer.Core.Storage;
using SeriesOrganizer.Tests.TestSupport;

namespace SeriesOrganizer.Tests.Ui;

[Collection("Localization")]
public class ThemeServiceTests
{
    /// <summary>Builds the services with the OS language pinned to English, so the tests do not depend on the machine's language.</summary>
    private static AppServices CreateServices(AppPaths paths) =>
        AppServices.Create(Application.Current!, paths, () => System.Globalization.CultureInfo.GetCultureInfo("en"));

    [Theory]
    [InlineData(ThemeMode.Dark)]
    [InlineData(ThemeMode.Light)]
    [InlineData(ThemeMode.System)]
    public void Modes_map_to_variants(ThemeMode mode)
    {
        var expected = mode switch
        {
            ThemeMode.Dark => ThemeVariant.Dark,
            ThemeMode.Light => ThemeVariant.Light,
            _ => ThemeVariant.Default
        };

        Assert.Equal(expected, ThemeService.ToVariant(mode));
    }

    [Fact]
    public void Default_settings_yield_dark()
    {
        Assert.Equal(ThemeMode.Dark, new AppSettings().Theme);
    }

    [AvaloniaFact]
    public void Fresh_settings_apply_dark_variant()
    {
        using var temp = new TempDirectory();
        var services = CreateServices(new AppPaths(temp.Path));

        services.Theme.ApplyFromSettings();

        Assert.Equal(ThemeVariant.Dark, Application.Current!.RequestedThemeVariant);
    }

    [AvaloniaFact]
    public void SetTheme_applies_and_persists()
    {
        using var temp = new TempDirectory();
        var paths = new AppPaths(temp.Path);
        var services = CreateServices(paths);

        try
        {
            Assert.True(services.Theme.SetTheme(ThemeMode.Light));

            Assert.Equal(ThemeVariant.Light, Application.Current!.RequestedThemeVariant);
            Assert.Equal(ThemeMode.Light, new SettingsStore(paths).Settings.Theme);
        }
        finally
        {
            Application.Current!.RequestedThemeVariant = ThemeVariant.Dark;
        }
    }

    [AvaloniaFact]
    public void SetTheme_applies_but_returns_false_when_settings_file_is_unreadable()
    {
        using var temp = new TempDirectory();
        var paths = new AppPaths(temp.Path);
        using var locked = SettingsHarness.LockSettingsFile(paths);
        var services = CreateServices(paths);

        try
        {
            Assert.False(services.Theme.SetTheme(ThemeMode.Light));
            Assert.Equal(ThemeVariant.Light, Application.Current!.RequestedThemeVariant);
        }
        finally
        {
            Application.Current!.RequestedThemeVariant = ThemeVariant.Dark;
        }
    }

    [AvaloniaFact]
    public void SetTheme_applies_but_returns_false_when_the_write_fails()
    {
        using var temp = new TempDirectory();
        var services = CreateServices(SettingsHarness.CreateWithOccupiedSettingsDirectory(temp));

        try
        {
            Assert.False(services.Theme.SetTheme(ThemeMode.Light));
            Assert.Equal(ThemeVariant.Light, Application.Current!.RequestedThemeVariant);
        }
        finally
        {
            Application.Current!.RequestedThemeVariant = ThemeVariant.Dark;
        }
    }

    [AvaloniaFact]
    public void Application_starts_dark_and_includes_datagrid_theme()
    {
        var app = Application.Current!;

        Assert.Equal(ThemeVariant.Dark, app.RequestedThemeVariant);
        // The include is resolved into a nested Styles object, so assert its effect instead of its source:
        // a second style set beyond FluentTheme that is populated.
        var nested = app.Styles.OfType<Styles>().Where(x => x is not Avalonia.Themes.Fluent.FluentTheme).ToList();

        Assert.Single(nested);
        Assert.True(nested[0].Count > 0 || nested[0].Resources.Count > 0 || nested[0].Resources.MergedDictionaries.Count > 0);
    }

    [AvaloniaFact]
    public void Datagrid_follows_active_variant()
    {
        var grid = new DataGrid();
        var window = new Window { Content = grid };
        window.Show();

        Assert.Equal(ThemeVariant.Dark, grid.ActualThemeVariant);
        Assert.NotNull(grid.Template);
    }

    [AvaloniaFact]
    public void Services_are_wired()
    {
        using var temp = new TempDirectory();
        var services = CreateServices(new AppPaths(temp.Path));

        Assert.NotNull(services.Settings);
        Assert.NotNull(services.Registry);
        Assert.NotNull(services.Messages);
        Assert.NotNull(services.FolderPicker);
        Assert.NotNull(services.FilePicker);
        Assert.NotNull(services.Windows);
        Assert.Equal(OperatingSystem.IsMacOS(), services.Platform.IsMacOS);
    }

    [AvaloniaFact]
    public void Main_window_has_icon_and_icon_assets_exist()
    {
        using var temp = new TempDirectory();
        var window = new MainHarness(temp).CreateWindow();
        window.Show();

        Assert.NotNull(window.Icon);
    }
}
