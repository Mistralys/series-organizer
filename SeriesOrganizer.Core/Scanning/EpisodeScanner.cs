using System.Globalization;
using System.Text.RegularExpressions;
using SeriesOrganizer.Core.Media;
using SeriesOrganizer.Core.Models;

namespace SeriesOrganizer.Core.Scanning;

/// <summary>Scans a folder tree for video files and recognises episodes of known series.</summary>
public static class EpisodeScanner
{
    private const int YearSpan = 20;

    private static readonly Regex EpisodeToken = new(
        @"\A[s]([0-9]+)[e]([0-9]+)\z|\A([0-9]{3})\z",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

    private static readonly EnumerationOptions Options = new()
    {
        RecurseSubdirectories = true,
        IgnoreInaccessible = true,
        AttributesToSkip = 0
    };

    /// <exception cref="OperationCanceledException">The token was cancelled.</exception>
    public static ScanResult Scan(
        string? rootFolder,
        IEnumerable<KnownSeries> series,
        int referenceYear,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(series);

        var episodes = new List<Episode>();
        var unrecognized = new List<string>();
        var issues = new List<ScanIssue>();

        if (string.IsNullOrWhiteSpace(rootFolder))
        {
            issues.Add(new ScanIssue(ScanIssueCode.RootFolderNotSpecified));
            return new ScanResult(episodes, unrecognized, issues);
        }

        if (!Directory.Exists(rootFolder))
        {
            issues.Add(new ScanIssue(ScanIssueCode.RootFolderNotFound, rootFolder));
            return new ScanResult(episodes, unrecognized, issues);
        }

        var seriesList = series.ToList();

        try
        {
            foreach (var file in Directory.EnumerateFiles(rootFolder, "*", Options))
            {
                cancellationToken.ThrowIfCancellationRequested();

                if (!MediaExtensions.IsVideo(Path.GetExtension(file)))
                {
                    continue;
                }

                var episode = Recognize(file, seriesList, referenceYear, out var recognized);
                if (!recognized)
                {
                    unrecognized.Add(file);
                }
                else if (episode != null)
                {
                    episodes.Add(episode);
                }
            }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            issues.Add(new ScanIssue(ScanIssueCode.EnumerationFailed, rootFolder, ex.Message));
        }

        return new ScanResult(episodes, unrecognized, issues);
    }

    private static Episode? Recognize(string file, List<KnownSeries> series, int referenceYear, out bool recognized)
    {
        var search = SeriesMatcher.Normalize(Path.GetFileNameWithoutExtension(file));
        var found = SeriesMatcher.FindSeries(series, search);

        recognized = found != null;
        if (found == null)
        {
            return null;
        }

        search = SeriesMatcher.StripAliases(search, found.Aliases);

        var keepParts = new List<string>();
        short season = 0, number = 0;
        var matched = false;

        foreach (var token in search.Split(' ', StringSplitOptions.RemoveEmptyEntries))
        {
            if (IsYearToken(token, referenceYear))
            {
                continue;
            }

            if (!matched && TryParseEpisode(token, out season, out number))
            {
                matched = true;
                continue;
            }

            keepParts.Add(token);
        }

        return matched ? new Episode(file, found.Name, season, number, keepParts) : null;
    }

    private static bool TryParseEpisode(string token, out short season, out short episode)
    {
        season = 0;
        episode = 0;

        var match = EpisodeToken.Match(token);
        if (!match.Success)
        {
            return false;
        }

        string seasonText, episodeText;
        if (match.Groups[3].Length > 0)
        {
            var digits = match.Groups[3].Value;
            seasonText = digits.Substring(0, 1);
            episodeText = digits.Substring(1);
        }
        else
        {
            seasonText = match.Groups[1].Value;
            episodeText = match.Groups[2].Value;
        }

        return short.TryParse(seasonText, NumberStyles.None, CultureInfo.InvariantCulture, out season)
               && short.TryParse(episodeText, NumberStyles.None, CultureInfo.InvariantCulture, out episode);
    }

    private static bool IsYearToken(string token, int referenceYear)
    {
        if (token.Length == 6
            && ((token[0] == '(' && token[5] == ')') || (token[0] == '[' && token[5] == ']')))
        {
            token = token.Substring(1, 4);
        }

        return token.Length == 4
               && int.TryParse(token, NumberStyles.None, CultureInfo.InvariantCulture, out var year)
               && year >= referenceYear - YearSpan
               && year <= referenceYear;
    }
}
