using System.Text.Json;
using SeriesOrganizer.Core.Storage;
using SeriesOrganizer.Tests.TestSupport;

namespace SeriesOrganizer.Tests.Core;

public class JsonFileStoreTests
{
    public sealed class Doc
    {
        public string Name { get; set; } = "default";

        public int Count { get; set; }
    }

    public sealed class Exploding
    {
        public string Value => throw new InvalidOperationException("boom");
    }

    [Fact]
    public void Absent_file_returns_defaults_without_issue()
    {
        using var dir = new TempDirectory();
        var store = new JsonFileStore<Doc>(dir.Combine("d.json"));

        var doc = store.Load();

        Assert.Equal("default", doc.Name);
        Assert.Equal(LoadIssue.None, store.LoadIssue);
        Assert.Equal(JsonReadStatus.Missing, JsonFileStore<Doc>.TryRead(dir.Combine("d.json")).Status);
    }

    [Fact]
    public void Round_trips_values_and_creates_directory()
    {
        using var dir = new TempDirectory();
        var path = dir.Combine("sub", "d.json");

        Assert.True(new JsonFileStore<Doc>(path).Save(new Doc { Name = "a", Count = 3 }));
        var doc = new JsonFileStore<Doc>(path).Load();

        Assert.Equal("a", doc.Name);
        Assert.Equal(3, doc.Count);
        Assert.Empty(Directory.GetFiles(dir.Combine("sub"), "*.tmp-*"));
    }

    [Fact]
    public void Corrupt_file_is_backed_up_and_defaults_returned()
    {
        using var dir = new TempDirectory();
        var path = dir.Combine("d.json");
        File.WriteAllText(path, "{ not json");
        var store = new JsonFileStore<Doc>(path);

        var doc = store.Load();

        Assert.Equal("default", doc.Name);
        Assert.Equal(LoadIssue.Corrupt, store.LoadIssue);
        Assert.False(File.Exists(path));
        var backup = Assert.Single(Directory.GetFiles(dir.Path, "d.json.corrupt-*"));
        Assert.Equal("{ not json", File.ReadAllText(backup));
        Assert.True(store.Save(doc));
    }

    [Fact]
    public void TryRead_on_corrupt_leaves_file_in_place()
    {
        using var dir = new TempDirectory();
        var path = dir.Combine("d.json");
        File.WriteAllText(path, "null");

        var read = JsonFileStore<Doc>.TryRead(path);

        Assert.Equal(JsonReadStatus.Corrupt, read.Status);
        Assert.True(File.Exists(path));
        Assert.Empty(Directory.GetFiles(dir.Path, "*.corrupt-*"));
    }

    [Fact]
    public void Unreadable_file_yields_defaults_and_is_never_overwritten()
    {
        if (OperatingSystem.IsWindows() || Environment.UserName == "root")
        {
            return; // Needs a permission denial that cannot be produced portably.
        }

        using var dir = new TempDirectory();
        var path = dir.Combine("d.json");
        File.WriteAllText(path, "{\"name\":\"keep\"}");
        File.SetUnixFileMode(path, UnixFileMode.None);
        try
        {
            Assert.Equal(JsonReadStatus.Unreadable, JsonFileStore<Doc>.TryRead(path).Status);
            Assert.Empty(Directory.GetFiles(dir.Path, "*.corrupt-*"));

            var store = new JsonFileStore<Doc>(path);
            Assert.Equal("default", store.Load().Name);
            Assert.Equal(LoadIssue.Unreadable, store.LoadIssue);
            Assert.False(store.Save(new Doc { Name = "new" }));
        }
        finally
        {
            File.SetUnixFileMode(path, UnixFileMode.UserRead | UnixFileMode.UserWrite);
        }

        Assert.Contains("keep", File.ReadAllText(path));
    }

    [Fact]
    public void Failed_serialization_keeps_old_file_and_leaves_no_temp()
    {
        using var dir = new TempDirectory();
        var path = dir.Combine("d.json");
        File.WriteAllText(path, "old");

        Assert.Throws<InvalidOperationException>(() => new JsonFileStore<Exploding>(path).Save(new Exploding()));

        Assert.Equal("old", File.ReadAllText(path));
        Assert.Equal(new[] { path }, Directory.GetFileSystemEntries(dir.Path));
    }

    [Fact]
    public void Failed_replace_cleans_up_temp_file()
    {
        using var dir = new TempDirectory();
        var path = dir.Combine("d.json");
        Directory.CreateDirectory(path); // a directory squatting on the target makes the replace fail

        Assert.ThrowsAny<Exception>(() => new JsonFileStore<Doc>(path).Save(new Doc()));

        Assert.Equal(new[] { path }, Directory.GetFileSystemEntries(dir.Path));
    }

    [Fact]
    public void Unknown_keys_survive_through_extension_data()
    {
        using var dir = new TempDirectory();
        var path = dir.Combine("s.json");
        File.WriteAllText(path, "{\"theme\":\"light\",\"future\":{\"a\":1}}");
        var store = new SettingsStore(new AppPaths(dir.Path));
        Directory.CreateDirectory(dir.Combine("SeriesOrganizer"));
        File.Copy(path, new AppPaths(dir.Path).SettingsFile);

        var reloaded = new SettingsStore(new AppPaths(dir.Path));
        reloaded.Settings.LastRootFolder = "r";
        reloaded.Save();

        using var json = JsonDocument.Parse(File.ReadAllText(new AppPaths(dir.Path).SettingsFile));
        Assert.Equal(1, json.RootElement.GetProperty("future").GetProperty("a").GetInt32());
        Assert.Equal("light", json.RootElement.GetProperty("theme").GetString());
        Assert.NotNull(store);
    }
}
