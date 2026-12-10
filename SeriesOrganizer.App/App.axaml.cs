using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using SeriesOrganizer.App.Services;
using SeriesOrganizer.App.ViewModels;
using SeriesOrganizer.App.Views;

namespace SeriesOrganizer.App;

public partial class App : Application
{
    /// <summary>The composition root; set once the desktop lifetime has initialised.</summary>
    public static AppServices? Services { get; private set; }

    public override void Initialize() => AvaloniaXamlLoader.Load(this);

    public override void OnFrameworkInitializationCompleted()
    {
        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            var services = AppServices.Create(this);
            Services = services;
            services.Theme.ApplyFromSettings();

            RegisterWindows(services);

            var window = new MainWindow { DataContext = new MainViewModel(services) };
            services.WindowHost.MainWindow = window;
            desktop.MainWindow = window;

            Program.InstanceGuard?.StartListening(
                () => Avalonia.Threading.Dispatcher.UIThread.Post(services.WindowHost.BringToFront));
        }

        base.OnFrameworkInitializationCompleted();
    }

    /// <summary>Registers the factory of every window the main window opens.</summary>
    private static void RegisterWindows(AppServices services)
    {
        services.Windows.Register(WindowKind.Series, _ => new SeriesWindow { DataContext = new SeriesViewModel(services) });
        services.Windows.Register(WindowKind.Cleanup, _ => new CleanupWindow { DataContext = new CleanupViewModel(services) });
        services.Windows.Register(WindowKind.Copy, _ => new CopyWindow { DataContext = new CopyViewModel(services) });
        services.Windows.Register(WindowKind.Settings, _ => new SettingsWindow { DataContext = new SettingsViewModel(services) });
        services.Windows.Register(WindowKind.Unrecognized, files => new UnrecognizedWindow
        {
            DataContext = new UnrecognizedViewModel((IReadOnlyList<string>)files!)
        });
    }
}
