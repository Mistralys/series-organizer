namespace SeriesOrganizer.App.Localization;

/// <summary>How a language chooses between the <c>_One</c> and <c>_Other</c> plural variants.</summary>
public enum PluralRule
{
    /// <summary>One only for exactly 1 (English, German).</summary>
    OneIsExactlyOne,

    /// <summary>One for 0 and 1 (French).</summary>
    OneIsZeroOrOne,
}

/// <summary>A supported UI language: two-letter code, native display name and plural rule.</summary>
public sealed record LanguageInfo(string Code, string NativeName, PluralRule PluralRule);

/// <summary>
/// The single registry of supported UI languages. Native names are code constants, the deliberate exception to
/// "every user-visible string lives in <c>Strings.resx</c>". Adding a language is one entry here plus one resx.
/// </summary>
public static class LanguageCatalog
{
    private static readonly LanguageInfo[] Entries =
    {
        new("en", "English", PluralRule.OneIsExactlyOne),
        new("de", "Deutsch", PluralRule.OneIsExactlyOne),
        new("fr", "Français", PluralRule.OneIsZeroOrOne),
    };

    private static readonly string[] CodeList = Entries.Select(e => e.Code).ToArray();

    public static IReadOnlyList<LanguageInfo> All => Entries;

    public static IReadOnlyList<string> Codes => CodeList;

    /// <summary>Returns the entry for <paramref name="code"/> (case-insensitive), or null when unsupported.</summary>
    public static LanguageInfo? Find(string? code)
    {
        var normalized = code?.Trim();
        return normalized is null
            ? null
            : Entries.FirstOrDefault(e => string.Equals(e.Code, normalized, StringComparison.OrdinalIgnoreCase));
    }

    /// <summary>Returns "One" or "Other" for <paramref name="count"/>; unknown languages use the English rule.</summary>
    public static string PluralSuffix(string language, long count)
    {
        var rule = Find(language)?.PluralRule ?? PluralRule.OneIsExactlyOne;
        var isOne = rule == PluralRule.OneIsZeroOrOne ? count is 0 or 1 : count == 1;
        return isOne ? "One" : "Other";
    }
}
