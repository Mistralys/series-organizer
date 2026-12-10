using Avalonia;

namespace SeriesOrganizer.App;

internal static class Program
{
    /// <summary>Set to <c>gpu</c> to let Avalonia pick GPU rendering on Linux instead of software rendering.</summary>
    internal const string RenderingEnvironmentVariable = "SERIESORGANIZER_RENDERING";

    [STAThread]
    public static void Main(string[] args) =>
        BuildAvaloniaApp().StartWithClassicDesktopLifetime(args);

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
