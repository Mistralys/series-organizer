using SeriesOrganizer.Core.Storage;

namespace SeriesOrganizer.Tests.Core;

public class AppPathsTests
{
    [Fact]
    public void Injected_base_yields_app_folder()
    {
        var paths = new AppPaths(Path.Combine("x", "base"));

        Assert.Equal(Path.Combine("x", "base", "SeriesOrganizer"), paths.ConfigDirectory);
        Assert.Equal(Path.Combine("x", "base", "SeriesOrganizer", "settings.json"), paths.SettingsFile);
        Assert.Equal(Path.Combine("x", "base", "SeriesOrganizer", "series.json"), paths.SeriesFile);
    }

    [Fact]
    public void Default_base_is_application_data()
    {
        var appData = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
        if (string.IsNullOrEmpty(appData))
        {
            Assert.Throws<InvalidOperationException>(() => new AppPaths());
            return;
        }

        Assert.Equal(Path.Combine(appData, "SeriesOrganizer"), new AppPaths().ConfigDirectory);
    }
}
