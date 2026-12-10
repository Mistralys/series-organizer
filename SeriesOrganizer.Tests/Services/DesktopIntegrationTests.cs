using SeriesOrganizer.App.Services;
using SeriesOrganizer.Tests.TestSupport;

namespace SeriesOrganizer.Tests.Services;

public class DesktopEntryTests
{
    [Fact]
    public void Builds_the_expected_entry()
    {
        var text = DesktopEntry.Build("Series Organizer", "/opt/app/SeriesOrganizer", "/opt/app", "/icons/so.png", "SeriesOrganizer");

        Assert.Equal(
            "[Desktop Entry]\nType=Application\nName=Series Organizer\nExec=\"/opt/app/SeriesOrganizer\"\nPath=/opt/app\n" +
            "Icon=/icons/so.png\nTerminal=false\nCategories=AudioVideo;\nStartupWMClass=SeriesOrganizer\n",
            text);
    }

    [Fact]
    public void Exec_quotes_spaces_and_escapes_special_characters_per_the_spec()
    {
        Assert.Equal("\"/my apps/So\"", DesktopEntry.EscapeExec("/my apps/So"));
        // '$' gets a backslash inside the quotes, then the string layer doubles that backslash.
        Assert.Equal("\"/a\\\\$b\"", DesktopEntry.EscapeExec("/a$b"));
        Assert.Equal("\"/a\\\\\"b\"", DesktopEntry.EscapeExec("/a\"b"));
        // A literal backslash becomes four in the file.
        Assert.Equal("\"/a\\\\\\\\b\"", DesktopEntry.EscapeExec("/a\\b"));
        // Percent would otherwise start a field code.
        Assert.Equal("\"/a%%b\"", DesktopEntry.EscapeExec("/a%b"));
    }

    [Fact]
    public void Plain_values_double_backslashes_and_reject_control_characters()
    {
        Assert.Equal("a\\\\b", DesktopEntry.EscapeString("a\\b"));
        Assert.Throws<ArgumentException>(() => DesktopEntry.EscapeString("a\nb"));
        Assert.Throws<ArgumentException>(() => DesktopEntry.EscapeExec("/a\tb"));
    }

    [Fact]
    public void Builds_entry_with_backslash_paths()
    {
        var text = DesktopEntry.Build("Series Organizer", @"C:\app dir\SeriesOrganizer", @"C:\app dir", @"C:\icons\so.png", "SeriesOrganizer");

        Assert.Contains("Exec=\"C:\\\\\\\\app dir\\\\\\\\SeriesOrganizer\"\n", text);
        Assert.Contains("Path=C:\\\\app dir\n", text);
        Assert.Contains("Icon=C:\\\\icons\\\\so.png\n", text);
    }
}

public class LinuxDesktopIntegrationTests
{
    private static MemoryStream Icon() => new([1, 2, 3, 4]);

    [Fact]
    public void Register_writes_entry_and_icon_and_marks_registered()
    {
        using var temp = new TempDirectory();
        var integration = new LinuxDesktopIntegration(Path.Combine(temp.Path, "app dir", "SeriesOrganizer"), temp.Path, Icon);

        Assert.True(integration.IsSupported);
        Assert.False(integration.IsRegistered);

        var result = integration.Register();

        Assert.True(result.Success);
        Assert.Equal(integration.EntryPath, result.EntryPath);
        Assert.True(integration.IsRegistered);
        Assert.Equal(new byte[] { 1, 2, 3, 4 }, File.ReadAllBytes(integration.IconPath));

        var text = File.ReadAllText(integration.EntryPath);
        Assert.Contains($"Exec={DesktopEntry.EscapeExec(Path.Combine(temp.Path, "app dir", "SeriesOrganizer"))}\n", text);
        Assert.Contains($"Path={DesktopEntry.EscapeString(Path.Combine(temp.Path, "app dir"))}\n", text);
        Assert.Contains($"Icon={DesktopEntry.EscapeString(integration.IconPath)}\n", text);
        Assert.Empty(Directory.GetFiles(temp.Path, "*.tmp", SearchOption.AllDirectories));
    }

    [Fact]
    public void Register_again_overwrites_for_a_moved_executable()
    {
        using var temp = new TempDirectory();
        var oldPath = Path.Combine(temp.Path, "old", "SeriesOrganizer");
        var newPath = Path.Combine(temp.Path, "new", "SeriesOrganizer");
        var first = new LinuxDesktopIntegration(oldPath, temp.Path, Icon);
        var second = new LinuxDesktopIntegration(newPath, temp.Path, Icon);

        Assert.True(first.Register().Success);
        Assert.True(second.Register().Success);

        var text = File.ReadAllText(second.EntryPath);
        Assert.Contains($"Exec={DesktopEntry.EscapeExec(newPath)}\n", text);
        Assert.DoesNotContain($"Exec={DesktopEntry.EscapeExec(oldPath)}\n", text);
    }

    [Fact]
    public void Unregister_removes_entry_and_icon_and_is_idempotent()
    {
        using var temp = new TempDirectory();
        var integration = new LinuxDesktopIntegration("/opt/SeriesOrganizer", temp.Path, Icon);
        integration.Register();

        Assert.True(integration.Unregister().Success);
        Assert.False(integration.IsRegistered);
        Assert.False(File.Exists(integration.IconPath));
        Assert.True(integration.Unregister().Success);
    }

    [Fact]
    public void Missing_executable_path_means_unsupported_and_register_fails_without_writing()
    {
        using var temp = new TempDirectory();
        var integration = new LinuxDesktopIntegration(null, temp.Path, Icon);

        Assert.False(integration.IsSupported);
        Assert.False(integration.IsRegistered);
        Assert.False(integration.Register().Success);
        Assert.Empty(Directory.GetFileSystemEntries(temp.Path));
    }

    [Fact]
    public void Failures_are_returned_not_thrown()
    {
        using var temp = new TempDirectory();
        var integration = new LinuxDesktopIntegration("/opt/SeriesOrganizer", temp.Path, () => throw new IOException("no icon"));

        var result = integration.Register();

        Assert.False(result.Success);
        Assert.Contains("no icon", result.Error);
        Assert.False(integration.IsRegistered);
    }

    [Fact]
    public void Control_characters_in_the_path_are_rejected()
    {
        using var temp = new TempDirectory();
        var integration = new LinuxDesktopIntegration("/opt/Series\nOrganizer", temp.Path, Icon);

        Assert.False(integration.Register().Success);
        Assert.False(File.Exists(integration.EntryPath));
    }
}
