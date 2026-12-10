namespace SeriesOrganizer.Core.Storage;

/// <summary>Locates the per-user configuration directory and the files stored in it.</summary>
public sealed class AppPaths
{
    public const string AppFolderName = "SeriesOrganizer";

    public const string SettingsFileName = "settings.json";

    public const string SeriesFileName = "series.json";

    /// <param name="baseDirectory">
    /// The directory that holds the application folder. When omitted, the platform's per-user
    /// application data directory is used (<see cref="Environment.SpecialFolder.ApplicationData"/>).
    /// </param>
    public AppPaths(string? baseDirectory = null)
    {
        BaseDirectory = string.IsNullOrWhiteSpace(baseDirectory) ? ResolveDefaultBase() : baseDirectory;
        ConfigDirectory = Path.Combine(BaseDirectory, AppFolderName);
    }

    public string BaseDirectory { get; }

    /// <summary><c>{base}/SeriesOrganizer</c></summary>
    public string ConfigDirectory { get; }

    public string SettingsFile => Path.Combine(ConfigDirectory, SettingsFileName);

    public string SeriesFile => Path.Combine(ConfigDirectory, SeriesFileName);

    /// <exception cref="InvalidOperationException">The platform exposes no per-user application data directory.</exception>
    public static string ResolveDefaultBase()
    {
        var folder = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);

        return string.IsNullOrEmpty(folder)
            ? throw new InvalidOperationException("The per-user application data directory could not be determined.")
            : folder;
    }
}
