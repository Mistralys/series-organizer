using System.Text.Json;
using System.Text.Json.Serialization;
using SeriesOrganizer.Core.Models;

namespace SeriesOrganizer.Core.Storage;

/// <summary>The known series, persisted to <c>series.json</c>. Every change is saved immediately.</summary>
public sealed class SeriesRegistry
{
    private readonly JsonFileStore<SeriesFile> store;
    private readonly SeriesFile file;
    private readonly List<KnownSeries> series;

    public SeriesRegistry(AppPaths paths)
    {
        ArgumentNullException.ThrowIfNull(paths);

        store = new JsonFileStore<SeriesFile>(paths.SeriesFile);
        file = store.Load();
        series = file.Series
            .Where(e => !string.IsNullOrEmpty(e.Name))
            .Select(e => new KnownSeries(e.Name, e.Aliases))
            .ToList();
    }

    /// <summary>Raised after the list changed and was saved.</summary>
    public event EventHandler? Changed;

    /// <summary>The series in insertion order.</summary>
    public IReadOnlyList<KnownSeries> Series => series;

    /// <summary>The problem met while loading, if any.</summary>
    public LoadIssue LoadIssue => store.LoadIssue;

    /// <summary>Adds a series with an optional single alias and saves. Validation is the caller's job (see <see cref="SeriesValidator"/>).</summary>
    /// <exception cref="IOException">Saving failed; the series was not added.</exception>
    public KnownSeries Add(string name, string? alias = null)
    {
        var item = new KnownSeries(name, string.IsNullOrEmpty(alias) ? null : new[] { alias });

        return Add(item);
    }

    /// <exception cref="IOException">Saving failed; the series was not added.</exception>
    public KnownSeries Add(KnownSeries item)
    {
        ArgumentNullException.ThrowIfNull(item);

        series.Add(item);
        CommitOrRollback(() => series.Remove(item));

        return item;
    }

    /// <summary>
    /// Adds several series and saves once. Unknown top-level keys from an imported file are merged into the
    /// document so a later save keeps them. Validation is the caller's job.
    /// </summary>
    /// <exception cref="IOException">Saving failed; nothing was added.</exception>
    public void AddRange(IEnumerable<KnownSeries> items, IReadOnlyDictionary<string, JsonElement>? extensionData = null)
    {
        ArgumentNullException.ThrowIfNull(items);

        var added = items.ToList();
        var previousExtension = file.ExtensionData;
        if (added.Count == 0 && (extensionData == null || extensionData.Count == 0))
        {
            return;
        }

        if (extensionData is { Count: > 0 })
        {
            var merged = previousExtension == null
                ? new Dictionary<string, JsonElement>()
                : new Dictionary<string, JsonElement>(previousExtension);
            foreach (var pair in extensionData)
            {
                merged.TryAdd(pair.Key, pair.Value);
            }

            file.ExtensionData = merged;
        }

        series.AddRange(added);
        CommitOrRollback(() =>
        {
            foreach (var item in added)
            {
                series.Remove(item);
            }

            file.ExtensionData = previousExtension;
        });
    }

    /// <summary>A copy of the current document (series plus preserved unknown keys), suitable for export.</summary>
    public SeriesFile CreateSnapshot() => new()
    {
        Version = SeriesFile.CurrentVersion,
        Series = series.Select(s => new SeriesEntry { Name = s.Name, Aliases = s.ConfiguredAliases.ToList() }).ToList(),
        ExtensionData = file.ExtensionData == null ? null : new Dictionary<string, JsonElement>(file.ExtensionData)
    };

    /// <exception cref="IOException">Saving failed; the series was not removed.</exception>
    public bool Remove(KnownSeries item) => Remove(new[] { item });

    /// <exception cref="IOException">Saving failed; nothing was removed.</exception>
    public bool Remove(IEnumerable<KnownSeries> items)
    {
        ArgumentNullException.ThrowIfNull(items);

        var snapshot = series.ToList();
        var removed = items.Count(series.Remove);
        if (removed == 0)
        {
            return false;
        }

        CommitOrRollback(() =>
        {
            series.Clear();
            series.AddRange(snapshot);
        });

        return true;
    }

    private void CommitOrRollback(Action rollback)
    {
        try
        {
            file.Version = SeriesFile.CurrentVersion;
            file.Series = series.Select(s => new SeriesEntry { Name = s.Name, Aliases = s.ConfiguredAliases.ToList() }).ToList();
            store.Save(file);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            rollback();
            throw;
        }

        Changed?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>The <c>series.json</c> document.</summary>
    public sealed class SeriesFile
    {
        public const int CurrentVersion = 1;

        /// <summary>The format version; a file without the key is a version 1 file.</summary>
        public int Version { get; set; } = CurrentVersion;

        public List<SeriesEntry> Series { get; set; } = new();

        [JsonExtensionData]
        public Dictionary<string, JsonElement>? ExtensionData { get; set; }
    }

    public sealed class SeriesEntry
    {
        public string Name { get; set; } = string.Empty;

        public List<string> Aliases { get; set; } = new();
    }
}
