namespace SeriesOrganizer.Core.Storage;

/// <summary>The user settings, loaded from and saved to <c>settings.json</c>.</summary>
public sealed class SettingsStore
{
    private readonly JsonFileStore<AppSettings> store;

    public SettingsStore(AppPaths paths)
    {
        ArgumentNullException.ThrowIfNull(paths);

        store = new JsonFileStore<AppSettings>(paths.SettingsFile);
        Settings = store.Load();
    }

    public AppSettings Settings { get; }

    /// <summary>The problem met while loading, if any.</summary>
    public LoadIssue LoadIssue => store.LoadIssue;

    /// <summary>Persists the settings. Returns false when saving is disabled because the file was unreadable.</summary>
    public bool Save() => store.Save(Settings);
}
