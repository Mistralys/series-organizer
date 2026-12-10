using SeriesOrganizer.Core.Models;

namespace SeriesOrganizer.Tests.Core;

public class EmptyFolderTests
{
    private static string P(params string[] parts) =>
        Path.Combine([Path.DirectorySeparatorChar.ToString(), "lib", .. parts]);

    [Fact]
    public void RelativePath_for_nested_folder()
    {
        var folder = new EmptyFolder(P("Show", "S01"), P());

        Assert.Equal(Path.Combine("Show", "S01"), folder.RelativePath);
        Assert.Equal("S01", folder.Name);
    }

    [Fact]
    public void RelativePath_falls_back_to_name_for_prefix_only_sibling()
    {
        var folder = new EmptyFolder(P("Show"), P("Sho"));

        Assert.Equal("Show", folder.RelativePath);
    }

    [Fact]
    public void RelativePath_falls_back_to_name_outside_root()
    {
        var folder = new EmptyFolder(Path.Combine(Path.DirectorySeparatorChar.ToString(), "other", "Thing"), P());

        Assert.Equal("Thing", folder.RelativePath);
    }

    [Fact]
    public void Protected_files_are_exposed_in_order()
    {
        var folder = new EmptyFolder(P("Show"), P());
        Assert.Empty(folder.ProtectedFiles);
        Assert.Equal(0, folder.ProtectedCount);

        folder.SetProtectedFiles(new[] { "b.exe", "a.dll" });

        Assert.Equal(new[] { "b.exe", "a.dll" }, folder.ProtectedFiles);
        Assert.Equal(2, folder.ProtectedCount);
    }

    [Fact]
    public void Has_no_delete_method()
    {
        var methods = typeof(EmptyFolder).GetMethods().Select(m => m.Name);

        Assert.DoesNotContain(methods, n => n.Contains("Delete", StringComparison.OrdinalIgnoreCase));
    }
}
