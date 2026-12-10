using SeriesOrganizer.Core.Storage;
using SeriesOrganizer.Tests.TestSupport;

namespace SeriesOrganizer.Tests.Core;

public class SettingsStoreTests
{
    [Fact]
    public void Absent_file_gives_defaults()
    {
        using var dir = new TempDirectory();

        var store = new SettingsStore(new AppPaths(dir.Path));

        Assert.Equal(ThemeMode.Dark, store.Settings.Theme);
        Assert.Null(store.Settings.Language);
        Assert.Null(store.Settings.CleanupProtectedExtensions);
        Assert.Equal(LoadIssue.None, store.LoadIssue);
    }

    [Fact]
    public void Round_trips_every_field_and_normalises_extensions()
    {
        using var dir = new TempDirectory();
        var paths = new AppPaths(dir.Path);
        var store = new SettingsStore(paths);
        store.Settings.LastRootFolder = "r";
        store.Settings.LastTargetFolder = "t";
        store.Settings.LastCopyToFolder = "c";
        store.Settings.Theme = ThemeMode.System;
        store.Settings.Language = "de";
        store.Settings.CleanupProtectedExtensions = new[] { ".EXE", "Sh", " ", "exe" };
        Assert.True(store.Save());

        var loaded = new SettingsStore(paths).Settings;

        Assert.Equal("r", loaded.LastRootFolder);
        Assert.Equal("t", loaded.LastTargetFolder);
        Assert.Equal("c", loaded.LastCopyToFolder);
        Assert.Equal(ThemeMode.System, loaded.Theme);
        Assert.Equal("de", loaded.Language);
        Assert.Equal(new[] { "exe", "sh" }, loaded.CleanupProtectedExtensions);
    }

    [Fact]
    public void Hand_edited_extensions_are_normalised_on_load_and_empty_list_is_kept()
    {
        using var dir = new TempDirectory();
        var paths = new AppPaths(dir.Path);
        Directory.CreateDirectory(paths.ConfigDirectory);
        File.WriteAllText(paths.SettingsFile, "{\"cleanupProtectedExtensions\":[\".BAT\"]}");
        Assert.Equal(new[] { "bat" }, new SettingsStore(paths).Settings.CleanupProtectedExtensions);

        File.WriteAllText(paths.SettingsFile, "{\"cleanupProtectedExtensions\":[]}");
        Assert.Empty(new SettingsStore(paths).Settings.CleanupProtectedExtensions!);
    }

    [Fact]
    public void Corrupt_file_surfaces_issue()
    {
        using var dir = new TempDirectory();
        var paths = new AppPaths(dir.Path);
        Directory.CreateDirectory(paths.ConfigDirectory);
        File.WriteAllText(paths.SettingsFile, "garbage");

        var store = new SettingsStore(paths);

        Assert.Equal(LoadIssue.Corrupt, store.LoadIssue);
        Assert.Equal(ThemeMode.Dark, store.Settings.Theme);
    }
}
