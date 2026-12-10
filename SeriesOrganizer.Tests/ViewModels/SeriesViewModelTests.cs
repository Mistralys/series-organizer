using SeriesOrganizer.Core.Storage;
using SeriesOrganizer.Tests.TestSupport;

namespace SeriesOrganizer.Tests.ViewModels;

[Collection("Localization")]
public class SeriesViewModelTests
{
    [Fact]
    public async Task Add_persists_through_the_registry_and_clears_the_fields()
    {
        using var temp = new TempDirectory();
        var h = new SeriesHarness(temp);
        h.ViewModel.Name = " Breaking Bad ";
        h.ViewModel.Aliases = "bb";

        await h.ViewModel.AddCommand.ExecuteAsync(null);

        var added = Assert.Single(new SeriesRegistry(h.Paths).Series);
        Assert.Equal("Breaking Bad", added.Name);
        Assert.Equal(new[] { "bb" }, added.ConfiguredAliases);
        Assert.Equal(string.Empty, h.ViewModel.Name);
        Assert.Equal(string.Empty, h.ViewModel.Aliases);
        Assert.Empty(h.Messages.Shown);
    }

    [Fact]
    public async Task Add_without_alias_stores_no_alias()
    {
        using var temp = new TempDirectory();
        var h = new SeriesHarness(temp);
        h.ViewModel.Name = "Show";

        await h.ViewModel.AddCommand.ExecuteAsync(null);

        Assert.Empty(Assert.Single(h.Registry.Series).ConfiguredAliases);
    }

    [Fact]
    public async Task List_is_sorted_by_name_ignoring_case_and_shows_aliases()
    {
        using var temp = new TempDirectory();
        var h = new SeriesHarness(temp);
        foreach (var (name, alias) in new[] { ("zeta", ""), ("Alpha", "a1"), ("beta", "") })
        {
            h.ViewModel.Name = name;
            h.ViewModel.Aliases = alias;
            await h.ViewModel.AddCommand.ExecuteAsync(null);
        }

        Assert.Equal(new[] { "Alpha", "beta", "zeta" }, h.ViewModel.Rows.Select(r => r.Name));
        Assert.Equal("a1", h.ViewModel.Rows[0].Aliases);
    }

    [Fact]
    public async Task Add_requests_focus_for_the_name_field_after_success_and_failure()
    {
        using var temp = new TempDirectory();
        var h = new SeriesHarness(temp);
        var requests = 0;
        h.ViewModel.NameFocusRequested += (_, _) => requests++;

        await h.ViewModel.AddCommand.ExecuteAsync(null);
        h.ViewModel.Name = "Show";
        await h.ViewModel.AddCommand.ExecuteAsync(null);

        Assert.Equal(2, requests);
    }

    [Fact]
    public async Task Empty_name_shows_the_empty_name_message()
    {
        using var temp = new TempDirectory();
        var h = new SeriesHarness(temp);
        h.ViewModel.Name = "  ";

        await h.ViewModel.AddCommand.ExecuteAsync(null);

        Assert.Equal(h.Localization.Format("Series_Error_EmptyName"), Assert.Single(h.Messages.Shown).Message);
        Assert.Empty(h.Registry.Series);
    }

    [Fact]
    public async Task Invalid_name_shows_the_invalid_name_message_and_keeps_the_input()
    {
        using var temp = new TempDirectory();
        var h = new SeriesHarness(temp);
        h.ViewModel.Name = "a/b";

        await h.ViewModel.AddCommand.ExecuteAsync(null);

        Assert.Equal(h.Localization.Format("Series_Error_InvalidName", "a/b"), Assert.Single(h.Messages.Shown).Message);
        Assert.Equal("a/b", h.ViewModel.Name);
        Assert.Empty(h.Registry.Series);
    }

    [Fact]
    public async Task Duplicate_name_shows_the_duplicate_message()
    {
        using var temp = new TempDirectory();
        var h = new SeriesHarness(temp);
        h.Registry.Add("Show");
        h.ViewModel.Name = "SHOW";

        await h.ViewModel.AddCommand.ExecuteAsync(null);

        Assert.Equal(h.Localization.Format("Series_Error_DuplicateName", "Show"), Assert.Single(h.Messages.Shown).Message);
        Assert.Single(h.Registry.Series);
    }

    [Fact]
    public async Task Alias_conflict_shows_the_alias_conflict_message()
    {
        using var temp = new TempDirectory();
        var h = new SeriesHarness(temp);
        h.Registry.Add("Show", "sh");
        h.ViewModel.Name = "Other";
        h.ViewModel.Aliases = "SH";

        await h.ViewModel.AddCommand.ExecuteAsync(null);

        Assert.Equal(h.Localization.Format("Series_Error_AliasConflict", "SH", "Show"), Assert.Single(h.Messages.Shown).Message);
        Assert.Single(h.Registry.Series);
    }

    [Fact]
    public async Task Delete_is_disabled_without_a_selection_and_removes_the_selected_series()
    {
        using var temp = new TempDirectory();
        var h = new SeriesHarness(temp);
        h.Registry.Add("One");
        h.Registry.Add("Two");
        Assert.False(h.ViewModel.DeleteCommand.CanExecute(null));

        h.ViewModel.SelectedRow = h.ViewModel.Rows[0];
        Assert.True(h.ViewModel.DeleteCommand.CanExecute(null));
        await h.ViewModel.DeleteCommand.ExecuteAsync(null);

        Assert.Equal(new[] { "Two" }, h.ViewModel.Rows.Select(r => r.Name));
        Assert.Equal(new[] { "Two" }, new SeriesRegistry(h.Paths).Series.Select(s => s.Name));
        Assert.Null(h.ViewModel.SelectedRow);
        Assert.False(h.ViewModel.DeleteCommand.CanExecute(null));
    }

    [Fact]
    public async Task Export_writes_the_file_through_the_picker_and_import_reads_it_back()
    {
        using var temp = new TempDirectory();
        var h = new SeriesHarness(temp);
        h.Registry.Add("Show", "sh");
        var file = temp.Combine("export.json");
        h.Files.SaveResults.Enqueue(file);

        await h.ViewModel.ExportCommand.ExecuteAsync(null);

        Assert.True(File.Exists(file));
        Assert.Equal(h.Localization.Format("Series_Export_Done", file), Assert.Single(h.Messages.Shown).Message);

        using var otherTemp = new TempDirectory();
        var other = new SeriesHarness(otherTemp);
        other.Files.OpenResults.Enqueue(file);
        await other.ViewModel.ImportCommand.ExecuteAsync(null);

        Assert.Equal(new[] { "Show" }, other.ViewModel.Rows.Select(r => r.Name));
        var message = Assert.Single(other.Messages.Shown).Message;
        Assert.Equal(other.Localization.Format("Series_Import_Summary", 1, 0, 0, 0), message);
    }

    [Fact]
    public async Task Import_report_lists_skipped_entries()
    {
        using var temp = new TempDirectory();
        var h = new SeriesHarness(temp);
        h.Registry.Add("Show");
        var file = temp.Combine("in.json");
        File.WriteAllText(file, """{"version":1,"series":[{"name":"Show"},{"name":"New"},{"name":"a/b"}]}""");
        h.Files.OpenResults.Enqueue(file);

        await h.ViewModel.ImportCommand.ExecuteAsync(null);

        var message = Assert.Single(h.Messages.Shown).Message;
        Assert.Contains(h.Localization.Format("Series_Import_Summary", 1, 1, 0, 1), message);
        Assert.Contains(h.Localization.Format("Series_Import_DuplicatesLine", "Show"), message);
        Assert.Contains(h.Localization.Format("Series_Import_InvalidLine", "a/b"), message);
        Assert.Equal(new[] { "New", "Show" }, h.ViewModel.Rows.Select(r => r.Name));
    }

    [Fact]
    public async Task Import_of_a_malformed_file_shows_a_message_and_changes_nothing()
    {
        using var temp = new TempDirectory();
        var h = new SeriesHarness(temp);
        var file = temp.Combine("bad.json");
        File.WriteAllText(file, "{ nope");
        h.Files.OpenResults.Enqueue(file);

        await h.ViewModel.ImportCommand.ExecuteAsync(null);

        Assert.Equal(h.Localization.Format("Series_Import_Malformed", file), Assert.Single(h.Messages.Shown).Message);
        Assert.Empty(h.Registry.Series);
    }

    [Fact]
    public async Task Cancelled_pickers_do_nothing()
    {
        using var temp = new TempDirectory();
        var h = new SeriesHarness(temp);

        await h.ViewModel.ImportCommand.ExecuteAsync(null);
        await h.ViewModel.ExportCommand.ExecuteAsync(null);

        Assert.Empty(h.Messages.Shown);
        Assert.Equal(1, h.Files.OpenRequests);
        Assert.Equal(1, h.Files.SaveRequests);
    }

    [Fact]
    public void Disposed_view_model_stops_following_the_registry()
    {
        using var temp = new TempDirectory();
        var h = new SeriesHarness(temp);
        h.ViewModel.Dispose();

        h.Registry.Add("Show");

        Assert.Empty(h.ViewModel.Rows);
    }
}
