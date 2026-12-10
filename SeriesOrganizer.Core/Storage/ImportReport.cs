namespace SeriesOrganizer.Core.Storage;

/// <summary>An imported entry that failed validation (empty or unusable name).</summary>
/// <param name="Index">Zero-based position of the entry in the file.</param>
public sealed record InvalidImportEntry(int Index, string? Name, SeriesValidationCode Code);

/// <summary>The outcome of a series list import.</summary>
public sealed class ImportReport
{
    private readonly List<string> added = new();
    private readonly List<string> duplicates = new();
    private readonly List<string> aliasConflicts = new();
    private readonly List<InvalidImportEntry> invalid = new();

    public IReadOnlyList<string> Added => added;

    /// <summary>Names skipped because a series of that name already existed.</summary>
    public IReadOnlyList<string> SkippedDuplicates => duplicates;

    /// <summary>Names skipped because an alias belongs to another series.</summary>
    public IReadOnlyList<string> SkippedAliasConflicts => aliasConflicts;

    public IReadOnlyList<InvalidImportEntry> Invalid => invalid;

    internal void AddAdded(string name) => added.Add(name);

    internal void AddDuplicate(string name) => duplicates.Add(name);

    internal void AddAliasConflict(string name) => aliasConflicts.Add(name);

    internal void AddInvalid(InvalidImportEntry entry) => invalid.Add(entry);
}
