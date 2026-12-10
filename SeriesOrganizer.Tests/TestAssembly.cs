using Avalonia;
using Avalonia.Headless;
using SeriesOrganizer.Tests;

[assembly: AvaloniaTestApplication(typeof(TestAppBuilder))]

namespace SeriesOrganizer.Tests;

public static class TestAppBuilder
{
    public static AppBuilder BuildAvaloniaApp() =>
        AppBuilder.Configure<SeriesOrganizer.App.App>()
            .UseHeadless(new AvaloniaHeadlessPlatformOptions());
}
