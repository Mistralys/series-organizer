namespace SeriesOrganizer.Core.Models;

/// <summary>
/// A series the user has registered, with the aliases used to recognise it in file names.
/// </summary>
public sealed class KnownSeries
{
    private readonly IReadOnlyList<string> aliases;

    public KnownSeries(string name, IEnumerable<string>? aliases = null)
    {
        ArgumentNullException.ThrowIfNull(name);

        Name = name;
        this.aliases = (aliases ?? Enumerable.Empty<string>())
            .Where(a => !string.IsNullOrEmpty(a))
            .ToList();
    }

    public string Name { get; }

    /// <summary>The aliases as configured by the user; empty when the name fallback applies. Used for persistence.</summary>
    public IReadOnlyList<string> ConfiguredAliases => aliases;

    /// <summary>
    /// The effective aliases: the configured ones, or the lowercased series name when none are set.
    /// </summary>
    public IReadOnlyList<string> Aliases =>
        aliases.Count == 0 ? new[] { Name.ToLowerInvariant() } : aliases;
}
