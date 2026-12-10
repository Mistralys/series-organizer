using CommunityToolkit.Mvvm.Input;
using SeriesOrganizer.App.Localization;
using SeriesOrganizer.App.Services;
using SeriesOrganizer.Core.Copying;
using SeriesOrganizer.Core.Storage;

namespace SeriesOrganizer.App.ViewModels;

/// <summary>
/// The modal Copy window: mirrors the target library into a chosen folder with <see cref="LibraryCopier"/>, off the
/// UI thread, with progress and cancellation. The one action command copies, and cancels while a copy runs.
/// Free of Avalonia types.
/// </summary>
public sealed class CopyViewModel : ViewModelBase, IDisposable
{
    private const int MaxListedErrors = 5;

    /// <summary>Runs the copy; defaults to <see cref="LibraryCopier.Copy"/>. A seam for tests.</summary>
    internal delegate CopyResult CopyFunc(string? source, string? destination, IProgress<CopyProgress> progress, CancellationToken cancellationToken);

    private readonly SettingsStore settings;
    private readonly LocalizationService localization;
    private readonly IFolderPicker folderPicker;
    private readonly CopyFunc copy;
    private readonly Func<Action<CopyProgress>, IProgress<CopyProgress>> createProgress;
    private readonly CancellationTokenSource lifetime = new();

    private CancellationTokenSource? run;
    private bool isRunning;
    private string copyToFolder;
    private string statusText = string.Empty;
    private string currentFile = string.Empty;
    private string progressText = string.Empty;
    private double progressValue;

    public CopyViewModel(AppServices services)
        : this(RequireServices(services).Settings, services.Localization, services.FolderPicker)
    {
    }

    /// <param name="copy">Replaces the real copier in tests.</param>
    /// <param name="createProgress">
    /// Wraps the progress handler; defaults to <see cref="Progress{T}"/>, which posts to the creating thread's
    /// synchronization context (the UI thread). A seam for tests.
    /// </param>
    internal CopyViewModel(SettingsStore settings, LocalizationService localization, IFolderPicker folderPicker,
        CopyFunc? copy = null, Func<Action<CopyProgress>, IProgress<CopyProgress>>? createProgress = null)
    {
        ArgumentNullException.ThrowIfNull(settings);
        ArgumentNullException.ThrowIfNull(localization);
        ArgumentNullException.ThrowIfNull(folderPicker);

        this.settings = settings;
        this.localization = localization;
        this.folderPicker = folderPicker;
        this.copy = copy ?? ((s, d, p, t) => LibraryCopier.Copy(s, d, p, t));
        this.createProgress = createProgress ?? (handler => new Progress<CopyProgress>(handler));

        var stored = settings.Settings.LastCopyToFolder ?? string.Empty;
        if (stored.Length > 0 && !Directory.Exists(stored))
        {
            stored = string.Empty;
            settings.Settings.LastCopyToFolder = null;
            settings.Save();
        }

        copyToFolder = stored;

        BrowseCommand = new AsyncRelayCommand(BrowseAsync, () => !IsRunning);
        // Concurrent execution stays allowed so the same command can be invoked again to cancel.
        CopyCommand = new AsyncRelayCommand(CopyOrCancelAsync, () => IsRunning || CopyToFolder.Length > 0,
            AsyncRelayCommandOptions.AllowConcurrentExecutions);
        CloseCommand = new RelayCommand(() => CloseRequested?.Invoke(this, EventArgs.Empty));
    }

    /// <summary>Raised when the window should close.</summary>
    public event EventHandler? CloseRequested;

    public IAsyncRelayCommand BrowseCommand { get; }

    /// <summary>Starts the copy; while one runs, cancels it.</summary>
    public IAsyncRelayCommand CopyCommand { get; }

    public IRelayCommand CloseCommand { get; }

    /// <summary>The library folder being copied (the target folder of the Main window); read-only here.</summary>
    public string FromFolder => settings.Settings.LastTargetFolder ?? string.Empty;

    /// <summary>The destination folder; persisted as soon as it changes.</summary>
    public string CopyToFolder
    {
        get => copyToFolder;
        set
        {
            value ??= string.Empty;
            if (IsRunning || !SetProperty(ref copyToFolder, value))
            {
                return;
            }

            settings.Settings.LastCopyToFolder = value.Length > 0 ? value : null;
            settings.Save();
            CopyCommand.NotifyCanExecuteChanged();
        }
    }

    /// <summary>True from the moment a copy starts (set before its first await) until it ends.</summary>
    public bool IsRunning
    {
        get => isRunning;
        private set
        {
            if (SetProperty(ref isRunning, value))
            {
                OnPropertyChanged(nameof(IsEditable));
                OnPropertyChanged(nameof(CopyButtonText));
                BrowseCommand.NotifyCanExecuteChanged();
                CopyCommand.NotifyCanExecuteChanged();
            }
        }
    }

    /// <summary>False while copying, so the folders cannot change under the running copy.</summary>
    public bool IsEditable => !IsRunning;

    /// <summary>"Copy now", or "Cancel" while a copy runs.</summary>
    public string CopyButtonText => localization.Format(IsRunning ? "Common_Cancel" : "Copy_Now");

    /// <summary>The localized status or result line.</summary>
    public string StatusText
    {
        get => statusText;
        private set => SetProperty(ref statusText, value);
    }

    /// <summary>Full path of the file most recently handled.</summary>
    public string CurrentFile
    {
        get => currentFile;
        private set => SetProperty(ref currentFile, value);
    }

    /// <summary>"x of y files (a of b)" for the latest progress report.</summary>
    public string ProgressText
    {
        get => progressText;
        private set => SetProperty(ref progressText, value);
    }

    /// <summary>Progress from 0 to 100, by bytes (by files when the total size is zero).</summary>
    public double ProgressValue
    {
        get => progressValue;
        private set => SetProperty(ref progressValue, value);
    }

    public int FilesDone { get; private set; }

    public int FilesTotal { get; private set; }

    public long BytesDone { get; private set; }

    public long BytesTotal { get; private set; }

    /// <summary>The result of the last finished copy; null before the first one or after a cancellation.</summary>
    public CopyResult? LastResult { get; private set; }

    /// <summary>Cancels a running copy. A no-op otherwise.</summary>
    public void CancelCopy() => run?.Cancel();

    /// <summary>Cancels a running copy; call when the window closes.</summary>
    public void Dispose()
    {
        lifetime.Cancel();
        run?.Cancel();
    }

    private static AppServices RequireServices(AppServices services)
    {
        ArgumentNullException.ThrowIfNull(services);

        return services;
    }

    private async Task BrowseAsync()
    {
        // A cancelled picker keeps the stored folder (deviation from the legacy app, which cleared it).
        var chosen = await folderPicker.PickFolderAsync(localization.Format("Copy_PickTitle"), CopyToFolder);
        if (chosen is not null)
        {
            CopyToFolder = chosen;
        }
    }

    private async Task CopyOrCancelAsync()
    {
        if (IsRunning)
        {
            CancelCopy();
            return;
        }

        if (CopyToFolder.Length == 0)
        {
            return;
        }

        IsRunning = true;
        using var cts = CancellationTokenSource.CreateLinkedTokenSource(lifetime.Token);
        run = cts;
        ResetProgress();
        StatusText = localization.Format("Copy_Status_Running");
        try
        {
            var source = FromFolder;
            var destination = CopyToFolder;
            var token = cts.Token;
            var progress = createProgress(OnProgress);
            var result = await Task.Run(() => copy(source, destination, progress, token));
            LastResult = result;
            StatusText = Describe(result);
        }
        catch (OperationCanceledException)
        {
            LastResult = null;
            StatusText = localization.Format("Copy_Status_Cancelled");
        }
        catch (Exception ex)
        {
            LastResult = null;
            StatusText = localization.Format("Copy_Status_Failed", ex.Message);
        }
        finally
        {
            run = null;
            IsRunning = false;
        }
    }

    private void ResetProgress()
    {
        LastResult = null;
        FilesDone = FilesTotal = 0;
        BytesDone = BytesTotal = 0;
        CurrentFile = string.Empty;
        ProgressText = string.Empty;
        ProgressValue = 0;
    }

    private void OnProgress(CopyProgress p)
    {
        if (!IsRunning)
        {
            return; // A late report posted after the copy ended must not overwrite the result.
        }

        FilesDone = p.FilesDone;
        FilesTotal = p.FilesTotal;
        BytesDone = p.BytesDone;
        BytesTotal = p.BytesTotal;
        CurrentFile = p.CurrentFile;
        ProgressValue = p.BytesTotal > 0
            ? 100d * p.BytesDone / p.BytesTotal
            : p.FilesTotal > 0 ? 100d * p.FilesDone / p.FilesTotal : 0;
        ProgressText = localization.Format("Copy_Progress", p.FilesDone, p.FilesTotal,
            FormatBytes(p.BytesDone), FormatBytes(p.BytesTotal));
    }

    private string Describe(CopyResult result)
    {
        if (result.Issue != CopyIssueCode.None)
        {
            return localization.Format($"Copy_Issue_{result.Issue}");
        }

        ProgressValue = 100;
        var lines = new List<string>
        {
            localization.Format("Copy_Result_Summary", result.CopiedFiles, result.SkippedFiles, result.Errors.Count)
        };

        lines.AddRange(result.Errors.Take(MaxListedErrors)
            .Select(e => localization.Format("Copy_Result_Error", e.Path, e.Message)));
        if (result.Errors.Count > MaxListedErrors)
        {
            lines.Add(localization.Format("Copy_Result_ErrorsMore", result.Errors.Count - MaxListedErrors));
        }

        return string.Join(Environment.NewLine, lines);
    }

    private static string FormatBytes(long bytes)
    {
        string[] units = { "B", "KB", "MB", "GB", "TB" };
        double value = bytes;
        var unit = 0;
        while (value >= 1024 && unit < units.Length - 1)
        {
            value /= 1024;
            unit++;
        }

        return unit == 0
            ? $"{bytes} B"
            : string.Format(System.Globalization.CultureInfo.InvariantCulture, "{0:0.#} {1}", value, units[unit]);
    }
}
