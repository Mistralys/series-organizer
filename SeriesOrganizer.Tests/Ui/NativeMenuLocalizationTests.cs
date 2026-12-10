using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using SeriesOrganizer.Tests.TestSupport;

namespace SeriesOrganizer.Tests.Ui;

[Collection("Localization")]
public class NativeMenuLocalizationTests
{
    private static IEnumerable<string?> Headers(NativeMenu menu) =>
        menu.Items.OfType<NativeMenuItem>()
            .SelectMany(top => new[] { top.Header }.Concat(top.Menu!.Items.OfType<NativeMenuItem>().Select(i => i.Header)));

    [AvaloniaFact]
    public void Menu_headers_come_from_the_resources_and_follow_a_language_change()
    {
        using var temp = new TempDirectory();
        var harness = new MainHarness(temp);
        var window = harness.CreateWindow();
        window.Show();
        var menu = NativeMenu.GetMenu(window)!;

        Assert.Equal(new[] { "File", "Settings...", "Exit", "Setup", "Add to Application Menu", "Remove from Application Menu", "Series", "Manage Series" }, Headers(menu));

        harness.Localization.SetLanguage("de");

        Assert.Equal(new[] { "DE:File", "DE:Settings...", "DE:Exit", "DE:Setup", "DE:Add to Application Menu", "DE:Remove from Application Menu", "DE:Series", "DE:Manage Series" }, Headers(menu));

        harness.Localization.SetLanguage("en");

        Assert.Equal(new[] { "File", "Settings...", "Exit", "Setup", "Add to Application Menu", "Remove from Application Menu", "Series", "Manage Series" }, Headers(menu));
    }

    [AvaloniaFact]
    public void Settings_item_stays_visible_when_Exit_is_hidden_on_macOS()
    {
        using var temp = new TempDirectory();
        var harness = new MainHarness(temp, isMacOS: true);
        var window = harness.CreateWindow();
        window.Show();
        var items = NativeMenu.GetMenu(window)!.Items.OfType<NativeMenuItem>().First().Menu!.Items.OfType<NativeMenuItem>().ToList();

        Assert.True(items.Single(i => i.Header == "Settings...").IsVisible);
        Assert.False(items.Single(i => i.Header == "Exit").IsVisible);
    }

    [AvaloniaFact]
    public void Setup_menu_is_hidden_where_desktop_registration_is_unsupported()
    {
        using var temp = new TempDirectory();
        var harness = new MainHarness(temp, desktop: new FakeDesktopIntegration(isSupported: false));
        var window = harness.CreateWindow();
        window.Show();
        var setup = NativeMenu.GetMenu(window)!.Items.OfType<NativeMenuItem>().Single(i => i.Header == "Setup");

        Assert.False(setup.IsVisible);
    }

    [AvaloniaFact]
    public void Setup_menu_is_visible_where_desktop_registration_is_supported()
    {
        using var temp = new TempDirectory();
        var harness = new MainHarness(temp);
        var window = harness.CreateWindow();
        window.Show();
        var setup = NativeMenu.GetMenu(window)!.Items.OfType<NativeMenuItem>().Single(i => i.Header == "Setup");

        Assert.True(setup.IsVisible);
    }
}
