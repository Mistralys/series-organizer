using System.Text.RegularExpressions;
using System.Xml.Linq;

namespace SeriesOrganizer.Tests.Localization;

[Collection("Localization")]
public partial class StringsCompletenessTests
{
    private static string AppDirectory()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null && !Directory.Exists(Path.Combine(dir.FullName, "SeriesOrganizer.App")))
        {
            dir = dir.Parent;
        }

        return dir is null
            ? throw new InvalidOperationException("SeriesOrganizer.App directory not found above the test output.")
            : Path.Combine(dir.FullName, "SeriesOrganizer.App");
    }

    private static HashSet<string> ResourceKeys() =>
        XDocument.Load(Path.Combine(AppDirectory(), "Localization", "Strings.resx"))
            .Root!.Elements("data").Select(e => (string)e.Attribute("name")!).ToHashSet(StringComparer.Ordinal);

    private static IEnumerable<string> Files(string folder, string pattern)
    {
        var path = Path.Combine(AppDirectory(), folder);
        return Directory.Exists(path) ? Directory.EnumerateFiles(path, pattern) : Enumerable.Empty<string>();
    }

    /// <summary>Every .cs and .axaml of the App project except the localization infrastructure's own sources.</summary>
    private static IEnumerable<string> AllSources()
    {
        var app = AppDirectory();
        var skipped = Path.Combine(app, "Localization") + Path.DirectorySeparatorChar;
        var separators = new[] { Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar };
        return Directory.EnumerateFiles(app, "*.*", SearchOption.AllDirectories)
            .Where(f => f.EndsWith(".cs", StringComparison.Ordinal) || f.EndsWith(".axaml", StringComparison.Ordinal))
            .Where(f => !f.StartsWith(skipped, StringComparison.Ordinal))
            .Where(f => !Path.GetRelativePath(app, f).Split(separators).Any(p => p is "obj" or "bin"));
    }

    [GeneratedRegex(@"\{loc:T\s+(?:Key=)?([A-Za-z0-9_]+)\s*\}")]
    private static partial Regex XamlKey();

    [GeneratedRegex(@"\.(Format|FormatPlural)\(\s*""([A-Za-z0-9_]+)""")]
    private static partial Regex CodeKey();

    [GeneratedRegex(@"\b(?:Text|Content)=""(?!\{)[^""]*""")]
    private static partial Regex LiteralText();

    [Fact]
    public void Resource_file_has_unique_keys()
    {
        var names = XDocument.Load(Path.Combine(AppDirectory(), "Localization", "Strings.resx"))
            .Root!.Elements("data").Select(e => (string)e.Attribute("name")!).ToList();

        Assert.Equal(names.Count, names.Distinct().Count());
    }

    [Fact]
    public void Every_xaml_key_exists()
    {
        var keys = ResourceKeys();
        var missing = AllSources().Where(f => f.EndsWith(".axaml", StringComparison.Ordinal))
            .SelectMany(f => XamlKey().Matches(File.ReadAllText(f)).Select(m => (File: Path.GetFileName(f), Key: m.Groups[1].Value)))
            .Where(x => !keys.Contains(x.Key))
            .Select(x => $"{x.File}: {x.Key}")
            .ToList();

        Assert.Empty(missing);
    }

    [Fact]
    public void Every_code_key_exists_and_plural_bases_are_complete()
    {
        var keys = ResourceKeys();
        var problems = new List<string>();

        foreach (var file in AllSources().Where(f => f.EndsWith(".cs", StringComparison.Ordinal)))
        {
            foreach (Match match in CodeKey().Matches(File.ReadAllText(file)))
            {
                var name = match.Groups[2].Value;
                var required = match.Groups[1].Value == "FormatPlural" ? new[] { name + "_One", name + "_Other" } : new[] { name };
                problems.AddRange(required.Where(k => !keys.Contains(k)).Select(k => $"{Path.GetFileName(file)}: {k}"));
            }
        }

        Assert.Empty(problems);
    }

    [Fact]
    public void Plural_keys_come_in_pairs()
    {
        var keys = ResourceKeys();
        var unpaired = keys
            .Where(k => k.EndsWith("_One", StringComparison.Ordinal) || k.EndsWith("_Other", StringComparison.Ordinal))
            .Where(k => !keys.Contains(k.EndsWith("_One", StringComparison.Ordinal) ? k[..^4] + "_Other" : k[..^6] + "_One"))
            .ToList();

        Assert.Empty(unpaired);
    }

    [Fact]
    public void Views_have_no_literal_text()
    {
        var literals = Files("Views", "*.axaml")
            .SelectMany(f => LiteralText().Matches(File.ReadAllText(f)).Select(m => $"{Path.GetFileName(f)}: {m.Value}"))
            .ToList();

        Assert.Empty(literals);
    }
}
