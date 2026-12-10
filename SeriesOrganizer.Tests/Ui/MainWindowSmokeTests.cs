using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Styling;
using Avalonia.VisualTree;
using SeriesOrganizer.Tests.TestSupport;

namespace SeriesOrganizer.Tests.Ui;

[Collection("Localization")]
public class MainWindowSmokeTests
{
    private static string[] ColumnHeaders(DataGrid grid) =>
        grid.Columns.Select(c => (string)c.Header!).ToArray();

    [AvaloniaFact]
    public void Window_constructs_with_localized_title()
    {
        using var temp = new TempDirectory();
        var window = new MainHarness(temp).CreateWindow();
        window.Show();

        Assert.Equal("Series Organizer", window.Title);
    }

    [AvaloniaFact]
    public async Task Grid_has_five_sortable_columns()
    {
        using var temp = new TempDirectory();
        var harness = new MainHarness(temp);
        var root = temp.Combine("incoming");
        Directory.CreateDirectory(root);
        File.WriteAllText(Path.Combine(root, "Show.S01E02.mkv"), "x");
        harness.Registry.Add("Show");
        harness.ViewModel.RootFolder = root;
        var window = harness.CreateWindow();
        window.Show();

        await harness.ViewModel.ScanCommand.ExecuteAsync(null);
        Avalonia.Threading.Dispatcher.UIThread.RunJobs();

        var grid = window.FindControl<DataGrid>("ResultsGrid")!;
        Assert.Equal(new[] { "Name", "Season", "Episode", "Filename", "Prettified" }, ColumnHeaders(grid));
        Assert.All(grid.Columns, column => Assert.True(column.CanUserSort));
        Assert.True(grid.CanUserSortColumns);
        Assert.Single(grid.ItemsSource.Cast<object>());
    }

    [AvaloniaFact]
    public void Button_texts_are_localized()
    {
        using var temp = new TempDirectory();
        var window = new MainHarness(temp).CreateWindow();
        window.Show();

        Assert.Equal("1) Scan", window.FindControl<Button>("ScanButton")!.Content);
        Assert.Equal("2) Organize", window.FindControl<Button>("OrganizeButton")!.Content);
        Assert.Equal("3) Copy...", window.FindControl<Button>("CopyButton")!.Content);
        Assert.Equal("4) Clean up", window.FindControl<Button>("CleanupButton")!.Content);
        Assert.Equal("Show unrecognized...", window.FindControl<Button>("UnrecognizedButton")!.Content);
        Assert.Equal("Browse...", window.FindControl<Button>("BrowseRootButton")!.Content);
    }

    [AvaloniaFact]
    public void Switching_language_updates_bound_labels()
    {
        using var temp = new TempDirectory();
        var harness = new MainHarness(temp);
        var window = harness.CreateWindow();
        window.Show();

        harness.Localization.SetLanguage("de");

        Assert.Equal("DE:1) Scan", window.FindControl<Button>("ScanButton")!.Content);
        Assert.Equal("DE:Series Organizer", window.Title);
        Assert.Equal("DE:Name", ColumnHeaders(window.FindControl<DataGrid>("ResultsGrid")!)[0]);
    }

    [AvaloniaFact]
    public void Dark_theme_is_active()
    {
        using var temp = new TempDirectory();
        var window = new MainHarness(temp).CreateWindow();
        window.Show();

        Assert.Equal(ThemeVariant.Dark, window.ActualThemeVariant);
    }

    [AvaloniaFact]
    public void Native_menu_is_attached_with_command_bound_items_and_a_menu_bar()
    {
        using var temp = new TempDirectory();
        var harness = new MainHarness(temp);
        var window = harness.CreateWindow();
        window.Show();

        var menu = NativeMenu.GetMenu(window);
        Assert.NotNull(menu);

        var topLevel = menu!.Items.OfType<NativeMenuItem>().ToList();
        Assert.Equal(new[] { "File", "Setup", "Series" }, topLevel.Select(i => i.Header));

        var fileItems = topLevel[0].Menu!.Items.OfType<NativeMenuItem>().ToList();
        Assert.Equal(2, fileItems.Count);
        var settings = fileItems[0];
        var exit = fileItems[1];
        var setupItems = topLevel[1].Menu!.Items.OfType<NativeMenuItem>().ToList();
        Assert.Equal(2, setupItems.Count);
        Assert.Same(harness.ViewModel.RegisterAppCommand, setupItems[0].Command);
        Assert.Same(harness.ViewModel.UnregisterAppCommand, setupItems[1].Command);
        var manage = Assert.Single(topLevel[2].Menu!.Items.OfType<NativeMenuItem>());
        Assert.Equal("Exit", exit.Header);
        Assert.Equal("Manage Series", manage.Header);
        Assert.Same(harness.ViewModel.SettingsCommand, settings.Command);
        Assert.Same(harness.ViewModel.ExitCommand, exit.Command);
        Assert.Same(harness.ViewModel.ManageSeriesCommand, manage.Command);
        Assert.True(exit.IsVisible);

        Assert.NotEmpty(window.GetVisualDescendants().OfType<NativeMenuBar>());
    }

    [AvaloniaFact]
    public void Exit_item_is_hidden_when_the_platform_is_macos()
    {
        using var temp = new TempDirectory();
        var window = new MainHarness(temp, isMacOS: true).CreateWindow();
        window.Show();

        var exit = NativeMenu.GetMenu(window)!.Items.OfType<NativeMenuItem>().First().Menu!.Items.OfType<NativeMenuItem>().Last();

        Assert.False(exit.IsVisible);
    }
}
