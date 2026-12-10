using SeriesOrganizer.Core.Models;

namespace SeriesOrganizer.Core.Scanning;

/// <summary>
/// Recognises which known series a file name belongs to and strips the series name from it.
/// Matching is case-insensitive and aligned to word boundaries (a space or the string edge).
/// </summary>
public static class SeriesMatcher
{
    /// <summary>Dots become spaces and the text is lowercased.</summary>
    public static string Normalize(string baseName)
    {
        ArgumentNullException.ThrowIfNull(baseName);

        return baseName.Replace('.', ' ').ToLowerInvariant();
    }

    /// <summary>
    /// Finds the first series (registry order), then first alias (alias order), that occurs on
    /// word boundaries in the normalised text. Returns null when none matches.
    /// </summary>
    public static KnownSeries? FindSeries(IEnumerable<KnownSeries> series, string normalized)
    {
        ArgumentNullException.ThrowIfNull(series);
        ArgumentNullException.ThrowIfNull(normalized);

        foreach (var item in series)
        {
            foreach (var alias in item.Aliases)
            {
                if (ContainsAlias(normalized, NormalizeAlias(alias)))
                {
                    return item;
                }
            }
        }

        return null;
    }

    /// <summary>
    /// True when the alias occurs on word boundaries. A non-boundary occurrence does not end the
    /// search: later occurrences are still examined.
    /// </summary>
    public static bool ContainsAlias(string normalized, string alias)
    {
        if (alias.Length == 0)
        {
            return false;
        }

        var pos = 0;
        while ((pos = normalized.IndexOf(alias, pos, StringComparison.Ordinal)) >= 0)
        {
            if (IsBoundaryAligned(normalized, pos, alias.Length))
            {
                return true;
            }

            pos += alias.Length;
        }

        return false;
    }

    /// <summary>Removes every boundary-aligned occurrence of each alias from the normalised text.</summary>
    public static string StripAliases(string normalized, IEnumerable<string> aliases)
    {
        ArgumentNullException.ThrowIfNull(normalized);
        ArgumentNullException.ThrowIfNull(aliases);

        foreach (var raw in aliases)
        {
            var alias = NormalizeAlias(raw);
            if (alias.Length == 0)
            {
                continue;
            }

            var pos = 0;
            while ((pos = normalized.IndexOf(alias, pos, StringComparison.Ordinal)) >= 0)
            {
                if (IsBoundaryAligned(normalized, pos, alias.Length))
                {
                    normalized = normalized.Remove(pos, alias.Length);
                }
                else
                {
                    pos += alias.Length;
                }
            }
        }

        return normalized;
    }

    private static string NormalizeAlias(string alias) => alias.ToLowerInvariant();

    private static bool IsBoundaryAligned(string text, int pos, int length)
    {
        var startOk = pos == 0 || text[pos - 1] == ' ';
        var endOk = pos + length == text.Length || text[pos + length] == ' ';

        return startOk && endOk;
    }
}
