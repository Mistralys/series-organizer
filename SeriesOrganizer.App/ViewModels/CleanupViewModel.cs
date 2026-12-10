using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.Input;
using SeriesOrganizer.App.Localization;
using SeriesOrganizer.App.Services;
using SeriesOrganizer.Core.Cleanup;
using SeriesOrganizer.Core.Media;
using SeriesOrganizer.Core.Models;
using SeriesOrganizer.Core.Storage;

namespace SeriesOrganizer.App.ViewModels;

/// <summary>One row of the Cleanup list.</summary>
public sealed class CleanupRow
{
    private const int MaxNoteFiles = 3;

    public CleanupRow(EmptyFolder folder, LocalizationService localization)
    {
        Folder = folder;
        RelativePath = folder.RelativePath;
        Note = BuildNote(folder, localization);
    }

    public EmptyFolder Folder { get; }

    public string RelativePath { get; }

    /// <summary>The first protected file names and "+N more"; empty for folders without protected files.</summary>
    public string Note { get; }

    internal static string BuildNote(EmptyFolder folder, LocalizationService localization)
    {
        var files = folder.ProtectedFiles;
        if (files.Count == 0)
        {
            return string.Empty;
        }

        var note = string.Join(", ", files.Take(MaxNoteFiles));
        if (files.Count > MaxNoteFiles)
        {
            note += ", " + localization.Format("Cleanup_Note_More", files.Count - MaxNoteFiles);
        }

        return note;
    }
}

/// <summary>
/// The modal Cleanup window: lists the empty folders below the last root folder and deletes them. The search and
/// the deletion run off the UI thread. Folders holding protected files are flagged; deleting while any is listed
/// needs one confirmation. Free of Avalonia types.
/// </summary>
public sealed class CleanupViewModel : ViewModelBase, IDisposable
{
    private const int MaxListedFolders = 10;
    private const int MaxListedFailures = 5;

    /// <summary>Finds empty folders; defaults to <see cref="FolderCleaner.FindEmptyFolders"/>. A seam for tests.</summary>
    internal delegate IReadOnlyList<EmptyFolder> FindFunc(string root, IEnumerable<string> protectedExtensions, CancellationToken cancellationToken);

    /// <summary>Deletes folders; defaults to <see cref="FolderCleaner.Delete"/>. A seam for tests.</summary>
    internal delegate CleanupResult DeleteFunc(IEnumerable<EmptyFolder> folders);

    private readonly SettingsStore settings;
    private readonly LocalizationService localization;
    private readonly IMessageService messages;
    private readonly FindFunc find;
    private readonly DeleteFunc delete;
    private readonly CancellationTokenSource lifetime = new();

    private bool isBusy;
    private bool initialized;
    private string statusText = string.Empty;

    public CleanupViewModel(AppServices services)
        : this(RequireServices(services).Settings, services.Localization, services.Messages)
    {
    }

    internal CleanupViewModel(SettingsStore settings, LocalizationService localization, IMessageService messages,
        FindFunc? find = null, DeleteFunc? delete = null)
    {
        ArgumentNullException.ThrowIfNull(settings);
        ArgumentNullException.ThrowIfNull(localization);
        ArgumentNullException.ThrowIfNull(messages);

        this.settings = settings;
        this.localization = localization;
        this.messages = messages;
        this.find = find ?? FolderCleaner.FindEmptyFolders;
        this.delete = delete ?? FolderCleaner.Delete;

        DeleteAllCommand = new AsyncRelayCommand(DeleteAllAsync, () => CanDeleteAll);
        CancelCommand = new RelayCommand(() => CloseRequested?.Invoke(this, EventArgs.Empty));
    }

    /// <summary>Raised when the window should close.</summary>
    public event EventHandler? CloseRequested;

    public ObservableCollection<CleanupRow> Rows { get; } = new();

    public IAsyncRelayCommand DeleteAllCommand { get; }

    public IRelayCommand CancelCommand { get; }

    /// <summary>True while searching, deleting or asking; set before the first await of each path.</summary>
    public bool IsBusy
    {
        get => isBusy;
        private set
        {
            if (SetProperty(ref isBusy, value))
            {
                OnPropertyChanged(nameof(CanDeleteAll));
                DeleteAllCommand.NotifyCanExecuteChanged();
            }
        }
    }

    public bool CanDeleteAll => !IsBusy && Rows.Count > 0;

    /// <summary>The localized progress or result line.</summary>
    public string StatusText
    {
        get => statusText;
        private set => SetProperty(ref statusText, value);
    }

    /// <summary>Searches the last root folder for empty folders. Runs once; call when the window opens.</summary>
    public async Task InitializeAsync()
    {
        if (initialized)
        {
            return;
        }

        initialized = true;
        IsBusy = true;
        try
        {
            var found = await LoadAsync();
            StatusText = DescribeFound(found);
        }
        finally
        {
            IsBusy = false;
        }
    }

    public void Dispose() => lifetime.Cancel();

    private static AppServices RequireServices(AppServices services)
    {
        ArgumentNullException.ThrowIfNull(services);

        return services;
    }

    private string DescribeFound(int count) =>
        settings.Settings.LastRootFolder is { Length: > 0 }
            ? count == 0
                ? localization.Format("Cleanup_Status_None")
                : localization.FormatPlural("Cleanup_Status_Found", count, count)
            : localization.Format("Cleanup_Status_NoRoot");

    /// <summary>Replaces the rows with a fresh search; returns the number of folders found.</summary>
    private async Task<int> LoadAsync()
    {
        StatusText = localization.Format("Cleanup_Status_Searching");

        var root = settings.Settings.LastRootFolder;
        IReadOnlyList<EmptyFolder> folders = Array.Empty<EmptyFolder>();
        if (!string.IsNullOrWhiteSpace(root))
        {
            var protectedExtensions = settings.Settings.CleanupProtectedExtensions ?? MediaExtensions.DefaultProtectedExtensions;
            var token = lifetime.Token;
            try
            {
                folders = await Task.Run(() => find(root, protectedExtensions, token), token);
            }
            catch (OperationCanceledException)
            {
                return Rows.Count;
            }
        }

        Rows.Clear();
        foreach (var folder in folders)
        {
            Rows.Add(new CleanupRow(folder, localization));
        }

        OnPropertyChanged(nameof(CanDeleteAll));
        return Rows.Count;
    }

    private async Task DeleteAllAsync()
    {
        if (!CanDeleteAll)
        {
            return;
        }

        IsBusy = true;
        try
        {
            var folders = Rows.Select(r => r.Folder).ToList();
            var flagged = folders.Where(f => f.ProtectedCount > 0).ToList();

            if (flagged.Count > 0 && !await ConfirmAsync(flagged))
            {
                return;
            }

            StatusText = localization.Format("Cleanup_Status_Deleting");
            var result = await Task.Run(() => delete(folders));
            await LoadAsync();
            StatusText = DescribeResult(result);
        }
        finally
        {
            IsBusy = false;
        }
    }

    private Task<bool> ConfirmAsync(IReadOnlyList<EmptyFolder> flagged)
    {
        var lines = flagged
            .Take(MaxListedFolders)
            .Select(f => localization.Format("Cleanup_Confirm_Folder", f.RelativePath, CleanupRow.BuildNote(f, localization)))
            .ToList();
        if (flagged.Count > MaxListedFolders)
        {
            lines.Add(localization.Format("Cleanup_Confirm_MoreFolders", flagged.Count - MaxListedFolders));
        }

        return messages.ConfirmAsync(
            localization.Format("Cleanup_Confirm_Title"),
            localization.Format("Cleanup_Confirm_Message", string.Join(Environment.NewLine, lines)),
            localization.Format("Cleanup_Confirm_Delete"),
            localization.Format("Common_Cancel"));
    }

    private string DescribeResult(CleanupResult result)
    {
        var parts = new List<string>
        {
            localization.FormatPlural("Cleanup_Result_Deleted", result.Deleted.Count, result.Deleted.Count)
        };

        parts.AddRange(result.Failed.Take(MaxListedFailures)
            .Select(f => localization.Format("Cleanup_Result_Failed", f.Folder.RelativePath, f.Error)));
        if (result.Failed.Count > MaxListedFailures)
        {
            parts.Add(localization.Format("Cleanup_Result_FailedMore", result.Failed.Count - MaxListedFailures));
        }

        return string.Join(" ", parts);
    }
}
