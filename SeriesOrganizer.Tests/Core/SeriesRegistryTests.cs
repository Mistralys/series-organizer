using System.Text.Json;
using SeriesOrganizer.Core.Storage;
using SeriesOrganizer.Tests.TestSupport;

namespace SeriesOrganizer.Tests.Core;

public class SeriesRegistryTests
{
    [Fact]
    public void Add_persists_raises_changed_and_keeps_order()
    {
        using var dir = new TempDirectory();
        var paths = new AppPaths(dir.Path);
        var registry = new SeriesRegistry(paths);
        var raised = 0;
        registry.Changed += (_, _) => raised++;

        registry.Add("Zed");
        registry.Add("Alpha", "a;b|c");

        Assert.Equal(2, raised);
        var other = new SeriesRegistry(paths);
        Assert.Equal(new[] { "Zed", "Alpha" }, other.Series.Select(s => s.Name));
        Assert.Equal(new[] { "zed" }, other.Series[0].Aliases);
        Assert.Equal(new[] { "a;b|c" }, other.Series[1].Aliases);
        Assert.Empty(other.Series[0].ConfiguredAliases);
    }

    [Fact]
    public void Remove_persists_and_raises_changed()
    {
        using var dir = new TempDirectory();
        var paths = new AppPaths(dir.Path);
        var registry = new SeriesRegistry(paths);
        var a = registry.Add("A");
        var b = registry.Add("B");
        var c = registry.Add("C");
        var raised = 0;
        registry.Changed += (_, _) => raised++;

        Assert.True(registry.Remove(new[] { a, c }));
        Assert.False(registry.Remove(a));

        Assert.Equal(1, raised);
        Assert.Equal(new[] { "B" }, new SeriesRegistry(paths).Series.Select(s => s.Name));
        Assert.Same(b, Assert.Single(registry.Series));
    }

    [Fact]
    public void Corrupt_series_file_surfaces_issue_and_starts_empty()
    {
        using var dir = new TempDirectory();
        var paths = new AppPaths(dir.Path);
        Directory.CreateDirectory(paths.ConfigDirectory);
        File.WriteAllText(paths.SeriesFile, "{{{");

        var registry = new SeriesRegistry(paths);

        Assert.Equal(LoadIssue.Corrupt, registry.LoadIssue);
        Assert.Empty(registry.Series);
    }

    [Fact]
    public void Unknown_keys_survive_a_save()
    {
        using var dir = new TempDirectory();
        var paths = new AppPaths(dir.Path);
        Directory.CreateDirectory(paths.ConfigDirectory);
        File.WriteAllText(paths.SeriesFile, "{\"series\":[],\"schema\":7}");

        new SeriesRegistry(paths).Add("A");

        using var json = JsonDocument.Parse(File.ReadAllText(paths.SeriesFile));
        Assert.Equal(7, json.RootElement.GetProperty("schema").GetInt32());
    }

    [Fact]
    public void Failed_save_rolls_back_the_change()
    {
        using var dir = new TempDirectory();
        var paths = new AppPaths(dir.Path);
        var registry = new SeriesRegistry(paths);
        Directory.CreateDirectory(paths.SeriesFile); // squatting directory makes the save fail

        Assert.ThrowsAny<IOException>(() => registry.Add("A"));

        Assert.Empty(registry.Series);
    }
}
