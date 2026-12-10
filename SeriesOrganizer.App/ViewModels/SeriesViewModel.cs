using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.Input;
using SeriesOrganizer.App.Localization;
using SeriesOrganizer.App.Services;
using SeriesOrganizer.Core.Models;
using SeriesOrganizer.Core.Storage;

namespace SeriesOrganizer.App.ViewModels;

/// <summary>One row of the series list.</summary>
public sealed class SeriesRow
{
    public SeriesRow(KnownSeries series)
    {
        Series = series;
        Name = series.Name;
        Aliases = string.Join(", ", series.ConfiguredAliases);
    }

    public KnownSeries Series { get; }

    public string Name { get; }

    /// <summary>The configured aliases, comma-separated; empty when the name fallback applies.</summary>
    public string Aliases { get; }
}

/// <summary>
/// The Series window: the list of known series (sorted by name), adding and deleting, and import/export of the
/// list. Free of Avalonia types; messages and file dialogs go through the service interfaces. The registry persists
/// every change immediately and raises <see cref="SeriesRegistry.Changed"/>, which the main view model uses to rescan.
/// </summary>
public sealed class SeriesViewModel : ViewModelBase, IDisposable
{
    private const int MaxListedNames = 5;
    private const string FileExtension = "json";

    private static readonly string[] FilePatterns = { "*.json" };

    private readonly SeriesRegistry registry;
    private readonly LocalizationService localization;
    private readonly IMessageService messages;
    private readonly IFilePicker filePicker;

    private string name = string.Empty;
    private string aliases = string.Empty;
    private SeriesRow? selectedRow;

    public SeriesViewModel(AppServices services)
        : this(RequireServices(services).Registry, services.Localization, services.Messages, services.FilePicker)
    {
    }

    public SeriesViewModel(SeriesRegistry registry, LocalizationService localization, IMessageService messages,
        IFilePicker filePicker)
    {
        ArgumentNullException.ThrowIfNull(registry);
        ArgumentNullException.ThrowIfNull(localization);
        ArgumentNullException.ThrowIfNull(messages);
        ArgumentNullException.ThrowIfNull(filePicker);

        this.registry = registry;
        this.localization = localization;
        this.messages = messages;
        this.filePicker = filePicker;

        AddCommand = new AsyncRelayCommand(AddAsync);
        DeleteCommand = new AsyncRelayCommand(DeleteAsync, () => SelectedRow is not null);
        ImportCommand = new AsyncRelayCommand(ImportAsync);
        ExportCommand = new AsyncRelayCommand(ExportAsync);

        Reload();
        registry.Changed += OnRegistryChanged;
    }

    /// <summary>Raised after an add attempt so the view can move the focus back to the name field.</summary>
    public event EventHandler? NameFocusRequested;

    /// <summary>The known series sorted by name.</summary>
    public ObservableCollection<SeriesRow> Rows { get; } = new();

    public IAsyncRelayCommand AddCommand { get; }

    public IAsyncRelayCommand DeleteCommand { get; }

    public IAsyncRelayCommand ImportCommand { get; }

    public IAsyncRelayCommand ExportCommand { get; }

    /// <summary>The name of the series to add. Never null.</summary>
    public string Name
    {
        get => name;
        set => SetProperty(ref name, value ?? string.Empty);
    }

    /// <summary>The alias of the series to add; empty means the lowercased name. Never null.</summary>
    public string Aliases
    {
        get => aliases;
        set => SetProperty(ref aliases, value ?? string.Empty);
    }

    /// <summary>The selected row; <see cref="DeleteCommand"/> is enabled only while there is one.</summary>
    public SeriesRow? SelectedRow
    {
        get => selectedRow;
        set
        {
            if (SetProperty(ref selectedRow, value))
            {
                DeleteCommand.NotifyCanExecuteChanged();
            }
        }
    }

    public void Dispose() => registry.Changed -= OnRegistryChanged;

    private static AppServices RequireServices(AppServices services)
    {
        ArgumentNullException.ThrowIfNull(services);

        return services;
    }

    private void OnRegistryChanged(object? sender, EventArgs e) => Reload();

    private void Reload()
    {
        var previous = SelectedRow?.Series;

        Rows.Clear();
        foreach (var series in registry.Series.OrderBy(s => s.Name, StringComparer.OrdinalIgnoreCase))
        {
            Rows.Add(new SeriesRow(series));
        }

        SelectedRow = previous is null ? null : Rows.FirstOrDefault(r => ReferenceEquals(r.Series, previous));
    }

    private async Task AddAsync()
    {
        try
        {
            var trimmedName = Name.Trim();
            var alias = Aliases.Trim();

            var result = SeriesValidator.Validate(trimmedName, alias, registry.Series);
            if (!result.IsValid)
            {
                await ShowAsync("Series_Error_Title", DescribeValidation(result, trimmedName));
                return;
            }

            try
            {
                registry.Add(trimmedName, alias);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                await ShowAsync("Series_Error_Title", localization.Format("Series_Error_SaveFailed", ex.Message));
                return;
            }

            Name = string.Empty;
            Aliases = string.Empty;
        }
        finally
        {
            NameFocusRequested?.Invoke(this, EventArgs.Empty);
        }
    }

    private string DescribeValidation(SeriesValidationResult result, string trimmedName) => result.Code switch
    {
        SeriesValidationCode.EmptyName => localization.Format("Series_Error_EmptyName"),
        SeriesValidationCode.InvalidName => localization.Format("Series_Error_InvalidName", trimmedName),
        SeriesValidationCode.DuplicateName => localization.Format("Series_Error_DuplicateName", result.ConflictingSeries?.Name ?? trimmedName),
        SeriesValidationCode.AliasConflict => localization.Format("Series_Error_AliasConflict", result.ConflictingAlias, result.ConflictingSeries?.Name),
        _ => string.Empty
    };

    private async Task DeleteAsync()
    {
        var row = SelectedRow;
        if (row is null)
        {
            return;
        }

        try
        {
            registry.Remove(row.Series);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            await ShowAsync("Series_Error_Title", localization.Format("Series_Error_SaveFailed", ex.Message));
        }
    }

    private async Task ImportAsync()
    {
        var path = await filePicker.PickOpenFileAsync(
            localization.Format("Series_Import_PickTitle"), localization.Format("Series_FileType"), FilePatterns);
        if (path is null)
        {
            return;
        }

        try
        {
            var report = SeriesListFile.Import(registry, path);
            await ShowAsync("Series_Import_Title", BuildReport(report));
        }
        catch (SeriesListFileException ex)
        {
            await ShowAsync("Series_Import_Title", DescribeFailure(ex));
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            await ShowAsync("Series_Import_Title", localization.Format("Series_Error_SaveFailed", ex.Message));
        }
    }

    private async Task ExportAsync()
    {
        var path = await filePicker.PickSaveFileAsync(
            localization.Format("Series_Export_PickTitle"), "series.json", localization.Format("Series_FileType"),
            FilePatterns, FileExtension);
        if (path is null)
        {
            return;
        }

        try
        {
            SeriesListFile.Export(registry, path);
            await ShowAsync("Series_Export_Title", localization.Format("Series_Export_Done", path));
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            await ShowAsync("Series_Export_Title", localization.Format("Series_Export_Failed", ex.Message));
        }
    }

    private string DescribeFailure(SeriesListFileException ex) => ex.Reason switch
    {
        SeriesListFileFailure.Missing => localization.Format("Series_Import_Missing", ex.Path),
        SeriesListFileFailure.Unreadable => localization.Format("Series_Import_Unreadable", ex.Path),
        SeriesListFileFailure.UnsupportedVersion => localization.Format("Series_Import_UnsupportedVersion", ex.Path),
        _ => localization.Format("Series_Import_Malformed", ex.Path)
    };

    private string BuildReport(ImportReport report)
    {
        var lines = new List<string>
        {
            localization.Format("Series_Import_Summary", report.Added.Count, report.SkippedDuplicates.Count,
                report.SkippedAliasConflicts.Count, report.Invalid.Count)
        };

        AddNames(lines, "Series_Import_DuplicatesLine", report.SkippedDuplicates);
        AddNames(lines, "Series_Import_AliasConflictsLine", report.SkippedAliasConflicts);
        AddNames(lines, "Series_Import_InvalidLine", report.Invalid.Select(i => i.Name ?? $"#{i.Index + 1}").ToList());

        return string.Join(Environment.NewLine, lines);
    }

    private void AddNames(List<string> lines, string key, IReadOnlyList<string> names)
    {
        if (names.Count == 0)
        {
            return;
        }

        var listed = string.Join(", ", names.Take(MaxListedNames));
        if (names.Count > MaxListedNames)
        {
            listed += ", " + localization.Format("Series_Import_More", names.Count - MaxListedNames);
        }

        lines.Add(localization.Format(key, listed));
    }

    private Task ShowAsync(string titleKey, string message) =>
        messages.ShowAsync(localization.Format(titleKey), message, localization.Format("Common_Ok"));
}
