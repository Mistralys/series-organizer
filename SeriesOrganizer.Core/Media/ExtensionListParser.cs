using System.Text.RegularExpressions;

namespace SeriesOrganizer.Core.Media;

/// <summary>Result of <see cref="ExtensionListParser.Parse"/>.</summary>
/// <param name="Extensions">Valid, normalised, distinct extensions in input order.</param>
/// <param name="Invalid">Rejected tokens, exactly as written.</param>
public sealed record ExtensionListParseResult(IReadOnlyList<string> Extensions, IReadOnlyList<string> Invalid);

/// <summary>Turns free text into valid and invalid file extension tokens, using the shared normalisation rule.</summary>
public static class ExtensionListParser
{
    private static readonly Regex Separators = new(@"[,;\s]+", RegexOptions.Compiled);

    private static readonly Regex ValidToken = new(@"^[A-Za-z0-9_-]{1,16}$", RegexOptions.Compiled);

    /// <summary>
    /// Splits free text on commas, semicolons and whitespace and normalises each token with
    /// <see cref="MediaExtensions.NormalizeExtension"/>. A token is valid only when the normalised form is
    /// 1-16 ASCII letters, digits, '-' or '_'; valid tokens are de-duplicated in input order and
    /// invalid tokens are reported exactly as written.
    /// </summary>
    public static ExtensionListParseResult Parse(string? text)
    {
        var valid = new List<string>();
        var invalid = new List<string>();

        foreach (var token in Separators.Split(text ?? string.Empty))
        {
            if (token.Length == 0)
            {
                continue;
            }

            var normalized = MediaExtensions.NormalizeExtension(token);
            if (!ValidToken.IsMatch(normalized))
            {
                invalid.Add(token);
            }
            else if (!valid.Contains(normalized))
            {
                valid.Add(normalized);
            }
        }

        return new ExtensionListParseResult(valid, invalid);
    }

    /// <summary>Comma-separated display text for the given extensions.</summary>
    public static string Format(IEnumerable<string> extensions)
    {
        ArgumentNullException.ThrowIfNull(extensions);
        return string.Join(", ", extensions);
    }
}
