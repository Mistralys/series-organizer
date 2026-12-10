using SeriesOrganizer.Tests.TestSupport;

namespace SeriesOrganizer.Tests.TestSupport;

public class TempDirectoryTests
{
    [Fact]
    public void Creates_unique_directory_under_temp_and_deletes_on_dispose()
    {
        string first;
        string second;
        using (var a = new TempDirectory())
        using (var b = new TempDirectory())
        {
            first = a.Path;
            second = b.Path;

            Assert.NotEqual(first, second);
            Assert.True(Directory.Exists(first));
            Assert.StartsWith(System.IO.Path.GetTempPath(), first);

            File.WriteAllText(a.Combine("x.txt"), "x");
        }

        Assert.False(Directory.Exists(first));
        Assert.False(Directory.Exists(second));
    }
}
