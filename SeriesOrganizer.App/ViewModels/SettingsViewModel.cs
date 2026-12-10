using System.ComponentModel;
using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using SeriesOrganizer.App.Localization;
using SeriesOrganizer.App.Services;
using SeriesOrganizer.Core.Media;
using SeriesOrganizer.Core.Storage;

namespace SeriesOrganizer.App.ViewModels;

/// <summary>A selectable UI language; <see cref="Label"/> re-evaluates when the UI language changes.</summary>
public sealed class LanguageOption : ObservableObject
{
    private readonly Func<string> labelFactory;
    private string label;

    internal LanguageOption(string? code, Func<string> labelFactory)
    {
        Code = code;
        this.labelFactory = labelFactory;
        label = labelFactory();
    }

    /// <summary>The two-letter language code; null stands for "Automatic" (follow the system).</summary>
    public string? Code { get; }

    public string Label => label;

    internal void Refresh()
    {
        label = labelFactory();
        OnPropertyChanged(nameof(Label));
    }
}

/// <summary>A selectable theme; <see cref="Label"/> re-evaluates when the UI language changes.</summary>
public sealed class ThemeOption : ObservableObject
{
    private readonly Func<string> labelFactory;
    private string label;

    internal ThemeOption(ThemeMode mode, Func<string> labelFactory)
    {
        Mode = mode;
        this.labelFactory = labelFactory;
        label = labelFactory();
    }

    public ThemeMode Mode { get; }

    public string Label => label;

    internal void Refresh()
    {
        label = labelFactory();
        OnPropertyChanged(nameof(Label));
    }
}

/// <summary>
/// The Settings window: language and theme apply on selection, the protected-extension list is applied explicitly
/// because a half-typed list must not be saved. The option collections are built once so the selection survives a
/// live language switch. Free of Avalonia types.
/// </summary>
public sealed class SettingsViewModel : ViewModelBase, IDisposable
{
    private readonly SettingsStore settings;
    private readonly LocalizationService localization;
    private readonly IMessageService messages;
    private readonly Func<string?, bool> setLanguage;
    private readonly Func<ThemeMode, bool> setTheme;

    private LanguageOption selectedLanguage;
    private ThemeOption selectedTheme;
    private string protectedExtensionsText;
    private string statusText = string.Empty;
    private Func<string>? statusFactory;
    private bool updating;
    private bool disposed;

    public SettingsViewModel(AppServices services)
        : this(RequireServices(services).Settings, services.Localization, services.Messages, services.Theme.SetTheme)
    {
    }

    /// <param name="setLanguage">Switches and persists the language; defaults to <see cref="LocalizationService.SetLanguage"/>. A seam for tests.</param>
    /// <param name="setTheme">Applies and persists the theme. Required because the real theme service needs a running application.</param>
    internal SettingsViewModel(SettingsStore settings, LocalizationService localization, IMessageService messages,
        Func<ThemeMode, bool> setTheme, Func<string?, bool>? setLanguage = null)
    {
        ArgumentNullException.ThrowIfNull(settings);
        ArgumentNullException.ThrowIfNull(localization);
        ArgumentNullException.ThrowIfNull(messages);
        ArgumentNullException.ThrowIfNull(setTheme);

        this.settings = settings;
        this.localization = localization;
        this.messages = messages;
        this.setTheme = setTheme;
        this.setLanguage = setLanguage ?? localization.SetLanguage;

        var languages = new List<LanguageOption> { new(null, () => localization.Format("Settings_Language_Automatic")) };
        languages.AddRange(LanguageCatalog.All.Select(l => new LanguageOption(l.Code, () => l.NativeName)));
        Languages = new ReadOnlyCollection<LanguageOption>(languages);

        Themes = new ReadOnlyCollection<ThemeOption>(new[]
        {
            new ThemeOption(ThemeMode.Dark, () => localization.Format("Settings_Theme_Dark")),
            new ThemeOption(ThemeMode.Light, () => localization.Format("Settings_Theme_Light")),
            new ThemeOption(ThemeMode.System, () => localization.Format("Settings_Theme_System")),
        });

        var stored = LanguageCatalog.Find(settings.Settings.Language)?.Code;
        selectedLanguage = Languages.First(l => l.Code == stored);
        selectedTheme = Themes.FirstOrDefault(t => t.Mode == settings.Settings.Theme) ?? Themes[0];
        protectedExtensionsText = ExtensionListParser.Format(
            settings.Settings.CleanupProtectedExtensions ?? MediaExtensions.DefaultProtectedExtensions);

        ApplyExtensionsCommand = new AsyncRelayCommand(ApplyExtensionsAsync);
        ResetExtensionsCommand = new RelayCommand(ResetExtensions);
        CloseCommand = new RelayCommand(() => CloseRequested?.Invoke(this, EventArgs.Empty));

        localization.PropertyChanged += OnLanguageChanged;
    }

    /// <summary>Raised when the window should close.</summary>
    public event EventHandler? CloseRequested;

    /// <summary>Automatic plus every catalog language; the same instances for the lifetime of the view model.</summary>
    public IReadOnlyList<LanguageOption> Languages { get; }

    /// <summary>Dark, Light and System; the same instances for the lifetime of the view model.</summary>
    public IReadOnlyList<ThemeOption> Themes { get; }

    public IAsyncRelayCommand ApplyExtensionsCommand { get; }

    public IRelayCommand ResetExtensionsCommand { get; }

    public IRelayCommand CloseCommand { get; }

    public LanguageOption SelectedLanguage
    {
        get => selectedLanguage;
        set
        {
            if (value is null || !SetProperty(ref selectedLanguage, value) || updating)
            {
                return;
            }

            ReportSave(setLanguage(value.Code));
        }
    }

    public ThemeOption SelectedTheme
    {
        get => selectedTheme;
        set
        {
            if (value is null || !SetProperty(ref selectedTheme, value) || updating)
            {
                return;
            }

            ReportSave(setTheme(value.Mode));
        }
    }

    /// <summary>The editable protected-extension list, comma separated.</summary>
    public string ProtectedExtensionsText
    {
        get => protectedExtensionsText;
        set => SetProperty(ref protectedExtensionsText, value ?? string.Empty);
    }

    /// <summary>The localized result of the last action; empty when there is none.</summary>
    public string StatusText
    {
        get => statusText;
        private set => SetProperty(ref statusText, value);
    }

    public void Dispose()
    {
        if (disposed)
        {
            return;
        }

        disposed = true;
        localization.PropertyChanged -= OnLanguageChanged;
    }

    private static AppServices RequireServices(AppServices services)
    {
        ArgumentNullException.ThrowIfNull(services);

        return services;
    }

    private void SetStatus(Func<string>? factory)
    {
        statusFactory = factory;
        StatusText = factory?.Invoke() ?? string.Empty;
    }

    /// <summary>Re-evaluates the option labels and the status line; never calls the apply seams.</summary>
    private void OnLanguageChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName != LocalizationService.IndexerChangeName)
        {
            return;
        }

        var language = selectedLanguage;
        var theme = selectedTheme;
        updating = true;
        try
        {
            foreach (var option in Languages)
            {
                option.Refresh();
            }

            foreach (var option in Themes)
            {
                option.Refresh();
            }

            // Re-assert the selection in case a bound ComboBox cleared it while the items changed.
            SelectedLanguage = language;
            SelectedTheme = theme;
            if (statusFactory is not null)
            {
                StatusText = statusFactory();
            }
        }
        finally
        {
            updating = false;
        }
    }

    private bool Save()
    {
        try
        {
            return settings.Save();
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return false;
        }
    }

    private void ReportSave(bool saved)
    {
        SetStatus(saved ? null : NotSavedMessage);
    }

    private string NotSavedMessage() =>
        localization.Format(settings.LoadIssue == LoadIssue.Unreadable ? "Settings_FileUnreadable" : "Settings_SaveFailed");

    private async Task ApplyExtensionsAsync()
    {
        var parsed = ExtensionListParser.Parse(ProtectedExtensionsText);
        if (parsed.Invalid.Count > 0)
        {
            var invalid = parsed.Invalid.ToList();
            SetStatus(() => localization.FormatPlural("Settings_Extensions_Invalid", invalid.Count, invalid.Count, string.Join(", ", invalid)));
            return;
        }

        if (parsed.Extensions.Count == 0 && !await ConfirmEmptyAsync())
        {
            SetStatus(null);
            return;
        }

        var matchesDefaults = parsed.Extensions.ToHashSet().SetEquals(MediaExtensions.DefaultProtectedExtensions);
        settings.Settings.CleanupProtectedExtensions = matchesDefaults ? null : parsed.Extensions;
        ProtectedExtensionsText = ExtensionListParser.Format(parsed.Extensions);

        if (!Save())
        {
            SetStatus(NotSavedMessage);
            return;
        }

        var count = parsed.Extensions.Count;
        SetStatus(matchesDefaults
            ? () => localization.Format("Settings_Extensions_UsingDefaults")
            : () => localization.FormatPlural("Settings_Extensions_Saved", count, count));
    }

    private Task<bool> ConfirmEmptyAsync() =>
        messages.ConfirmAsync(
            localization.Format("Settings_Extensions_EmptyConfirm_Title"),
            localization.Format("Settings_Extensions_EmptyConfirm_Message"),
            localization.Format("Settings_Extensions_EmptyConfirm_Confirm"),
            localization.Format("Common_Cancel"));

    private void ResetExtensions()
    {
        settings.Settings.CleanupProtectedExtensions = null;
        ProtectedExtensionsText = ExtensionListParser.Format(MediaExtensions.DefaultProtectedExtensions);

        SetStatus(Save() ? () => localization.Format("Settings_Extensions_UsingDefaults") : NotSavedMessage);
    }
}
