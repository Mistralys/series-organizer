using System.ComponentModel;
using System.Globalization;
using System.Resources;
using SeriesOrganizer.Core.Storage;

namespace SeriesOrganizer.App.Localization;

/// <summary>
/// Resolves the UI language and serves localized strings from <c>Strings.resx</c>. Bound through the string indexer,
/// a language change raises <see cref="PropertyChanged"/> with an empty name (for ordinary property bindings) and with
/// <see cref="IndexerChangeName"/> (required by Avalonia's indexer bindings), so every bound text refreshes live.
/// </summary>
public sealed class LocalizationService : INotifyPropertyChanged
{
    public const string DefaultLanguage = "en";

    /// <summary>The property name Avalonia (and WPF) listen for to refresh indexer bindings.</summary>
    public const string IndexerChangeName = "Item[]";

    private readonly SettingsStore settings;
    private readonly ResourceManager resources;
    private readonly Func<CultureInfo> osCulture;
    private CultureInfo culture;

    /// <param name="settings">Source of the persisted language choice.</param>
    /// <param name="osCulture">The operating system UI culture; defaults to the current UI culture.</param>
    /// <param name="resources">The string catalog; defaults to <c>Strings.resx</c>.</param>
    public LocalizationService(SettingsStore settings, Func<CultureInfo>? osCulture = null, ResourceManager? resources = null)
    {
        ArgumentNullException.ThrowIfNull(settings);

        this.settings = settings;
        this.osCulture = osCulture ?? (() => CultureInfo.CurrentUICulture);
        this.resources = resources ?? new ResourceManager("SeriesOrganizer.App.Localization.Strings", typeof(LocalizationService).Assembly);
        culture = CultureInfo.GetCultureInfo(Resolve(settings.Settings.Language, this.osCulture().TwoLetterISOLanguageName));
    }

    /// <summary>The service the <c>{loc:T}</c> markup extension binds to; assigned by <see cref="AppServices"/>.</summary>
    public static LocalizationService? Current { get; internal set; }

    public event PropertyChangedEventHandler? PropertyChanged;

    /// <summary>The active two-letter language code.</summary>
    public string Language => culture.TwoLetterISOLanguageName;

    public static IReadOnlyList<string> SupportedLanguages => LanguageCatalog.Codes;

    /// <summary>Settings value if supported, else the OS language if supported (de/fr), else English.</summary>
    public static string Resolve(string? setting, string? osLanguage)
    {
        var chosen = Normalize(setting);
        if (chosen is not null)
        {
            return chosen;
        }

        return Normalize(osLanguage) ?? DefaultLanguage;
    }

    /// <summary>Returns the string for <paramref name="key"/>, or <c>[key]</c> when it is missing.</summary>
    public string this[string key]
    {
        get
        {
            ArgumentNullException.ThrowIfNull(key);
            string? value = null;
            try
            {
                value = resources.GetString(key, culture);
            }
            catch (MissingManifestResourceException)
            {
            }

            return value ?? $"[{key}]";
        }
    }

    public string Format(string key, params object?[] args) => string.Format(culture, this[key], args);

    /// <summary>Formats <c>{keyBase}_One</c> or <c>{keyBase}_Other</c> per the active language's plural rule.</summary>
    public string FormatPlural(string keyBase, long count, params object?[] args)
    {
        var key = $"{keyBase}_{LanguageCatalog.PluralSuffix(Language, count)}";
        return string.Format(culture, this[key], args);
    }

    /// <summary>
    /// Switches the language (null = follow the system), refreshes bound text and then persists the choice. The
    /// language is applied for the session even when it cannot be saved.
    /// </summary>
    /// <returns>True only when the choice was saved; false when saving is disabled (unreadable settings file) or the write failed.</returns>
    public bool SetLanguage(string? language)
    {
        settings.Settings.Language = language;

        var resolved = CultureInfo.GetCultureInfo(Resolve(language, osCulture().TwoLetterISOLanguageName));
        if (!resolved.Equals(culture))
        {
            culture = resolved;
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(string.Empty));

            // Avalonia's indexer bindings only refresh on the indexer's change name, not on the empty "all changed" name.
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(IndexerChangeName));
        }

        try
        {
            return settings.Save();
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return false;
        }
    }

    private static string? Normalize(string? language)
    {
        return LanguageCatalog.Find(language)?.Code;
    }
}
