using SeriesOrganizer.App.Services;
using SeriesOrganizer.App.ViewModels;
using SeriesOrganizer.Core.Cleanup;
using SeriesOrganizer.Core.Media;
using SeriesOrganizer.Core.Models;
using SeriesOrganizer.Tests.TestSupport;

namespace SeriesOrganizer.Tests.ViewModels;

[Collection("Localization")]
public class CleanupViewModelTests
{
    [Fact]
    public async Task Lists_relative_paths_and_flags_protected_files_in_the_note()
    {
        using var temp = new TempDirectory();
        var h = new CleanupHarness(temp);
        h.Folders.Add(CleanupHarness.Folder(Path.Combine("Show", "Extras")));
        h.Folders.Add(CleanupHarness.Folder("Tools", "a.exe", "b.exe", "c.exe", "d.exe", "e.exe"));

        await h.ViewModel.InitializeAsync();

        Assert.Equal(new[] { Path.Combine("Show", "Extras"), "Tools" }, h.ViewModel.Rows.Select(r => r.RelativePath));
        Assert.Equal(string.Empty, h.ViewModel.Rows[0].Note);
        Assert.Equal("a.exe, b.exe, c.exe, +2 more", h.ViewModel.Rows[1].Note);
        Assert.Equal("2 empty folders found.", h.ViewModel.StatusText);
        Assert.True(h.ViewModel.DeleteAllCommand.CanExecute(null));
    }

    [Fact]
    public async Task Delete_all_is_disabled_when_nothing_is_listed()
    {
        using var temp = new TempDirectory();
        var h = new CleanupHarness(temp);

        await h.ViewModel.InitializeAsync();

        Assert.Empty(h.ViewModel.Rows);
        Assert.False(h.ViewModel.CanDeleteAll);
        Assert.False(h.ViewModel.DeleteAllCommand.CanExecute(null));
        Assert.Equal("No empty folders found.", h.ViewModel.StatusText);
    }

    [Fact]
    public async Task Without_a_root_folder_nothing_is_searched()
    {
        using var temp = new TempDirectory();
        var h = new CleanupHarness(temp, root: null);

        await h.ViewModel.InitializeAsync();

        Assert.Empty(h.FindCalls);
        Assert.Equal("No root folder is set.", h.ViewModel.StatusText);
    }

    [Fact]
    public async Task Nothing_flagged_deletes_everything_without_asking_then_refreshes_and_reports()
    {
        using var temp = new TempDirectory();
        var h = new CleanupHarness(temp);
        h.Folders.Add(CleanupHarness.Folder("A"));
        h.Folders.Add(CleanupHarness.Folder("B"));
        await h.ViewModel.InitializeAsync();

        await h.ViewModel.DeleteAllCommand.ExecuteAsync(null);

        Assert.Empty(h.Messages.Confirms);
        Assert.Equal(2, h.Deleted.Count);
        Assert.Empty(h.ViewModel.Rows);
        Assert.Equal(2, h.FindCalls.Count);
        Assert.Equal("2 folders deleted.", h.ViewModel.StatusText);
        Assert.False(h.ViewModel.DeleteAllCommand.CanExecute(null));
    }

    [Fact]
    public async Task Failures_are_reported_after_the_deleted_count()
    {
        using var temp = new TempDirectory();
        var folder = CleanupHarness.Folder("A");
        var h = new CleanupHarness(temp, delete: _ =>
            new CleanupResult(Array.Empty<EmptyFolder>(), new[] { new CleanupFailure(folder, "denied") }));
        h.Folders.Add(folder);
        await h.ViewModel.InitializeAsync();

        await h.ViewModel.DeleteAllCommand.ExecuteAsync(null);

        Assert.Equal("0 folders deleted. Could not delete A: denied", h.ViewModel.StatusText);
    }

    [Fact]
    public async Task Flagged_folders_ask_once_naming_folders_and_files_with_cancel_as_the_second_option()
    {
        using var temp = new TempDirectory();
        var h = new CleanupHarness(temp);
        h.Folders.Add(CleanupHarness.Folder("Plain"));
        h.Folders.Add(CleanupHarness.Folder("Tools", "setup.exe"));
        await h.ViewModel.InitializeAsync();

        await h.ViewModel.DeleteAllCommand.ExecuteAsync(null);

        var confirm = Assert.Single(h.Messages.Confirms);
        Assert.Contains("Tools: setup.exe", confirm.Message);
        Assert.DoesNotContain("Plain", confirm.Message);
        Assert.Equal("Delete all folders", confirm.ConfirmText);
        Assert.Equal("Cancel", confirm.CancelText);
    }

    [Fact]
    public async Task The_confirmation_lists_ten_flagged_folders_then_the_remainder()
    {
        using var temp = new TempDirectory();
        var h = new CleanupHarness(temp);
        for (var i = 1; i <= 13; i++)
        {
            h.Folders.Add(CleanupHarness.Folder($"F{i:00}", "x.exe"));
        }

        await h.ViewModel.InitializeAsync();
        await h.ViewModel.DeleteAllCommand.ExecuteAsync(null);

        var message = Assert.Single(h.Messages.Confirms).Message;
        Assert.Contains("F10: x.exe", message);
        Assert.DoesNotContain("F11", message);
        Assert.Contains("+3 more folders", message);
    }

    [Fact]
    public async Task Confirming_deletes_every_listed_folder_including_unflagged_ones()
    {
        using var temp = new TempDirectory();
        var h = new CleanupHarness(temp);
        h.Messages.ConfirmResult = true;
        h.Folders.Add(CleanupHarness.Folder("Plain"));
        h.Folders.Add(CleanupHarness.Folder("Tools", "setup.exe"));
        await h.ViewModel.InitializeAsync();

        await h.ViewModel.DeleteAllCommand.ExecuteAsync(null);

        Assert.Equal(new[] { "Plain", "Tools" }, h.Deleted.Select(f => f.Name));
        Assert.Empty(h.ViewModel.Rows);
    }

    [Fact]
    public async Task Declining_deletes_nothing_and_keeps_the_list()
    {
        using var temp = new TempDirectory();
        var h = new CleanupHarness(temp);
        h.Messages.ConfirmResult = false;
        h.Folders.Add(CleanupHarness.Folder("Tools", "setup.exe"));
        await h.ViewModel.InitializeAsync();

        await h.ViewModel.DeleteAllCommand.ExecuteAsync(null);

        Assert.Empty(h.Deleted);
        Assert.Single(h.ViewModel.Rows);
        Assert.Single(h.FindCalls);
        Assert.True(h.ViewModel.CanDeleteAll);
        Assert.False(h.ViewModel.IsBusy);
    }

    [Fact]
    public async Task Controls_are_disabled_while_the_question_is_open_and_before_the_first_await()
    {
        using var temp = new TempDirectory();
        var h = new CleanupHarness(temp);
        h.Folders.Add(CleanupHarness.Folder("Tools", "setup.exe"));
        await h.ViewModel.InitializeAsync();
        var busyDuringQuestion = false;
        var canDeleteDuringQuestion = true;
        h.Messages.WhileConfirmOpen = () =>
        {
            busyDuringQuestion = h.ViewModel.IsBusy;
            canDeleteDuringQuestion = h.ViewModel.DeleteAllCommand.CanExecute(null);
        };

        var task = h.ViewModel.DeleteAllCommand.ExecuteAsync(null);
        await task;

        Assert.True(busyDuringQuestion);
        Assert.False(canDeleteDuringQuestion);
        Assert.False(h.ViewModel.IsBusy);
    }

    [Fact]
    public async Task Delete_all_is_disabled_synchronously_when_started_and_runs_off_the_calling_context()
    {
        using var temp = new TempDirectory();
        var gate = new ManualResetEventSlim();
        var started = new TaskCompletionSource();
        var h = new CleanupHarness(temp, delete: folders =>
        {
            started.SetResult();
            gate.Wait(TimeSpan.FromSeconds(10));
            return new CleanupResult(folders, Array.Empty<CleanupFailure>());
        });
        h.Folders.Add(CleanupHarness.Folder("A"));
        await h.ViewModel.InitializeAsync();

        var task = h.ViewModel.DeleteAllCommand.ExecuteAsync(null);

        Assert.True(h.ViewModel.IsBusy);
        Assert.False(h.ViewModel.DeleteAllCommand.CanExecute(null));
        await started.Task;
        gate.Set();
        await task;
        Assert.False(h.ViewModel.IsBusy);
    }

    [Fact]
    public async Task The_protected_set_comes_from_the_settings_and_null_means_the_defaults()
    {
        using var temp = new TempDirectory();
        var defaults = new CleanupHarness(temp);
        await defaults.ViewModel.InitializeAsync();
        Assert.Equal(MediaExtensions.DefaultProtectedExtensions, defaults.FindCalls.Single().Protected);

        using var temp2 = new TempDirectory();
        var custom = new CleanupHarness(temp2);
        custom.Settings.Settings.CleanupProtectedExtensions = new[] { ".PDF", "txt" };
        await custom.ViewModel.InitializeAsync();
        Assert.Equal(new[] { "pdf", "txt" }, custom.FindCalls.Single().Protected);
    }

    [Fact]
    public async Task A_list_saved_through_the_settings_view_model_is_the_list_the_search_receives()
    {
        using var temp = new TempDirectory();
        var h = new CleanupHarness(temp);
        var settingsVm = new SettingsViewModel(h.Settings, h.Localization, h.Messages, _ => true);
        settingsVm.ProtectedExtensionsText = ".PDF, txt";

        await settingsVm.ApplyExtensionsCommand.ExecuteAsync(null);
        await h.ViewModel.InitializeAsync();

        Assert.Equal(new[] { "pdf", "txt" }, h.FindCalls.Single().Protected);
    }

    [Fact]
    public async Task Cancel_requests_the_window_to_close()
    {
        using var temp = new TempDirectory();
        var h = new CleanupHarness(temp);
        var closed = 0;
        h.ViewModel.CloseRequested += (_, _) => closed++;

        h.ViewModel.CancelCommand.Execute(null);

        Assert.Equal(1, closed);
        await Task.CompletedTask;
    }
}
