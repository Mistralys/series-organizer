using Avalonia;
using Avalonia.Platform;
using SeriesOrganizer.App.Localization;
using SeriesOrganizer.App.Services;
using SeriesOrganizer.Core.Storage;

namespace SeriesOrganizer.App;

/// <summary>The composition root: creates and holds the application's long-lived services.</summary>
public sealed class AppServices
{
    private AppServices(AppPaths paths, SettingsStore settings, SeriesRegistry registry, ThemeService theme,
        WindowHost windowHost, IFolderPicker folderPicker, IFilePicker filePicker, IMessageService messages,
        AvaloniaWindowService windows, IPlatformInfo platform, LocalizationService localization,
        IDesktopIntegration desktopIntegration)
    {
        Paths = paths;
        Settings = settings;
        Registry = registry;
        Theme = theme;
        WindowHost = windowHost;
        FolderPicker = folderPicker;
        FilePicker = filePicker;
        Messages = messages;
        Windows = windows;
        Platform = platform;
        Localization = localization;
        DesktopIntegration = desktopIntegration;
    }

    public AppPaths Paths { get; }

    public SettingsStore Settings { get; }

    public SeriesRegistry Registry { get; }

    public ThemeService Theme { get; }

    public WindowHost WindowHost { get; }

    public IFolderPicker FolderPicker { get; }

    public IFilePicker FilePicker { get; }

    public IMessageService Messages { get; }

    public AvaloniaWindowService Windows { get; }

    public IPlatformInfo Platform { get; }

    public LocalizationService Localization { get; }

    public IDesktopIntegration DesktopIntegration { get; }

    /// <param name="application">The running application, whose theme variant is driven by the theme service.</param>
    /// <param name="paths">Configuration locations; defaults to the per-user application data directory.</param>
    /// <param name="osCulture">The operating system UI culture used to resolve the language; defaults to the current UI culture. Tests pin it.</param>
    public static AppServices Create(Application application, AppPaths? paths = null, Func<System.Globalization.CultureInfo>? osCulture = null)
    {
        ArgumentNullException.ThrowIfNull(application);

        paths ??= new AppPaths();
        var settings = new SettingsStore(paths);
        var registry = new SeriesRegistry(paths);
        var host = new WindowHost();
        var localization = new LocalizationService(settings, osCulture);
        LocalizationService.Current = localization;

        return new AppServices(
            paths,
            settings,
            registry,
            new ThemeService(settings, application),
            host,
            new AvaloniaFolderPicker(host),
            new AvaloniaFilePicker(host),
            new AvaloniaMessageService(host),
            new AvaloniaWindowService(host),
            new PlatformInfo(),
            localization,
            LinuxDesktopIntegration.CreateForCurrentProcess(
                () => AssetLoader.Open(new Uri("avares://SeriesOrganizer/Assets/series-organizer.png"))));
    }
}
