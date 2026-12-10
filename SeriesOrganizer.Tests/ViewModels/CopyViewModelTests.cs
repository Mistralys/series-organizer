using SeriesOrganizer.Core.Copying;
using SeriesOrganizer.Tests.TestSupport;

namespace SeriesOrganizer.Tests.ViewModels;

[Collection("Localization")]
public class CopyViewModelTests
{
    [Fact]
    public void A_stored_copy_to_folder_that_no_longer_exists_is_cleared_and_persisted()
    {
        using var temp = new TempDirectory();
        var h = new CopyHarness(temp, copyTo: Path.Combine(temp.Path, "gone"));

        Assert.Equal(string.Empty, h.ViewModel.CopyToFolder);
        Assert.False(h.ViewModel.CopyCommand.CanExecute(null));
        Assert.Null(new SeriesOrganizer.Core.Storage.SettingsStore(h.Paths).Settings.LastCopyToFolder);
    }

    [Fact]
    public void An_existing_stored_copy_to_folder_is_kept()
    {
        using var temp = new TempDirectory();
        var h = new CopyHarness(temp, copyTo: temp.Path);

        Assert.Equal(temp.Path, h.ViewModel.CopyToFolder);
        Assert.True(h.ViewModel.CopyCommand.CanExecute(null));
        Assert.Equal("/lib", h.ViewModel.FromFolder);
    }

    [Fact]
    public async Task Browse_stores_the_chosen_folder_immediately_and_a_cancelled_picker_keeps_it()
    {
        using var temp = new TempDirectory();
        var h = new CopyHarness(temp);
        h.Picker.Results.Enqueue("/dest");
        h.Picker.Results.Enqueue(null);

        await h.ViewModel.BrowseCommand.ExecuteAsync(null);
        Assert.Equal("/dest", h.ViewModel.CopyToFolder);
        Assert.Equal("/dest", new SeriesOrganizer.Core.Storage.SettingsStore(h.Paths).Settings.LastCopyToFolder);

        await h.ViewModel.BrowseCommand.ExecuteAsync(null);
        Assert.Equal("/dest", h.ViewModel.CopyToFolder);
        Assert.Equal("/dest", h.Picker.Requests[1].Start);
    }

    [Fact]
    public async Task Copy_reports_copied_skipped_and_failed_counts()
    {
        using var temp = new TempDirectory();
        var h = new CopyHarness(temp, copyTo: temp.Path, copy: (s, d, p, t) =>
            new CopyResult(CopyIssueCode.None, 3, 2, 99, new[] { new CopyError("/lib/a.mkv", "denied") }));

        await h.ViewModel.CopyCommand.ExecuteAsync(null);

        Assert.Contains("3 copied, 2 skipped, 1 failed", h.ViewModel.StatusText);
        Assert.Contains("/lib/a.mkv: denied", h.ViewModel.StatusText);
        Assert.False(h.ViewModel.IsRunning);
        Assert.Equal(100, h.ViewModel.ProgressValue);
        Assert.NotNull(h.ViewModel.LastResult);
    }

    [Fact]
    public async Task A_rejected_copy_shows_the_localized_reason()
    {
        using var temp = new TempDirectory();
        var h = new CopyHarness(temp, copyTo: temp.Path, copy: (s, d, p, t) =>
            new CopyResult(CopyIssueCode.SourceNotFound, 0, 0, 0, Array.Empty<CopyError>()));

        await h.ViewModel.CopyCommand.ExecuteAsync(null);

        Assert.Equal("The library folder does not exist.", h.ViewModel.StatusText);
    }

    [Fact]
    public async Task Progress_reaches_the_view_model()
    {
        using var temp = new TempDirectory();
        var seen = new List<(string File, int Done, int Total, long Bytes, double Value)>();
        CopyHarness? h = null;
        h = new CopyHarness(temp, copyTo: temp.Path, copy: (s, d, p, t) =>
        {
            p.Report(new CopyProgress("/lib/a.mkv", 1, 4, 1024, 4096));
            seen.Add((h!.ViewModel.CurrentFile, h.ViewModel.FilesDone, h.ViewModel.FilesTotal, h.ViewModel.BytesDone, h.ViewModel.ProgressValue));
            return new CopyResult(CopyIssueCode.None, 1, 0, 1024, Array.Empty<CopyError>());
        });

        await h.ViewModel.CopyCommand.ExecuteAsync(null);

        var entry = Assert.Single(seen);
        Assert.Equal(("/lib/a.mkv", 1, 4, 1024L, 25d), entry);
    }

    [Fact]
    public async Task The_progress_text_shows_file_counts_and_sizes()
    {
        using var temp = new TempDirectory();
        string? text = null;
        CopyHarness? h = null;
        h = new CopyHarness(temp, copyTo: temp.Path, copy: (s, d, p, t) =>
        {
            p.Report(new CopyProgress("/lib/a.mkv", 1, 4, 1024, 2L * 1024 * 1024));
            text = h!.ViewModel.ProgressText;
            return new CopyResult(CopyIssueCode.None, 1, 0, 0, Array.Empty<CopyError>());
        });

        await h.ViewModel.CopyCommand.ExecuteAsync(null);

        Assert.Equal("1 of 4 files (1 KB of 2 MB)", text);
    }

    [Fact]
    public async Task The_copy_runs_off_the_calling_thread()
    {
        using var temp = new TempDirectory();
        var callerThread = Environment.CurrentManagedThreadId;
        var copyThread = -1;
        var h = new CopyHarness(temp, copyTo: temp.Path, copy: (s, d, p, t) =>
        {
            copyThread = Environment.CurrentManagedThreadId;
            return new CopyResult(CopyIssueCode.None, 0, 0, 0, Array.Empty<CopyError>());
        });

        // Blocking keeps the calling thread occupied, so the pool cannot hand it the copy work.
#pragma warning disable xUnit1031
        h.ViewModel.CopyCommand.ExecuteAsync(null).GetAwaiter().GetResult();
#pragma warning restore xUnit1031

        Assert.NotEqual(-1, copyThread);
        Assert.NotEqual(callerThread, copyThread);
    }

    [Fact]
    public async Task Copy_becomes_cancel_while_running_cancels_and_a_second_run_is_rejected()
    {
        using var temp = new TempDirectory();
        var started = new ManualResetEventSlim();
        var calls = 0;
        var h = new CopyHarness(temp, copyTo: temp.Path, copy: (s, d, p, t) =>
        {
            Interlocked.Increment(ref calls);
            started.Set();
            t.WaitHandle.WaitOne(TimeSpan.FromSeconds(10));
            t.ThrowIfCancellationRequested();
            return new CopyResult(CopyIssueCode.None, 0, 0, 0, Array.Empty<CopyError>());
        });

        Assert.Equal("Copy now", h.ViewModel.CopyButtonText);
        var first = h.ViewModel.CopyCommand.ExecuteAsync(null);

        // Disabled synchronously, before the first await completes.
        Assert.True(h.ViewModel.IsRunning);
        Assert.False(h.ViewModel.IsEditable);
        Assert.False(h.ViewModel.BrowseCommand.CanExecute(null));
        Assert.Equal("Cancel", h.ViewModel.CopyButtonText);
        Assert.True(started.Wait(TimeSpan.FromSeconds(10), TestContext.Current.CancellationToken));

        await h.ViewModel.CopyCommand.ExecuteAsync(null); // second invocation cancels instead of starting a run
        await first;

        Assert.Equal(1, calls);
        Assert.Equal("Copy cancelled.", h.ViewModel.StatusText);
        Assert.Null(h.ViewModel.LastResult);
        Assert.False(h.ViewModel.IsRunning);
        Assert.Equal("Copy now", h.ViewModel.CopyButtonText);
    }

    [Fact]
    public async Task Disposing_cancels_a_running_copy()
    {
        using var temp = new TempDirectory();
        var started = new ManualResetEventSlim();
        var h = new CopyHarness(temp, copyTo: temp.Path, copy: (s, d, p, t) =>
        {
            started.Set();
            t.WaitHandle.WaitOne(TimeSpan.FromSeconds(10));
            t.ThrowIfCancellationRequested();
            return new CopyResult(CopyIssueCode.None, 0, 0, 0, Array.Empty<CopyError>());
        });

        var run = h.ViewModel.CopyCommand.ExecuteAsync(null);
        Assert.True(started.Wait(TimeSpan.FromSeconds(10), TestContext.Current.CancellationToken));
        h.ViewModel.Dispose();
        await run;

        Assert.Equal("Copy cancelled.", h.ViewModel.StatusText);
    }

    [Fact]
    public async Task An_unexpected_copier_exception_is_reported_not_thrown()
    {
        using var temp = new TempDirectory();
        var h = new CopyHarness(temp, copyTo: temp.Path, copy: (s, d, p, t) => throw new InvalidOperationException("boom"));

        await h.ViewModel.CopyCommand.ExecuteAsync(null);

        Assert.Equal("The copy failed: boom", h.ViewModel.StatusText);
        Assert.False(h.ViewModel.IsRunning);
    }

    [Fact]
    public void Close_raises_the_close_request()
    {
        using var temp = new TempDirectory();
        var h = new CopyHarness(temp);
        var raised = 0;
        h.ViewModel.CloseRequested += (_, _) => raised++;

        h.ViewModel.CloseCommand.Execute(null);

        Assert.Equal(1, raised);
    }
}
