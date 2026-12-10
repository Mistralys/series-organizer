using System.Text.RegularExpressions;
using SeriesOrganizer.App.Localization;

namespace SeriesOrganizer.Tests.Build;

public class RepositoryHygieneTests
{
    private static readonly string Root = FindRoot();

    private static string FindRoot()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir != null && !File.Exists(Path.Combine(dir.FullName, "SeriesOrganizer.sln")))
        {
            dir = dir.Parent;
        }

        return dir?.FullName ?? throw new InvalidOperationException("SeriesOrganizer.sln not found above " + AppContext.BaseDirectory);
    }

    private static string Read(params string[] parts) => File.ReadAllText(Path.Combine(new[] { Root }.Concat(parts).ToArray()));

    [Fact]
    public void Solution_lists_exactly_the_three_projects()
    {
        var names = Regex.Matches(Read("SeriesOrganizer.sln"), "^Project\\(\"[^\"]+\"\\) = \"([^\"]+)\"", RegexOptions.Multiline)
            .Select(m => m.Groups[1].Value)
            .OrderBy(n => n, StringComparer.Ordinal)
            .ToArray();

        Assert.Equal(new[] { "SeriesOrganizer.App", "SeriesOrganizer.Core", "SeriesOrganizer.Tests" }, names);
    }

    [Fact]
    public void Legacy_winforms_folder_is_absent()
    {
        Assert.False(Directory.Exists(Path.Combine(Root, "SeriesOrganizer")));
    }

    [Theory]
    [InlineData("ubuntu")]
    [InlineData("windows")]
    [InlineData("macos")]
    [InlineData("win-x64")]
    [InlineData("linux-x64")]
    [InlineData("osx-arm64")]
    [InlineData("osx-x64")]
    public void Ci_workflow_mentions_runner_or_runtime_identifier(string token)
    {
        Assert.Contains(token, Read(".github", "workflows", "ci.yml"));
    }

    [Fact]
    public void Ci_workflow_does_not_reference_legacy_project()
    {
        Assert.DoesNotMatch(@"SeriesOrganizer[/\\]SeriesOrganizer\.csproj", Read(".github", "workflows", "ci.yml"));
    }

    [Theory]
    [InlineData("Windows only")]
    [InlineData("robocopy")]
    [InlineData("ObjectListView")]
    public void Readme_has_no_stale_terms(string term)
    {
        Assert.DoesNotContain(term, Read("README.md"), StringComparison.OrdinalIgnoreCase);
    }

    private static readonly string[] WinFormsEraTerms = { "Windows only", "robocopy", "ObjectListView" };

    private static IEnumerable<string> ScannedDocuments()
    {
        yield return Path.Combine(Root, "README.md");
        yield return Path.Combine(Root, "AGENTS.md");
        foreach (var file in Directory.GetFiles(Path.Combine(Root, "docs", "agents", "project-manifest"), "*.md"))
        {
            if (!string.Equals(Path.GetFileName(file), "curation-log.md", StringComparison.OrdinalIgnoreCase))
            {
                yield return file;
            }
        }
    }

    [Fact]
    public void Scanned_documents_contain_no_winforms_era_terms()
    {
        var hits = (from file in ScannedDocuments()
                    let text = File.ReadAllText(file)
                    from term in WinFormsEraTerms
                    where text.Contains(term, StringComparison.OrdinalIgnoreCase)
                    select Path.GetFileName(file) + ": " + term).ToArray();

        Assert.Empty(hits);
    }

    [Fact]
    public void Curation_log_is_excluded_from_the_scan()
    {
        Assert.DoesNotContain(ScannedDocuments(), f => Path.GetFileName(f) == "curation-log.md");
    }

    [Fact]
    public void Agents_file_has_a_single_maintenance_table()
    {
        var count = Regex.Matches(Read("AGENTS.md"), @"^\|\s*Change Made\s*\|", RegexOptions.Multiline).Count;

        Assert.Equal(1, count);
    }

    [Fact]
    public void Every_strings_resx_is_listed_in_file_tree()
    {
        var fileTree = Read("docs", "agents", "project-manifest", "file-tree.md");
        var resx = Directory.GetFiles(Path.Combine(Root, "SeriesOrganizer.App"), "Strings*.resx", SearchOption.AllDirectories)
            .Where(f => !f.Contains(Path.DirectorySeparatorChar + "obj" + Path.DirectorySeparatorChar)
                        && !f.Contains(Path.DirectorySeparatorChar + "bin" + Path.DirectorySeparatorChar))
            .Select(Path.GetFileName)
            .ToArray();

        Assert.NotEmpty(resx);
        foreach (var name in resx)
        {
            Assert.Contains(name!, fileTree);
        }
    }

    private static bool ListsCode(string constraints, string code) => constraints.Contains("`" + code + "`", StringComparison.Ordinal);

    [Fact]
    public void Every_language_code_is_listed_in_constraints()
    {
        var constraints = Read("docs", "agents", "project-manifest", "constraints.md");

        foreach (var code in LanguageCatalog.Codes)
        {
            Assert.True(ListsCode(constraints, code), "constraints.md does not list `" + code + "`");
        }
    }

    [Fact]
    public void Unlisted_language_code_would_fail_the_constraints_check()
    {
        var constraints = Read("docs", "agents", "project-manifest", "constraints.md");

        Assert.False(ListsCode(constraints, "zz"));
    }
}
