using Avalonia;
using SeriesOrganizer.App.Services;
using SeriesOrganizer.Core.Storage;

namespace SeriesOrganizer.App;

internal static class Program
{
    /// <summary>Set to <c>gpu</c> to let Avalonia pick GPU rendering on Linux instead of software rendering.</summary>
    internal const string RenderingEnvironmentVariable = "SERIESORGANIZER_RENDERING";

    /// <summary>Set to <c>1</c> to allow several instances (for example a debug run next to an open copy).</summary>
    internal const string AllowMultipleEnvironmentVariable = "SERIESORGANIZER_ALLOW_MULTIPLE";

    /// <summary>The instance guard of this process; null when several instances are allowed. Used by <see cref="App"/> to listen for activation.</summary>
    internal static SingleInstanceGuard? InstanceGuard { get; private set; }

    [STAThread]
    public static void Main(string[] args)
    {
        if (Environment.GetEnvironmentVariable(AllowMultipleEnvironmentVariable) != "1")
        {
            var guard = new SingleInstanceGuard(Path.Combine(new AppPaths().ConfigDirectory, "instance.lock"));
            if (!guard.TryAcquire())
            {
                // Another instance is running: ask it to come to the front and leave.
                guard.NotifyExisting(TimeSpan.FromSeconds(3));
                return;
            }

            InstanceGuard = guard;
        }

        try
        {
            BuildAvaloniaApp().StartWithClassicDesktopLifetime(args);
        }
        finally
        {
            InstanceGuard?.Dispose();
        }
    }

    public static AppBuilder BuildAvaloniaApp()
    {
        var builder = AppBuilder.Configure<App>()
            .UsePlatformDetect()
            .LogToTrace();

        // GPU rendering through X11/XWayland crashed the process inside the NVIDIA OpenGL driver while resizing
        // and left the content at its old size. The UI is a plain list view, so software rendering costs nothing.
        if (OperatingSystem.IsLinux() &&
            !string.Equals(Environment.GetEnvironmentVariable(RenderingEnvironmentVariable), "gpu", StringComparison.OrdinalIgnoreCase))
        {
            builder = builder.With(new X11PlatformOptions { RenderingMode = new[] { X11RenderingMode.Software } });
        }

        return builder;
    }
}
