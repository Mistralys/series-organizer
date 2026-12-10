using SeriesOrganizer.Core.Models;

namespace SeriesOrganizer.Core.Storage;

/// <summary>
/// Export and import of the series list. The format is the <c>series.json</c> document: a
/// <c>version</c> and a <c>series</c> array of <c>{ name, aliases }</c>; unknown keys are preserved.
/// </summary>
public static class SeriesListFile
{
    /// <summary>Writes the registry to <paramref name="path"/> atomically.</summary>
    /// <exception cref="IOException">Writing failed; any existing file is unchanged.</exception>
    /// <exception cref="UnauthorizedAccessException">Writing was denied; any existing file is unchanged.</exception>
    public static void Export(SeriesRegistry registry, string path)
    {
        ArgumentNullException.ThrowIfNull(registry);
        ArgumentException.ThrowIfNullOrWhiteSpace(path);

        new JsonFileStore<SeriesRegistry.SeriesFile>(path).Save(registry.CreateSnapshot());
    }

    /// <summary>
    /// Validates every entry of the file, adds the valid ones to the registry (one save) and reports the rest.
    /// The file itself is never modified. On failure the registry is unchanged.
    /// </summary>
    /// <exception cref="SeriesListFileException">The file is missing, unreadable, malformed or of an unsupported version.</exception>
    /// <exception cref="IOException">Saving the registry failed; nothing was added.</exception>
    public static ImportReport Import(SeriesRegistry registry, string path)
    {
        ArgumentNullException.ThrowIfNull(registry);
        ArgumentException.ThrowIfNullOrWhiteSpace(path);

        var read = JsonFileStore<SeriesRegistry.SeriesFile>.TryRead(path);
        switch (read.Status)
        {
            case JsonReadStatus.Missing:
                throw new SeriesListFileException(SeriesListFileFailure.Missing, path);
            case JsonReadStatus.Unreadable:
                throw new SeriesListFileException(SeriesListFileFailure.Unreadable, path, read.Error);
            case JsonReadStatus.Corrupt:
                throw new SeriesListFileException(SeriesListFileFailure.Malformed, path, read.Error);
        }

        var document = read.Value!;
        if (document.Version != SeriesRegistry.SeriesFile.CurrentVersion)
        {
            throw new SeriesListFileException(SeriesListFileFailure.UnsupportedVersion, path, "version " + document.Version);
        }

        var report = new ImportReport();
        var working = registry.Series.ToList();
        var accepted = new List<KnownSeries>();
        var entries = document.Series ?? new List<SeriesRegistry.SeriesEntry>();

        for (var i = 0; i < entries.Count; i++)
        {
            var entry = entries[i];
            var name = entry?.Name?.Trim();
            var aliases = (entry?.Aliases ?? new List<string>())
                .Select(a => a?.Trim() ?? string.Empty)
                .Where(a => a.Length > 0)
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList();

            var result = Validate(name, aliases, working);
            switch (result.Code)
            {
                case SeriesValidationCode.Ok:
                    var item = new KnownSeries(name!, aliases);
                    working.Add(item);
                    accepted.Add(item);
                    report.AddAdded(item.Name);
                    break;
                case SeriesValidationCode.DuplicateName:
                    report.AddDuplicate(name!);
                    break;
                case SeriesValidationCode.AliasConflict:
                    report.AddAliasConflict(name!);
                    break;
                default:
                    report.AddInvalid(new InvalidImportEntry(i, entry?.Name, result.Code));
                    break;
            }
        }

        registry.AddRange(accepted, document.ExtensionData);

        return report;
    }

    private static SeriesValidationResult Validate(string? name, IReadOnlyList<string> aliases, IReadOnlyList<KnownSeries> existing)
    {
        if (aliases.Count == 0)
        {
            return SeriesValidator.Validate(name, null, existing);
        }

        foreach (var alias in aliases)
        {
            var result = SeriesValidator.Validate(name, alias, existing);
            if (!result.IsValid)
            {
                return result;
            }
        }

        return new SeriesValidationResult(SeriesValidationCode.Ok);
    }
}
