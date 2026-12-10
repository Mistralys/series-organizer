using SeriesOrganizer.App.ViewModels;

namespace SeriesOrganizer.Tests.ViewModels;

public class UnrecognizedViewModelTests
{
    [Fact]
    public void Lists_file_names_without_extension_and_the_path()
    {
        var path = Path.Combine("lib", "incoming", "Some.Movie.2020.mkv");

        var vm = new UnrecognizedViewModel(new[] { path });

        var row = Assert.Single(vm.Rows);
        Assert.Equal("Some.Movie.2020", row.Name);
        Assert.Equal(path, row.Path);
    }

    [Fact]
    public void Empty_input_gives_no_rows_and_null_is_rejected()
    {
        Assert.Empty(new UnrecognizedViewModel(Array.Empty<string>()).Rows);
        Assert.Throws<ArgumentNullException>(() => new UnrecognizedViewModel(null!));
    }
}
