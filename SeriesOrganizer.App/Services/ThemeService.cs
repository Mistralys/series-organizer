using Avalonia;
using Avalonia.Styling;
using SeriesOrganizer.Core.Storage;

namespace SeriesOrganizer.App.Services;

/// <summary>Applies the persisted <see cref="ThemeMode"/> to the application's theme variant.</summary>
public sealed class ThemeService
{
    private readonly SettingsStore settings;
    private readonly Application application;

    public ThemeService(SettingsStore settings, Application application)
    {
        ArgumentNullException.ThrowIfNull(settings);
        ArgumentNullException.ThrowIfNull(application);

        this.settings = settings;
        this.application = application;
    }

    public ThemeMode Mode => settings.Settings.Theme;

    /// <summary>Dark maps to Dark, Light to Light and System to Default (follow the operating system).</summary>
    public static ThemeVariant ToVariant(ThemeMode mode) => mode switch
    {
        ThemeMode.Dark => ThemeVariant.Dark,
        ThemeMode.Light => ThemeVariant.Light,
        ThemeMode.System => ThemeVariant.Default,
        _ => throw new ArgumentOutOfRangeException(nameof(mode), mode, "Unknown theme mode.")
    };

    /// <summary>Applies the theme stored in the settings; called at start-up.</summary>
    public void ApplyFromSettings() => application.RequestedThemeVariant = ToVariant(Mode);

    /// <summary>Applies a new theme for the session and then persists it.</summary>
    /// <returns>True only when the choice was saved; false when saving is disabled (unreadable settings file) or the write failed.</returns>
    public bool SetTheme(ThemeMode mode)
    {
        settings.Settings.Theme = mode;
        ApplyFromSettings();

        try
        {
            return settings.Save();
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return false;
        }
    }
}
