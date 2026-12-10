namespace SeriesOrganizer.App.Services;

/// <summary>
/// Writes a per-user launcher (<c>{data home}/applications/series-organizer.desktop</c>) and its icon
/// (<c>{data home}/icons/hicolor/256x256/apps/series-organizer.png</c>) so the app appears in the application menu and
/// can be pinned. Needs no elevated rights. All locations are injected, so tests use a temporary directory.
/// </summary>
public sealed class LinuxDesktopIntegration : IDesktopIntegration
{
    internal const string EntryFileName = "series-organizer.desktop";
    internal const string IconFileName = "series-organizer.png";
    internal const string WindowClass = "SeriesOrganizer";
    internal const string AppName = "Series Organizer";

    private readonly string? executablePath;
    private readonly string dataHome;
    private readonly Func<Stream> openIcon;

    /// <param name="executablePath">The file the launcher starts; null or empty means unsupported.</param>
    /// <param name="dataHome">The XDG data home, normally <c>~/.local/share</c>.</param>
    /// <param name="openIcon">Opens the 256 px PNG icon; called once per registration.</param>
    public LinuxDesktopIntegration(string? executablePath, string dataHome, Func<Stream> openIcon)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(dataHome);
        ArgumentNullException.ThrowIfNull(openIcon);

        this.executablePath = string.IsNullOrWhiteSpace(executablePath) ? null : executablePath;
        this.dataHome = dataHome;
        this.openIcon = openIcon;
    }

    /// <summary>The launcher file location.</summary>
    public string EntryPath => Path.Combine(dataHome, "applications", EntryFileName);

    /// <summary>The icon file location (an absolute path is written to the entry, so no icon cache refresh is needed).</summary>
    public string IconPath => Path.Combine(dataHome, "icons", "hicolor", "256x256", "apps", IconFileName);

    public bool IsSupported => executablePath is not null;

    public bool IsRegistered => IsSupported && File.Exists(EntryPath);

    /// <summary>
    /// Picks the integration for the running process: Linux only, not inside Flatpak or Snap (they integrate
    /// themselves), not when started through the <c>dotnet</c> host, and the AppImage file rather than its temporary
    /// mount when running as an AppImage.
    /// </summary>
    public static IDesktopIntegration CreateForCurrentProcess(Func<Stream> openIcon)
    {
        if (!OperatingSystem.IsLinux()
            || !string.IsNullOrEmpty(Environment.GetEnvironmentVariable("FLATPAK_ID"))
            || !string.IsNullOrEmpty(Environment.GetEnvironmentVariable("SNAP")))
        {
            return new UnsupportedDesktopIntegration();
        }

        var appImage = Environment.GetEnvironmentVariable("APPIMAGE");
        var path = !string.IsNullOrEmpty(appImage) && File.Exists(appImage) ? appImage : Environment.ProcessPath;
        if (string.Equals(Path.GetFileNameWithoutExtension(path), "dotnet", StringComparison.OrdinalIgnoreCase))
        {
            path = null;
        }

        return new LinuxDesktopIntegration(path, Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), openIcon);
    }

    public DesktopRegistrationResult Register()
    {
        if (executablePath is null)
        {
            return new DesktopRegistrationResult(false, null, "The executable location is unknown.");
        }

        try
        {
            var full = Path.GetFullPath(executablePath);
            var workingDirectory = Path.GetDirectoryName(full) ?? "/";

            Directory.CreateDirectory(Path.GetDirectoryName(IconPath)!);
            using (var source = openIcon())
            {
                WriteAtomically(IconPath, destination => source.CopyTo(destination));
            }

            var text = DesktopEntry.Build(AppName, full, workingDirectory, IconPath, WindowClass);
            Directory.CreateDirectory(Path.GetDirectoryName(EntryPath)!);
            WriteAtomically(EntryPath, destination =>
            {
                using var writer = new StreamWriter(destination, new System.Text.UTF8Encoding(false), leaveOpen: true);
                writer.Write(text);
            });

            return new DesktopRegistrationResult(true, EntryPath);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException or NotSupportedException)
        {
            return new DesktopRegistrationResult(false, EntryPath, ex.Message);
        }
    }

    public DesktopRegistrationResult Unregister()
    {
        try
        {
            File.Delete(EntryPath);
            File.Delete(IconPath);
            return new DesktopRegistrationResult(true, EntryPath);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return new DesktopRegistrationResult(false, EntryPath, ex.Message);
        }
    }

    private static void WriteAtomically(string target, Action<Stream> write)
    {
        var temp = target + ".tmp";
        try
        {
            using (var stream = new FileStream(temp, FileMode.Create, FileAccess.Write))
            {
                write(stream);
            }

            File.Move(temp, target, overwrite: true);
        }
        finally
        {
            if (File.Exists(temp))
            {
                File.Delete(temp);
            }
        }
    }
}
