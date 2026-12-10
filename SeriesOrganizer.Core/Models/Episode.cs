namespace SeriesOrganizer.Core.Models;

/// <summary>
/// A recognised episode file belonging to a series.
/// </summary>
public sealed class Episode
{
    public Episode(string sourceFile, string name, short season, short episode, IEnumerable<string>? trailingParts = null)
    {
        ArgumentNullException.ThrowIfNull(sourceFile);
        ArgumentNullException.ThrowIfNull(name);

        FilePath = sourceFile;
        Name = name;
        SeasonNumber = season;
        EpisodeNumber = episode;
        TrailingParts = trailingParts?.ToList() ?? new List<string>();
    }

    public string Name { get; }

    public short EpisodeNumber { get; }

    public short SeasonNumber { get; }

    /// <summary>The full path to the source file.</summary>
    public string FilePath { get; }

    /// <summary>The file name without extension nor path.</summary>
    public string FileName => Path.GetFileNameWithoutExtension(FilePath);

    /// <summary>The file name with extension, without the path.</summary>
    public string File => Path.GetFileName(FilePath);

    /// <summary>Name parts that followed the season/episode marker in the source file name.</summary>
    public List<string> TrailingParts { get; set; }

    public string PrettyFilename
    {
        get
        {
            var parts = new List<string> { Name, SeasonString + EpisodeString };
            parts.AddRange(TrailingParts);

            return string.Join(" ", parts).Replace(" ", ".");
        }
    }

    public string EpisodeString => "E" + EpisodeNumber.ToString("D2");

    public string SeasonString => "S" + SeasonNumber.ToString("D2");

    /// <summary>Target path: <c>{targetFolder}/{Name}/{SeasonString}/{File}</c> using the platform separator.</summary>
    public string GetTargetPath(string targetFolder) =>
        Path.Combine(targetFolder, Name, SeasonString, File);
}
