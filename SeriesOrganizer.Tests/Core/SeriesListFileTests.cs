using SeriesOrganizer.Core.Storage;
using SeriesOrganizer.Tests.TestSupport;

namespace SeriesOrganizer.Tests.Core;

public class SeriesListFileTests
{
    private static SeriesRegistry NewRegistry(TempDirectory dir, string sub) =>
        new(new AppPaths(Path.Combine(dir.Path, sub)));

    [Fact]
    public void Export_then_import_into_empty_registry_reproduces_series()
    {
        using var dir = new TempDirectory();
        var source = NewRegistry(dir, "a");
        source.Add("Alpha", "x");
        source.Add("Beta");
        var file = Path.Combine(dir.Path, "list.json");

        SeriesListFile.Export(source, file);
        var target = NewRegistry(dir, "b");
        var report = SeriesListFile.Import(target, file);

        Assert.Equal(new[] { "Alpha", "Beta" }, report.Added);
        Assert.Equal(new[] { "Alpha", "Beta" }, target.Series.Select(s => s.Name));
        Assert.Equal(new[] { "x" }, target.Series[0].ConfiguredAliases);
        Assert.Empty(target.Series[1].ConfiguredAliases);
        Assert.Equal(new[] { "Alpha", "Beta" }, new SeriesRegistry(new AppPaths(Path.Combine(dir.Path, "b"))).Series.Select(s => s.Name));
        Assert.Empty(Directory.GetFiles(dir.Path, "*.tmp-*"));
    }

    [Fact]
    public void Import_into_populated_registry_reports_each_category()
    {
        using var dir = new TempDirectory();
        var registry = NewRegistry(dir, "a");
        registry.Add("Existing", "ex");
        var file = Path.Combine(dir.Path, "in.json");
        File.WriteAllText(file, """
            { "version": 1, "series": [
              { "name": "Fresh", "aliases": ["fr"] },
              { "name": "existing" },
              { "name": "Clash", "aliases": ["ex"] },
              { "name": "", "aliases": [] },
              { "name": "Bad/Name" },
              { "name": "Fresh", "aliases": ["other"] },
              null
            ] }
            """);

        var report = SeriesListFile.Import(registry, file);

        Assert.Equal(new[] { "Fresh" }, report.Added);
        Assert.Equal(new[] { "existing", "Fresh" }, report.SkippedDuplicates);
        Assert.Equal(new[] { "Clash" }, report.SkippedAliasConflicts);
        Assert.Equal(new[] { 3, 4, 6 }, report.Invalid.Select(i => i.Index));
        Assert.Equal(new[] { "Existing", "Fresh" }, registry.Series.Select(s => s.Name));
    }

    [Theory]
    [InlineData("{ not json", SeriesListFileFailure.Malformed)]
    [InlineData("{ \"version\": 99, \"series\": [] }", SeriesListFileFailure.UnsupportedVersion)]
    [InlineData(null, SeriesListFileFailure.Missing)]
    public void Import_failure_raises_typed_reason_and_leaves_registry_unchanged(string? content, SeriesListFileFailure reason)
    {
        using var dir = new TempDirectory();
        var registry = NewRegistry(dir, "a");
        registry.Add("Keep");
        var file = Path.Combine(dir.Path, "bad.json");
        if (content != null)
        {
            File.WriteAllText(file, content);
        }

        var ex = Assert.Throws<SeriesListFileException>(() => SeriesListFile.Import(registry, file));

        Assert.Equal(reason, ex.Reason);
        Assert.Equal(new[] { "Keep" }, registry.Series.Select(s => s.Name));
    }

    [Fact]
    public void Importing_corrupt_file_leaves_it_untouched()
    {
        using var dir = new TempDirectory();
        var registry = NewRegistry(dir, "a");
        var file = Path.Combine(dir.Path, "bad.json");
        File.WriteAllText(file, "{{{");

        Assert.Throws<SeriesListFileException>(() => SeriesListFile.Import(registry, file));

        Assert.Equal("{{{", File.ReadAllText(file));
        Assert.Equal(new[] { file }, Directory.GetFiles(dir.Path, "bad.json*"));
    }

    [Fact]
    public void Unknown_keys_survive_import_and_reexport()
    {
        using var dir = new TempDirectory();
        var registry = NewRegistry(dir, "a");
        var file = Path.Combine(dir.Path, "in.json");
        File.WriteAllText(file, "{ \"version\": 1, \"future\": {\"k\": 5}, \"series\": [ { \"name\": \"A\" } ] }");
        var output = Path.Combine(dir.Path, "out.json");

        SeriesListFile.Import(registry, file);
        SeriesListFile.Export(registry, output);

        Assert.Contains("\"future\"", File.ReadAllText(output));
        Assert.Contains("\"version\": 1", File.ReadAllText(output));
        Assert.Empty(Directory.GetFiles(dir.Path, "*.tmp-*"));
    }
}
