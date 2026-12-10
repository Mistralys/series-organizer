using SeriesOrganizer.Core.Models;

namespace SeriesOrganizer.Core.Storage;

public enum SeriesValidationCode
{
    Ok,
    EmptyName,
    InvalidName,
    DuplicateName,
    AliasConflict
}

/// <summary>The outcome of validating a new series. Carries no localized text.</summary>
public sealed record SeriesValidationResult(
    SeriesValidationCode Code,
    KnownSeries? ConflictingSeries = null,
    string? ConflictingAlias = null)
{
    public bool IsValid => Code == SeriesValidationCode.Ok;
}

/// <summary>Validates a new series against the naming rules and the existing series.</summary>
public static class SeriesValidator
{
    private static readonly char[] ForbiddenChars = { '\\', '/', ':', '*', '?', '"', '<', '>', '|' };

    /// <summary>Checks the name (it becomes a directory name on every OS) and the effective alias.</summary>
    public static SeriesValidationResult Validate(string? name, string? alias, IEnumerable<KnownSeries> existing)
    {
        ArgumentNullException.ThrowIfNull(existing);

        if (string.IsNullOrWhiteSpace(name))
        {
            return new SeriesValidationResult(SeriesValidationCode.EmptyName);
        }

        if (!IsValidDirectoryName(name))
        {
            return new SeriesValidationResult(SeriesValidationCode.InvalidName);
        }

        var existingList = existing.ToList();

        var duplicate = existingList.FirstOrDefault(s => s.Name.Equals(name, StringComparison.OrdinalIgnoreCase));
        if (duplicate != null)
        {
            return new SeriesValidationResult(SeriesValidationCode.DuplicateName, duplicate);
        }

        var effectiveAlias = string.IsNullOrWhiteSpace(alias) ? name.ToLowerInvariant() : alias.Trim();
        var conflicting = existingList.FirstOrDefault(s =>
            s.Aliases.Any(a => a.Equals(effectiveAlias, StringComparison.OrdinalIgnoreCase)));

        return conflicting != null
            ? new SeriesValidationResult(SeriesValidationCode.AliasConflict, conflicting, effectiveAlias)
            : new SeriesValidationResult(SeriesValidationCode.Ok);
    }

    private static bool IsValidDirectoryName(string name) =>
        name != "."
        && name != ".."
        && !name.EndsWith('.')
        && !name.EndsWith(' ')
        && name.IndexOfAny(ForbiddenChars) < 0
        && !name.Any(char.IsControl);
}
