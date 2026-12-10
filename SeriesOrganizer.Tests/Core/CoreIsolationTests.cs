using SeriesOrganizer.Core;

namespace SeriesOrganizer.Tests.Core;

public class CoreIsolationTests
{
    [Fact]
    public void Core_references_no_UI_assemblies()
    {
        var refs = CoreAssembly.Assembly.GetReferencedAssemblies().Select(a => a.Name ?? string.Empty);

        Assert.DoesNotContain(refs, n => n.StartsWith("Avalonia", StringComparison.OrdinalIgnoreCase));
        Assert.DoesNotContain(refs, n => n.Contains("System.Windows.Forms", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public void Core_sources_contain_no_windows_specific_literals()
    {
        var dir = FindCoreDirectory();
        var files = Directory.EnumerateFiles(dir, "*.cs", SearchOption.AllDirectories)
            .Where(f => !f.Contains(Path.DirectorySeparatorChar + "obj" + Path.DirectorySeparatorChar)
                        && !f.Contains(Path.DirectorySeparatorChar + "bin" + Path.DirectorySeparatorChar))
            .ToList();

        Assert.NotEmpty(files);

        foreach (var file in files)
        {
            var text = File.ReadAllText(file);
            Assert.False(text.Contains("\"\\\\\""), file + ": backslash path literal");
            Assert.False(text.Contains("cmd.exe", StringComparison.OrdinalIgnoreCase), file + ": cmd.exe");
            Assert.False(text.Contains("robocopy", StringComparison.OrdinalIgnoreCase), file + ": robocopy");
        }
    }

    private static string FindCoreDirectory()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir != null)
        {
            var candidate = Path.Combine(dir.FullName, "SeriesOrganizer.Core");
            if (File.Exists(Path.Combine(candidate, "SeriesOrganizer.Core.csproj")))
            {
                return candidate;
            }
            dir = dir.Parent;
        }

        throw new DirectoryNotFoundException("SeriesOrganizer.Core source directory not found.");
    }
}
