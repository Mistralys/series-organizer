using System.Globalization;
using CommunityToolkit.Mvvm.Input;
using SeriesOrganizer.App.Localization;
using SeriesOrganizer.App.Services;
using SeriesOrganizer.Core.Models;
using SeriesOrganizer.Core.Organizing;
using SeriesOrganizer.Core.Scanning;
using SeriesOrganizer.Core.Storage;

namespace SeriesOrganizer.App.ViewModels;

/// <summary>
/// The main window: root and target folder, scan, organize, the entry points to the copy, cleanup, series and
/// unrecognized windows, the results list, the status line and the menu commands. Free of Avalonia types; windows
/// and dialogs are reached through the service interfaces.
/// </summary>
public sealed class MainViewModel : ViewModelBase, IDisposable
{
    private const int MaxListedFailures = 5;

    /// <summary>Scans a folder; defaults to <see cref="EpisodeScanner.Scan"/>. A seam for tests.</summary>
    internal delegate ScanResult ScanFunc(string? rootFolder, IEnumerable<KnownSeries> series, int referenceYear, CancellationToken cancellationToken);

    /// <summary>Organizes episodes; defaults to <see cref="LibraryOrganizer.Organize"/>. A seam for tests.</summary>
    internal delegate OrganizeResult OrganizeFunc(IEnumerable<Episode> episodes, string targetFolder, IProgress<OrganizeProgress>? progress, CancellationToken cancellationToken);

    private readonly SettingsStore settings;
    private readonly SeriesRegistry registry;
    private readonly LocalizationService localization;
    private readonly IFolderPicker folderPicker;
    private readonly IMessageService messages;
    private readonly IWindowService windows;
    private readonly IPlatformInfo platform;
    private readonly IDesktopIntegration desktop;
    private readonly ScanFunc scan;
    private readonly OrganizeFunc organize;
    private readonly Func<DateTime> clock;

    private string rootFolder;
    private string targetFolder;
    private bool isBusy;
    private bool scanned;
    private bool registryChanged;
    private bool startupChecked;
    private bool reportProgress;
    private IReadOnlyList<Episode> episodes = Array.Empty<Episode>();
    private IReadOnlyList<string> unrecognized = Array.Empty<string>();
    private Func<string> status;

    public MainViewModel(AppServices services)
        : this(RequireServices(services).Settings, services.Registry, services.Localization, services.FolderPicker,
            services.Messages, services.Windows, services.Platform, services.DesktopIntegration)
    {
    }

    /// <summary>The test seam: every collaborator is injected, including the scan/organize engines and the clock.</summary>
    internal MainViewModel(
        SettingsStore settings,
        SeriesRegistry registry,
        LocalizationService localization,
        IFolderPicker folderPicker,
        IMessageService messages,
        IWindowService windows,
        IPlatformInfo platform,
        IDesktopIntegration desktop,
        ScanFunc? scan = null,
        OrganizeFunc? organize = null,
        Func<DateTime>? clock = null)
    {
        ArgumentNullException.ThrowIfNull(settings);
        ArgumentNullException.ThrowIfNull(registry);
        ArgumentNullException.ThrowIfNull(localization);
        ArgumentNullException.ThrowIfNull(folderPicker);
        ArgumentNullException.ThrowIfNull(messages);
        ArgumentNullException.ThrowIfNull(windows);
        ArgumentNullException.ThrowIfNull(platform);
        ArgumentNullException.ThrowIfNull(desktop);

        this.settings = settings;
        this.registry = registry;
        this.localization = localization;
        this.folderPicker = folderPicker;
        this.messages = messages;
        this.windows = windows;
        this.platform = platform;
        this.desktop = desktop;
        this.scan = scan ?? EpisodeScanner.Scan;
        this.organize = organize ?? LibraryOrganizer.Organize;
        this.clock = clock ?? (() => DateTime.Now);

        rootFolder = settings.Settings.LastRootFolder ?? string.Empty;
        targetFolder = settings.Settings.LastTargetFolder ?? string.Empty;
        status = () => this.localization.Format("Status_Ready");

        ScanCommand = new AsyncRelayCommand(ScanAsync, () => CanScan);
        OrganizeCommand = new AsyncRelayCommand(OrganizeAsync, () => CanOrganize);
        CopyCommand = new AsyncRelayCommand(CopyAsync, () => CanCopy);
        CleanupCommand = new AsyncRelayCommand(CleanupAsync, () => CanCleanup);
        ShowUnrecognizedCommand = new AsyncRelayCommand(ShowUnrecognizedAsync, () => CanShowUnrecognized);
        BrowseRootCommand = new AsyncRelayCommand(BrowseRootAsync, () => !IsBusy);
        BrowseTargetCommand = new AsyncRelayCommand(BrowseTargetAsync, () => !IsBusy);
        ManageSeriesCommand = new AsyncRelayCommand(ManageSeriesAsync, () => !IsBusy);
        SettingsCommand = new AsyncRelayCommand(SettingsAsync, () => !IsBusy);
        RegisterAppCommand = new AsyncRelayCommand(RegisterAppAsync, () => CanRegisterApp);
        UnregisterAppCommand = new AsyncRelayCommand(UnregisterAppAsync, () => CanUnregisterApp);
        ExitCommand = new RelayCommand(windows.CloseMainWindow);

        registry.Changed += OnRegistryChanged;
        localization.PropertyChanged += OnLanguageChanged;
    }

    public IAsyncRelayCommand ScanCommand { get; }

    public IAsyncRelayCommand OrganizeCommand { get; }

    public IAsyncRelayCommand CopyCommand { get; }

    public IAsyncRelayCommand CleanupCommand { get; }

    public IAsyncRelayCommand ShowUnrecognizedCommand { get; }

    public IAsyncRelayCommand BrowseRootCommand { get; }

    public IAsyncRelayCommand BrowseTargetCommand { get; }

    public IAsyncRelayCommand ManageSeriesCommand { get; }

    /// <summary>Opens the modal Settings window.</summary>
    public IAsyncRelayCommand SettingsCommand { get; }

    /// <summary>Creates or refreshes the desktop launcher entry (Setup menu).</summary>
    public IAsyncRelayCommand RegisterAppCommand { get; }

    /// <summary>Removes the desktop launcher entry (Setup menu); only available while one exists.</summary>
    public IAsyncRelayCommand UnregisterAppCommand { get; }

    /// <summary>Closes the main window through <see cref="IWindowService"/>.</summary>
    public IRelayCommand ExitCommand { get; }

    /// <summary>Whether the Setup menu is shown: only where desktop registration is supported (Linux, not sandboxed).</summary>
    public bool ShowSetupMenu => desktop.IsSupported;

    private bool CanRegisterApp => !IsBusy && desktop.IsSupported;

    private bool CanUnregisterApp => !IsBusy && desktop.IsRegistered;

    /// <summary>False on macOS, where the generated application menu already provides Quit.</summary>
    public bool ShowExitMenuItem => !platform.IsMacOS;

    /// <summary>The folder scanned for episodes; every change is persisted immediately. Never null.</summary>
    public string RootFolder
    {
        get => rootFolder;
        set
        {
            value ??= string.Empty;
            if (!SetProperty(ref rootFolder, value))
            {
                return;
            }

            settings.Settings.LastRootFolder = value;
            settings.Save();
            RefreshCommands();
        }
    }

    /// <summary>The library folder episodes are organized into; every change is persisted immediately. Never null.</summary>
    public string TargetFolder
    {
        get => targetFolder;
        set
        {
            value ??= string.Empty;
            if (!SetProperty(ref targetFolder, value))
            {
                return;
            }

            settings.Settings.LastTargetFolder = value;
            settings.Save();
            RefreshCommands();
        }
    }

    /// <summary>True while a scan or organize run is in progress; set before the run's first await.</summary>
    public bool IsBusy
    {
        get => isBusy;
        private set
        {
            if (SetProperty(ref isBusy, value))
            {
                RefreshCommands();
            }
        }
    }

    /// <summary>The recognised episodes of the last scan.</summary>
    public IReadOnlyList<Episode> Episodes => episodes;

    /// <summary>The localized status line; recomputed when the language changes.</summary>
    public string StatusText => status();

    public bool CanScan => !IsBusy && RootFolder.Length > 0;

    public bool CanShowUnrecognized => !IsBusy && scanned && unrecognized.Count > 0;

    public bool CanOrganize => !IsBusy && scanned && episodes.Count > 0 && TargetFolder.Length > 0;

    public bool CanCopy => !IsBusy && TargetFolder.Length > 0;

    public bool CanCleanup => !IsBusy && RootFolder.Length > 0;

    /// <summary>
    /// Reports a settings or series file that loaded with an issue. Call once when the window opens.
    /// </summary>
    public async Task InitializeAsync()
    {
        if (startupChecked)
        {
            return;
        }

        startupChecked = true;

        var warnings = new List<string>();
        AddWarning(warnings, settings.LoadIssue, localization.Format("Startup_Settings_Corrupt"), localization.Format("Startup_Settings_Unreadable"));
        AddWarning(warnings, registry.LoadIssue, localization.Format("Startup_Series_Corrupt"), localization.Format("Startup_Series_Unreadable"));

        if (warnings.Count > 0)
        {
            await messages.ShowAsync(
                localization.Format("Startup_Warning_Title"),
                string.Join(Environment.NewLine + Environment.NewLine, warnings),
                localization.Format("Common_Ok"));
        }
    }

    public void Dispose()
    {
        registry.Changed -= OnRegistryChanged;
        localization.PropertyChanged -= OnLanguageChanged;
    }

    private static AppServices RequireServices(AppServices services)
    {
        ArgumentNullException.ThrowIfNull(services);

        return services;
    }

    private static void AddWarning(List<string> warnings, LoadIssue issue, string corrupt, string unreadable)
    {
        switch (issue)
        {
            case LoadIssue.Corrupt:
                warnings.Add(corrupt);
                break;
            case LoadIssue.Unreadable:
                warnings.Add(unreadable);
                break;
        }
    }

    private async Task BrowseRootAsync()
    {
        // A cancelled picker keeps the saved folder (deviation from the legacy app, which cleared it).
        var chosen = await folderPicker.PickFolderAsync(localization.Format("Main_RootFolder"), RootFolder);
        if (chosen is not null)
        {
            RootFolder = chosen;
        }
    }

    private async Task BrowseTargetAsync()
    {
        var chosen = await folderPicker.PickFolderAsync(localization.Format("Main_TargetFolder"), TargetFolder);
        if (chosen is not null)
        {
            TargetFolder = chosen;
        }
    }

    private async Task ScanAsync()
    {
        if (!CanScan)
        {
            return;
        }

        IsBusy = true;
        try
        {
            await ScanCoreAsync();
        }
        finally
        {
            IsBusy = false;
        }
    }

    /// <summary>The scan itself; the caller owns the busy state.</summary>
    private async Task ScanCoreAsync()
    {
        var root = RootFolder;
        var knownSeries = registry.Series.ToList();
        var year = clock().Year;

        SetStatus(() => localization.Format("Status_Scanning"));
        ClearResults();

        var result = await Task.Run(() => scan(root, knownSeries, year, CancellationToken.None));

        var fatal = result.Issues.FirstOrDefault(i => i.Code != ScanIssueCode.EnumerationFailed);
        if (fatal is null)
        {
            episodes = result.Episodes;
            unrecognized = result.UnrecognizedFiles;
            scanned = true;

            var completedAt = clock().ToString("H:mm:ss", CultureInfo.InvariantCulture);
            var episodeCount = result.Episodes.Count;
            var unrecognizedCount = result.UnrecognizedFiles.Count;
            SetStatus(() => BuildScanStatus(completedAt, episodeCount, root, unrecognizedCount));
        }
        else
        {
            SetStatus(() => localization.Format("Status_Ready"));
        }

        OnPropertyChanged(nameof(Episodes));
        RefreshCommands();

        foreach (var issue in result.Issues)
        {
            await messages.ShowAsync(
                localization.Format("Scan_Issue_Title"),
                DescribeIssue(issue),
                localization.Format("Common_Ok"));
        }
    }

    private string BuildScanStatus(string completedAt, int episodeCount, string root, int unrecognizedCount)
    {
        var text = localization.Format("Status_ScanCompleted", completedAt)
                   + " " + localization.FormatPlural("Status_EpisodesFound", episodeCount, episodeCount, root);

        if (unrecognizedCount > 0)
        {
            text += " " + localization.FormatPlural("Status_UnrecognizedFiles", unrecognizedCount, unrecognizedCount);
        }

        return text;
    }

    private string DescribeIssue(ScanIssue issue) => issue.Code switch
    {
        ScanIssueCode.RootFolderNotSpecified => localization.Format("Scan_Issue_RootNotSpecified"),
        ScanIssueCode.RootFolderNotFound => localization.Format("Scan_Issue_RootNotFound", issue.Path),
        _ => localization.Format("Scan_Issue_EnumerationFailed", issue.Detail ?? issue.Path)
    };

    private async Task OrganizeAsync()
    {
        if (!CanOrganize)
        {
            return;
        }

        IsBusy = true;
        try
        {
            var toMove = episodes.ToList();
            var target = TargetFolder;

            reportProgress = true;
            var progress = new Progress<OrganizeProgress>(p =>
            {
                if (reportProgress)
                {
                    SetStatus(() => localization.Format("Status_Organizing", p.Processed, p.Total));
                }
            });

            OrganizeResult result;
            try
            {
                result = await Task.Run(() => organize(toMove, target, progress, CancellationToken.None));
            }
            finally
            {
                reportProgress = false;
            }

            // The run reports and continues past single failures (deviation from the legacy app).
            await messages.ShowAsync(
                localization.Format("Organize_Title"),
                BuildSummary(result),
                localization.Format("Common_Ok"));

            if (RootFolder.Length > 0)
            {
                await ScanCoreAsync();
            }
            else
            {
                ClearResults();
                SetStatus(() => localization.Format("Status_Ready"));
            }
        }
        finally
        {
            IsBusy = false;
        }
    }

    private string BuildSummary(OrganizeResult result)
    {
        var lines = new List<string>
        {
            localization.Format("Organize_Summary", result.MovedCount, result.SkippedCount, result.FailedCount)
        };

        lines.AddRange(result.Failed.Take(MaxListedFailures)
            .Select(f => localization.Format("Organize_FailedLine", Path.GetFileName(f.SourcePath), f.Error)));

        if (result.FailedCount > MaxListedFailures)
        {
            lines.Add(localization.Format("Organize_MoreFailed", result.FailedCount - MaxListedFailures));
        }

        return string.Join(Environment.NewLine, lines);
    }

    private Task CopyAsync() => CanCopy ? windows.ShowCopyAsync() : Task.CompletedTask;

    private Task CleanupAsync() => CanCleanup ? windows.ShowCleanupAsync() : Task.CompletedTask;

    private Task ShowUnrecognizedAsync() =>
        CanShowUnrecognized ? windows.ShowUnrecognizedAsync(unrecognized) : Task.CompletedTask;

    private async Task RegisterAppAsync()
    {
        if (!CanRegisterApp)
        {
            return;
        }

        var result = desktop.Register();
        UnregisterAppCommand.NotifyCanExecuteChanged();
        await messages.ShowAsync(
            localization.Format("Setup_Title"),
            result.Success
                ? localization.Format("Setup_Registered", result.EntryPath ?? string.Empty)
                : localization.Format("Setup_RegisterFailed", result.Error ?? string.Empty),
            localization.Format("Common_Ok"));
    }

    private async Task UnregisterAppAsync()
    {
        if (!CanUnregisterApp)
        {
            return;
        }

        var result = desktop.Unregister();
        UnregisterAppCommand.NotifyCanExecuteChanged();
        await messages.ShowAsync(
            localization.Format("Setup_Title"),
            result.Success
                ? localization.Format("Setup_Unregistered")
                : localization.Format("Setup_UnregisterFailed", result.Error ?? string.Empty),
            localization.Format("Common_Ok"));
    }

    private Task SettingsAsync() => IsBusy ? Task.CompletedTask : windows.ShowSettingsAsync();

    private async Task ManageSeriesAsync()
    {
        if (IsBusy)
        {
            return;
        }

        await windows.ShowSeriesAsync();

        // Deviation: rescan only when the series list changed and there is a root folder to scan.
        if (!registryChanged)
        {
            return;
        }

        registryChanged = false;
        ClearResults();
        SetStatus(() => localization.Format("Status_Ready"));

        if (CanScan)
        {
            await ScanAsync();
        }
    }

    private void OnRegistryChanged(object? sender, EventArgs e) => registryChanged = true;

    private void OnLanguageChanged(object? sender, System.ComponentModel.PropertyChangedEventArgs e)
    {
        if (string.IsNullOrEmpty(e.PropertyName))
        {
            OnPropertyChanged(nameof(StatusText));
        }
    }

    private void ClearResults()
    {
        episodes = Array.Empty<Episode>();
        unrecognized = Array.Empty<string>();
        scanned = false;
        OnPropertyChanged(nameof(Episodes));
        RefreshCommands();
    }

    private void SetStatus(Func<string> factory)
    {
        status = factory;
        OnPropertyChanged(nameof(StatusText));
    }

    private void RefreshCommands()
    {
        OnPropertyChanged(nameof(CanScan));
        OnPropertyChanged(nameof(CanOrganize));
        OnPropertyChanged(nameof(CanCopy));
        OnPropertyChanged(nameof(CanCleanup));
        OnPropertyChanged(nameof(CanShowUnrecognized));

        ScanCommand.NotifyCanExecuteChanged();
        OrganizeCommand.NotifyCanExecuteChanged();
        CopyCommand.NotifyCanExecuteChanged();
        CleanupCommand.NotifyCanExecuteChanged();
        ShowUnrecognizedCommand.NotifyCanExecuteChanged();
        BrowseRootCommand.NotifyCanExecuteChanged();
        BrowseTargetCommand.NotifyCanExecuteChanged();
        ManageSeriesCommand.NotifyCanExecuteChanged();
        SettingsCommand.NotifyCanExecuteChanged();
        RegisterAppCommand.NotifyCanExecuteChanged();
        UnregisterAppCommand.NotifyCanExecuteChanged();
    }
}
