using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using SeriesOrganizer.Tests.TestSupport;

namespace SeriesOrganizer.Tests.Ui;

/// <summary>Headless smoke tests of the secondary windows.</summary>
[Collection("Localization")]
public class WindowsSmokeTests
{
    [AvaloniaFact]
    public void Series_window_constructs_with_its_expected_controls()
    {
        using var temp = new TempDirectory();
        var h = new SeriesHarness(temp);
        h.Registry.Add("Show", "sh");
        var window = h.CreateWindow();
        window.Show();
        Avalonia.Threading.Dispatcher.UIThread.RunJobs();

        Assert.Equal("Series", window.Title);
        Assert.Equal("Delete selected", window.FindControl<Button>("DeleteButton")!.Content);
        Assert.Equal("Import...", window.FindControl<Button>("ImportButton")!.Content);
        Assert.Equal("Export...", window.FindControl<Button>("ExportButton")!.Content);
        Assert.Equal("Add", window.FindControl<Button>("AddButton")!.Content);
        Assert.NotNull(window.FindControl<TextBox>("NameBox"));
        Assert.NotNull(window.FindControl<TextBox>("AliasesBox"));

        var grid = window.FindControl<DataGrid>("SeriesGrid")!;
        Assert.Equal(new[] { "Name", "Aliases" }, grid.Columns.Select(c => (string)c.Header!));
        Assert.Single(grid.ItemsSource.Cast<object>());
        Assert.Null(h.ViewModel.SelectedRow);
        Assert.False(window.FindControl<Button>("DeleteButton")!.IsEffectivelyEnabled);
    }

    [AvaloniaFact]
    public async Task Series_window_enter_in_either_field_adds_and_refocuses_the_name_field()
    {
        using var temp = new TempDirectory();
        var h = new SeriesHarness(temp);
        var window = h.CreateWindow();
        window.Show();
        var nameBox = window.FindControl<TextBox>("NameBox")!;
        var aliasBox = window.FindControl<TextBox>("AliasesBox")!;

        nameBox.Focus();
        nameBox.Text = "One";
        window.KeyPressQwerty(PhysicalKey.Enter, RawInputModifiers.None);
        await Task.Yield();
        Avalonia.Threading.Dispatcher.UIThread.RunJobs();

        aliasBox.Focus();
        nameBox.Text = "Two";
        aliasBox.Text = "t2";
        window.KeyPressQwerty(PhysicalKey.Enter, RawInputModifiers.None);
        await Task.Yield();
        Avalonia.Threading.Dispatcher.UIThread.RunJobs();

        Assert.Equal(new[] { "One", "Two" }, h.Registry.Series.Select(s => s.Name));
        Assert.True(nameBox.IsFocused);
    }

    [AvaloniaFact]
    public async Task Cleanup_window_constructs_with_its_expected_controls()
    {
        using var temp = new TempDirectory();
        var h = new CleanupHarness(temp);
        h.Folders.Add(CleanupHarness.Folder("Tools", "setup.exe"));
        var window = h.CreateWindow();
        window.Show();
        await h.ViewModel.InitializeAsync();
        Avalonia.Threading.Dispatcher.UIThread.RunJobs();

        for (var attempt = 0; attempt < 50 && !window.FindControl<Button>("DeleteAllButton")!.IsEffectivelyEnabled; attempt++)
        {
            await Task.Delay(20);
            Avalonia.Threading.Dispatcher.UIThread.RunJobs();
        }

        Assert.Equal("Clean up empty folders", window.Title);
        Assert.Equal("Delete all", window.FindControl<Button>("DeleteAllButton")!.Content);
        Assert.Equal("Cancel", window.FindControl<Button>("CancelButton")!.Content);
        Assert.True(window.FindControl<Button>("DeleteAllButton")!.IsEffectivelyEnabled);

        var grid = window.FindControl<DataGrid>("FolderGrid")!;
        Assert.Equal(new[] { "Folder path", "Note" }, grid.Columns.Select(c => (string)c.Header!));
        Assert.Single(grid.ItemsSource.Cast<object>());
    }

    [AvaloniaFact]
    public async Task Cleanup_window_disables_delete_all_when_nothing_is_listed()
    {
        using var temp = new TempDirectory();
        var h = new CleanupHarness(temp);
        var window = h.CreateWindow();
        window.Show();
        await h.ViewModel.InitializeAsync();
        Avalonia.Threading.Dispatcher.UIThread.RunJobs();

        Assert.False(window.FindControl<Button>("DeleteAllButton")!.IsEffectivelyEnabled);
    }

    [AvaloniaFact]
    public void Copy_window_constructs_with_its_expected_controls()
    {
        using var temp = new TempDirectory();
        var h = new CopyHarness(temp, copyTo: temp.Path);
        var window = h.CreateWindow();
        window.Show();
        Avalonia.Threading.Dispatcher.UIThread.RunJobs();

        Assert.Equal("Copy series", window.Title);
        Assert.Equal("Copy now", window.FindControl<Button>("CopyButton")!.Content);
        Assert.Equal("Browse...", window.FindControl<Button>("BrowseButton")!.Content);
        Assert.Equal("Close", window.FindControl<Button>("CloseButton")!.Content);
        Assert.Equal("/lib", window.FindControl<TextBox>("FromBox")!.Text);
        Assert.Equal(temp.Path, window.FindControl<TextBox>("CopyToBox")!.Text);
        Assert.NotNull(window.FindControl<ProgressBar>("CopyProgress"));
        Assert.True(window.FindControl<Button>("CopyButton")!.IsEffectivelyEnabled);
    }

    [AvaloniaFact]
    public void Copy_window_disables_copy_now_without_a_destination()
    {
        using var temp = new TempDirectory();
        var h = new CopyHarness(temp);
        var window = h.CreateWindow();
        window.Show();
        Avalonia.Threading.Dispatcher.UIThread.RunJobs();

        Assert.False(window.FindControl<Button>("CopyButton")!.IsEffectivelyEnabled);
    }

    [AvaloniaFact]
    public void Unrecognized_window_constructs_with_its_expected_columns()
    {
        using var temp = new TempDirectory();
        var h = new SeriesHarness(temp);
        SeriesOrganizer.App.Localization.LocalizationService.Current = h.Localization;
        var window = new SeriesOrganizer.App.Views.UnrecognizedWindow
        {
            DataContext = new SeriesOrganizer.App.ViewModels.UnrecognizedViewModel(new[] { Path.Combine("lib", "a.b.mkv") })
        };
        window.Show();
        Avalonia.Threading.Dispatcher.UIThread.RunJobs();

        Assert.Equal("Unrecognized files in folder", window.Title);
        var grid = window.FindControl<DataGrid>("FileGrid")!;
        Assert.Equal(new[] { "File name", "Path" }, grid.Columns.Select(c => (string)c.Header!));
        Assert.Single(grid.ItemsSource.Cast<object>());
    }
}
