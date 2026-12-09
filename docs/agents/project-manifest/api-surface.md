# Public API Surface

Signatures only. No implementation logic. Grouped by class.

---

## `Program` (static class) — `Program.cs`

```csharp
static class Program
{
    static List<string> VideoExtensions { get; }
    // Lazy-initialized; values: mkv, avi, mpg, mp4, wmv, mpeg, divx
}
```

---

## `Episode` — `Episode.cs`

```csharp
public class Episode
{
    public Episode(string sourceFile, string name, short season, short episode);

    public string Name { get; }
    public short EpisodeNumber { get; }
    public short SeasonNumber { get; }

    // File name without extension or path
    public string FileName { get; }

    // File name with extension, without path
    public string File { get; }

    // Full path to the source file
    public string FilePath { get; }

    // Non-matching filename tokens collected during scan (before and after SxxExx)
    public List<string> TrailingParts { get; set; }

    // Dot-separated: Name.SxxExx.trailing (e.g. "Show.Name.S01E03.720p")
    public string PrettyFilename { get; }

    // Zero-padded episode number string, e.g. "E03"
    public string EpisodeString { get; }

    // Zero-padded season number string, e.g. "S01"
    public string SeasonString { get; }

    // Returns: targetFolder\Name\Sxx\File
    public string GetTargetPath(string targetFolder);
}
```

---

## `EmptyFolder` — `EmptyFolder.cs`

```csharp
class EmptyFolder
{
    public EmptyFolder(string path, string rootPath);

    // Folder name without path (Path.GetFileName)
    public string Name { get; }

    // Path relative to rootPath; falls back to Name if path is not rooted under rootPath
    public string RelativePath { get; }

    // Deletes the directory recursively
    public void Delete();
}
```

---

## `KnownSeries` — `KnownSeries.cs`

```csharp
class KnownSeries
{
    public KnownSeries(string name, string aliases);

    public string Name { get; }

    // Pipe-delimited aliases; falls back to Name.ToLower() if empty
    public string Aliases { get; }

    // Aliases.Split('|')
    public string[] AliasList { get; }
}
```

---

## `SeriesRegistry` — `SeriesRegistry.cs`

```csharp
class SeriesRegistry
{
    // Returns the application-wide singleton; creates it on first call
    public static SeriesRegistry GetInstance();

    public List<KnownSeries> Series { get; }

    // Creates and adds a new KnownSeries entry; returns the new entry
    public KnownSeries Add(string name, string alias);

    public void Remove(KnownSeries series);
    public void Remove(List<KnownSeries> toDelete);

    // Serializes Series list to Settings.Default.series_names and calls Settings.Default.Save()
    public void Save();

    // Builds the "name;alias|name;alias" string without persisting; shared by Save() and the
    // constructor's startup repair check
    private string Serialize();
}
```

---

## `Main` (Form) — `Main.cs`

```csharp
public partial class Main : Form
{
    public Main();

    // Public collection of file paths that could not be matched during last scan
    public List<string> UnrecognizedSeries { get; }

    // Called by Series form on close; resets scan state and re-runs Scan()
    public void Handle_KnownSeriesChanged();
}
```

---

## `Series` (Form) — `Series.cs`

```csharp
public partial class Series : Form
{
    public Series(Main mainScreen);
}
```

---

## `Cleanup` (Form) — `Cleanup.cs`

```csharp
public partial class Cleanup : Form
{
    public Cleanup();
}
```

---

## `Copy` (Form) — `Copy.cs`

```csharp
public partial class Copy : Form
{
    public Copy();
}
```

---

## `Unrecognized` (Form) — `Unrecognized.cs`

```csharp
public partial class Unrecognized : Form
{
    public Unrecognized(Main mainScreen);
}
```
