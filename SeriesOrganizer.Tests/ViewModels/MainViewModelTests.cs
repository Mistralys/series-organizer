using SeriesOrganizer.App.ViewModels;
using SeriesOrganizer.Core.Models;
using SeriesOrganizer.Core.Organizing;
using SeriesOrganizer.Core.Scanning;
using SeriesOrganizer.Core.Storage;
using SeriesOrganizer.Tests.TestSupport;

namespace SeriesOrganizer.Tests.ViewModels;

[Collection("Localization")]
public class MainViewModelTests
{
    private static MainViewModel.ScanFunc FakeScan(int episodes, int unrecognized) =>
        (_, _, _, _) => new ScanResult(
            Enumerable.Range(1, episodes).Select(i => new Episode($"/x/Show.S01E{i:D2}.mkv", "Show", 1, (short)i)),
            Enumerable.Range(1, unrecognized).Select(i => $"/x/other{i}.mkv"),
            Array.Empty<ScanIssue>());

    private static string CreateFile(string path)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllText(path, "x");
        return path;
    }

    [Fact]
    public async Task Command_enablement_follows_the_legacy_matrix()
    {
        using var temp = new TempDirectory();
        var h = new MainHarness(temp, scan: FakeScan(2, 1));
        var vm = h.ViewModel;

        Assert.False(vm.ScanCommand.CanExecute(null));
        Assert.False(vm.ShowUnrecognizedCommand.CanExecute(null));
        Assert.False(vm.OrganizeCommand.CanExecute(null));
        Assert.False(vm.CopyCommand.CanExecute(null));
        Assert.False(vm.CleanupCommand.CanExecute(null));

        vm.RootFolder = "/some/root";
        Assert.True(vm.ScanCommand.CanExecute(null));
        Assert.True(vm.CleanupCommand.CanExecute(null));
        Assert.False(vm.OrganizeCommand.CanExecute(null));

        vm.TargetFolder = "/some/target";
        Assert.True(vm.CopyCommand.CanExecute(null));
        Assert.False(vm.OrganizeCommand.CanExecute(null));
        Assert.False(vm.ShowUnrecognizedCommand.CanExecute(null));

        await vm.ScanCommand.ExecuteAsync(null);

        Assert.True(vm.OrganizeCommand.CanExecute(null));
        Assert.True(vm.ShowUnrecognizedCommand.CanExecute(null));

        vm.TargetFolder = string.Empty;
        Assert.False(vm.OrganizeCommand.CanExecute(null));
        Assert.False(vm.CopyCommand.CanExecute(null));
    }

    [Fact]
    public async Task Organize_and_unrecognized_need_results()
    {
        using var temp = new TempDirectory();
        var h = new MainHarness(temp, scan: FakeScan(0, 0));
        var vm = h.ViewModel;
        vm.RootFolder = "/some/root";
        vm.TargetFolder = "/some/target";

        await vm.ScanCommand.ExecuteAsync(null);

        Assert.False(vm.OrganizeCommand.CanExecute(null));
        Assert.False(vm.ShowUnrecognizedCommand.CanExecute(null));
    }

    [Fact]
    public void Folder_changes_persist_immediately()
    {
        using var temp = new TempDirectory();
        var h = new MainHarness(temp);

        h.ViewModel.RootFolder = "/a/root";
        h.ViewModel.TargetFolder = "/a/target";

        var reloaded = new SettingsStore(h.Paths).Settings;
        Assert.Equal("/a/root", reloaded.LastRootFolder);
        Assert.Equal("/a/target", reloaded.LastTargetFolder);
    }

    [Fact]
    public void Saved_folders_are_loaded_at_construction()
    {
        using var temp = new TempDirectory();
        var first = new MainHarness(temp);
        first.ViewModel.RootFolder = "/kept";

        var second = new MainHarness(temp);

        Assert.Equal("/kept", second.ViewModel.RootFolder);
    }

    [Fact]
    public async Task Cancelled_root_picker_keeps_the_saved_folder()
    {
        using var temp = new TempDirectory();
        var h = new MainHarness(temp);
        h.ViewModel.RootFolder = "/saved";
        h.Pickers.Results.Enqueue(null);

        await h.ViewModel.BrowseRootCommand.ExecuteAsync(null);

        Assert.Equal("/saved", h.ViewModel.RootFolder);
        Assert.Equal("/saved", new SettingsStore(h.Paths).Settings.LastRootFolder);
        Assert.Equal("/saved", h.Pickers.Requests.Single().Start);
    }

    [Fact]
    public async Task Chosen_folders_are_applied_and_persisted()
    {
        using var temp = new TempDirectory();
        var h = new MainHarness(temp);
        h.Pickers.Results.Enqueue("/new/root");
        h.Pickers.Results.Enqueue("/new/target");

        await h.ViewModel.BrowseRootCommand.ExecuteAsync(null);
        await h.ViewModel.BrowseTargetCommand.ExecuteAsync(null);

        var reloaded = new SettingsStore(h.Paths).Settings;
        Assert.Equal("/new/root", reloaded.LastRootFolder);
        Assert.Equal("/new/target", reloaded.LastTargetFolder);
    }

    [Fact]
    public async Task Scan_status_uses_singular_and_plural_keys()
    {
        using var temp = new TempDirectory();
        var singular = new MainHarness(temp, scan: FakeScan(1, 1)) { };
        singular.ViewModel.RootFolder = "/r";
        await singular.ViewModel.ScanCommand.ExecuteAsync(null);

        Assert.Equal("Scan completed at 9:05:07. 1 episode found in /r. 1 unrecognized file.", singular.ViewModel.StatusText);

        using var temp2 = new TempDirectory();
        var plural = new MainHarness(temp2, scan: FakeScan(3, 2));
        plural.ViewModel.RootFolder = "/r";
        await plural.ViewModel.ScanCommand.ExecuteAsync(null);

        Assert.Equal("Scan completed at 9:05:07. 3 episodes found in /r. 2 unrecognized files.", plural.ViewModel.StatusText);

        using var temp3 = new TempDirectory();
        var none = new MainHarness(temp3, scan: FakeScan(0, 0));
        none.ViewModel.RootFolder = "/r";
        await none.ViewModel.ScanCommand.ExecuteAsync(null);

        Assert.Equal("Scan completed at 9:05:07. 0 episodes found in /r.", none.ViewModel.StatusText);
    }

    [Fact]
    public async Task Scan_then_organize_moves_files_and_reports_a_summary()
    {
        using var temp = new TempDirectory();
        var h = new MainHarness(temp);
        var root = temp.Combine("incoming");
        var target = temp.Combine("library");
        var source = CreateFile(Path.Combine(root, "Show.S01E02.720p.mkv"));
        CreateFile(Path.Combine(root, "Unknown.Thing.S01E01.mkv"));
        h.Registry.Add("Show");
        h.ViewModel.RootFolder = root;
        h.ViewModel.TargetFolder = target;

        await h.ViewModel.ScanCommand.ExecuteAsync(null);

        Assert.Single(h.ViewModel.Episodes);
        Assert.Contains("1 episode found", h.ViewModel.StatusText);
        Assert.Contains("1 unrecognized file", h.ViewModel.StatusText);

        await h.ViewModel.OrganizeCommand.ExecuteAsync(null);

        Assert.False(File.Exists(source));
        Assert.True(File.Exists(Path.Combine(target, "Show", "S01", "Show.S01E02.720p.mkv")));
        var summary = Assert.Single(h.Messages.Shown);
        Assert.Contains("Moved: 1", summary.Message);
        Assert.Contains("Skipped (target exists): 0", summary.Message);
        Assert.Contains("Failed: 0", summary.Message);
        Assert.Empty(h.ViewModel.Episodes);
        Assert.Contains("0 episodes found", h.ViewModel.StatusText);
        Assert.False(h.ViewModel.IsBusy);
    }

    [Fact]
    public async Task Organize_continues_past_failures_and_reports_them()
    {
        using var temp = new TempDirectory();
        var result = new OrganizeResult(new[]
        {
            new OrganizeEntry("/a/one.mkv", "/t/one.mkv", OrganizeStatus.Moved),
            new OrganizeEntry("/a/two.mkv", "/t/two.mkv", OrganizeStatus.Skipped),
            new OrganizeEntry("/a/three.mkv", "/t/three.mkv", OrganizeStatus.Failed, "disk full")
        });
        var h = new MainHarness(temp, scan: FakeScan(3, 0), organize: (_, _, _, _) => result);
        h.ViewModel.RootFolder = "/r";
        h.ViewModel.TargetFolder = "/t";
        await h.ViewModel.ScanCommand.ExecuteAsync(null);

        await h.ViewModel.OrganizeCommand.ExecuteAsync(null);

        var message = Assert.Single(h.Messages.Shown).Message;
        Assert.Contains("Moved: 1", message);
        Assert.Contains("Skipped (target exists): 1", message);
        Assert.Contains("Failed: 1", message);
        Assert.Contains("three.mkv: disk full", message);
    }

    [Fact]
    public async Task Scan_issue_is_reported_and_results_stay_empty()
    {
        using var temp = new TempDirectory();
        var h = new MainHarness(temp);
        h.ViewModel.RootFolder = temp.Combine("missing");

        await h.ViewModel.ScanCommand.ExecuteAsync(null);

        Assert.Contains("does not exist", Assert.Single(h.Messages.Shown).Message);
        Assert.False(h.ViewModel.OrganizeCommand.CanExecute(null));
        Assert.Equal("Ready.", h.ViewModel.StatusText);
    }

    [Fact]
    public async Task Busy_state_is_set_before_the_first_await_and_blocks_a_second_run()
    {
        using var temp = new TempDirectory();
        using var release = new ManualResetEventSlim();
        var calls = 0;
        var scanThread = -1;
        var callerThread = Environment.CurrentManagedThreadId;
        var h = new MainHarness(temp, scan: (_, _, _, _) =>
        {
            scanThread = Environment.CurrentManagedThreadId;
            Interlocked.Increment(ref calls);
            release.Wait(TimeSpan.FromSeconds(10));
            return new ScanResult(Array.Empty<Episode>(), Array.Empty<string>(), Array.Empty<ScanIssue>());
        });
        h.ViewModel.RootFolder = "/r";
        h.ViewModel.TargetFolder = "/t";

        var first = h.ViewModel.ScanCommand.ExecuteAsync(null);

        // The call returned although the scan is blocked: the UI thread is free.
        Assert.True(h.ViewModel.IsBusy);
        Assert.False(h.ViewModel.ScanCommand.CanExecute(null));
        Assert.False(h.ViewModel.OrganizeCommand.CanExecute(null));
        Assert.False(h.ViewModel.CopyCommand.CanExecute(null));
        Assert.False(h.ViewModel.BrowseRootCommand.CanExecute(null));

        await h.ViewModel.ScanCommand.ExecuteAsync(null);
        Assert.True(SpinWait.SpinUntil(() => Volatile.Read(ref calls) >= 1, TimeSpan.FromSeconds(10)));
        Assert.Equal(1, Volatile.Read(ref calls));
        Assert.NotEqual(callerThread, scanThread);

        release.Set();
        await first;

        Assert.False(h.ViewModel.IsBusy);
        Assert.True(h.ViewModel.ScanCommand.CanExecute(null));
    }

    [Fact]
    public async Task Organize_sets_busy_before_the_first_await_and_runs_off_the_calling_thread()
    {
        using var temp = new TempDirectory();
        using var release = new ManualResetEventSlim();
        using var started = new ManualResetEventSlim();
        var organizeThread = -1;
        var h = new MainHarness(temp, scan: FakeScan(1, 0), organize: (_, _, _, _) =>
        {
            organizeThread = Environment.CurrentManagedThreadId;
            started.Set();
            release.Wait(TimeSpan.FromSeconds(10));
            return new OrganizeResult(Array.Empty<OrganizeEntry>());
        });
        h.ViewModel.RootFolder = "/r";
        h.ViewModel.TargetFolder = "/t";
        await h.ViewModel.ScanCommand.ExecuteAsync(null);

        var callerThread = Environment.CurrentManagedThreadId;
        var run = h.ViewModel.OrganizeCommand.ExecuteAsync(null);

        Assert.True(h.ViewModel.IsBusy);
        Assert.False(h.ViewModel.OrganizeCommand.CanExecute(null));
        Assert.False(h.ViewModel.ScanCommand.CanExecute(null));

        Assert.True(started.Wait(TimeSpan.FromSeconds(10), TestContext.Current.CancellationToken));
        release.Set();
        await run;

        Assert.NotEqual(callerThread, organizeThread);
        Assert.False(h.ViewModel.IsBusy);
    }

    [Fact]
    public async Task Startup_warning_is_shown_once_when_settings_loaded_with_an_issue()
    {
        using var temp = new TempDirectory();
        var h = new MainHarness(temp, prepare: paths =>
        {
            Directory.CreateDirectory(paths.ConfigDirectory);
            File.WriteAllText(paths.SettingsFile, "{ not json");
        });

        await h.ViewModel.InitializeAsync();
        await h.ViewModel.InitializeAsync();

        var shown = Assert.Single(h.Messages.Shown);
        Assert.Equal("Warning", shown.Title);
        Assert.Contains("settings file was invalid", shown.Message);
    }

    [Fact]
    public async Task Startup_warning_covers_an_invalid_series_list()
    {
        using var temp = new TempDirectory();
        var h = new MainHarness(temp, prepare: paths =>
        {
            Directory.CreateDirectory(paths.ConfigDirectory);
            File.WriteAllText(paths.SeriesFile, "{ not json");
        });

        await h.ViewModel.InitializeAsync();

        Assert.Contains("series list was invalid", Assert.Single(h.Messages.Shown).Message);
    }

    [Fact]
    public async Task No_startup_warning_for_clean_files()
    {
        using var temp = new TempDirectory();
        var h = new MainHarness(temp);

        await h.ViewModel.InitializeAsync();

        Assert.Empty(h.Messages.Shown);
    }

    [Fact]
    public async Task Rescan_happens_when_the_registry_changed_and_a_root_exists()
    {
        using var temp = new TempDirectory();
        var scans = 0;
        var h = new MainHarness(temp, scan: (_, _, _, _) =>
        {
            Interlocked.Increment(ref scans);
            return new ScanResult(Array.Empty<Episode>(), Array.Empty<string>(), Array.Empty<ScanIssue>());
        });
        h.ViewModel.RootFolder = "/r";
        h.Windows.WhileSeriesOpen = () => h.Registry.Add("Show");

        await h.ViewModel.ManageSeriesCommand.ExecuteAsync(null);

        Assert.Equal(1, scans);
    }

    [Fact]
    public async Task SettingsCommand_opens_the_settings_window_once()
    {
        using var temp = new TempDirectory();
        var h = new MainHarness(temp);

        await h.ViewModel.SettingsCommand.ExecuteAsync(null);

        Assert.Equal(1, h.Windows.SettingsOpened);
    }

    [Fact]
    public async Task No_rescan_when_the_registry_did_not_change()
    {
        using var temp = new TempDirectory();
        var scans = 0;
        var h = new MainHarness(temp, scan: (_, _, _, _) =>
        {
            Interlocked.Increment(ref scans);
            return new ScanResult(Array.Empty<Episode>(), Array.Empty<string>(), Array.Empty<ScanIssue>());
        });
        h.ViewModel.RootFolder = "/r";

        await h.ViewModel.ManageSeriesCommand.ExecuteAsync(null);

        Assert.Equal(0, scans);
    }

    [Fact]
    public async Task No_rescan_without_a_root_folder()
    {
        using var temp = new TempDirectory();
        var scans = 0;
        var h = new MainHarness(temp, scan: (_, _, _, _) =>
        {
            Interlocked.Increment(ref scans);
            return new ScanResult(Array.Empty<Episode>(), Array.Empty<string>(), Array.Empty<ScanIssue>());
        });
        h.Windows.WhileSeriesOpen = () => h.Registry.Add("Show");

        await h.ViewModel.ManageSeriesCommand.ExecuteAsync(null);

        Assert.Equal(0, scans);
    }

    [Fact]
    public async Task Registry_change_discards_stale_results()
    {
        using var temp = new TempDirectory();
        var h = new MainHarness(temp, scan: FakeScan(2, 0));
        h.ViewModel.RootFolder = "/r";
        h.ViewModel.TargetFolder = "/t";
        await h.ViewModel.ScanCommand.ExecuteAsync(null);
        h.Windows.WhileSeriesOpen = () => h.Registry.Add("Show");
        h.ViewModel.RootFolder = string.Empty;

        await h.ViewModel.ManageSeriesCommand.ExecuteAsync(null);

        Assert.Empty(h.ViewModel.Episodes);
        Assert.False(h.ViewModel.OrganizeCommand.CanExecute(null));
    }

    [Fact]
    public async Task Manage_series_opens_the_series_window()
    {
        using var temp = new TempDirectory();
        var h = new MainHarness(temp);

        await h.ViewModel.ManageSeriesCommand.ExecuteAsync(null);

        Assert.Equal(1, h.Windows.SeriesOpened);
    }

    [Fact]
    public void Exit_closes_the_main_window()
    {
        using var temp = new TempDirectory();
        var h = new MainHarness(temp);

        h.ViewModel.ExitCommand.Execute(null);

        Assert.Equal(1, h.Windows.CloseCount);
    }

    [Theory]
    [InlineData(true, false)]
    [InlineData(false, true)]
    public void Exit_menu_item_is_hidden_on_macos_only(bool isMacOS, bool expected)
    {
        using var temp = new TempDirectory();
        var h = new MainHarness(temp, isMacOS: isMacOS);

        Assert.Equal(expected, h.ViewModel.ShowExitMenuItem);
    }

    [Fact]
    public async Task Copy_cleanup_and_unrecognized_open_their_windows()
    {
        using var temp = new TempDirectory();
        var h = new MainHarness(temp, scan: FakeScan(1, 2));
        h.ViewModel.RootFolder = "/r";
        h.ViewModel.TargetFolder = "/t";
        await h.ViewModel.ScanCommand.ExecuteAsync(null);

        await h.ViewModel.CopyCommand.ExecuteAsync(null);
        await h.ViewModel.CleanupCommand.ExecuteAsync(null);
        await h.ViewModel.ShowUnrecognizedCommand.ExecuteAsync(null);

        Assert.Equal(1, h.Windows.CopyOpened);
        Assert.Equal(1, h.Windows.CleanupOpened);
        Assert.Equal(2, h.Windows.UnrecognizedFiles!.Count);
    }

    [Fact]
    public async Task Status_text_refreshes_on_language_change()
    {
        using var temp = new TempDirectory();
        var h = new MainHarness(temp, scan: FakeScan(1, 0));
        h.ViewModel.RootFolder = "/r";
        await h.ViewModel.ScanCommand.ExecuteAsync(null);
        var raised = new List<string?>();
        h.ViewModel.PropertyChanged += (_, e) => raised.Add(e.PropertyName);

        h.Localization.SetLanguage("de");

        Assert.Contains(nameof(MainViewModel.StatusText), raised);
        Assert.StartsWith("DE:", h.ViewModel.StatusText);
    }
}
