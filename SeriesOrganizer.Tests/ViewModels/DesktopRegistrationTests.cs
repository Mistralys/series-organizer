using SeriesOrganizer.Tests.TestSupport;

namespace SeriesOrganizer.Tests.ViewModels;

[Collection("Localization")]
public class DesktopRegistrationTests
{
    [Fact]
    public async Task Register_calls_the_integration_and_reports_the_launcher_path()
    {
        using var temp = new TempDirectory();
        var harness = new MainHarness(temp);

        await harness.ViewModel.RegisterAppCommand.ExecuteAsync(null);

        Assert.Equal(1, harness.Desktop.RegisterCalls);
        var shown = Assert.Single(harness.Messages.Shown);
        Assert.Equal("Setup", shown.Title);
        Assert.Contains("/entry.desktop", shown.Message);
    }

    [Fact]
    public async Task Register_failure_is_reported_with_the_error_text()
    {
        using var temp = new TempDirectory();
        var harness = new MainHarness(temp, desktop: new FakeDesktopIntegration { FailWith = "disk full" });

        await harness.ViewModel.RegisterAppCommand.ExecuteAsync(null);

        var shown = Assert.Single(harness.Messages.Shown);
        Assert.Contains("could not be created", shown.Message);
        Assert.Contains("disk full", shown.Message);
    }

    [Fact]
    public async Task Unregister_is_only_available_while_registered_and_follows_registration()
    {
        using var temp = new TempDirectory();
        var harness = new MainHarness(temp);

        Assert.False(harness.ViewModel.UnregisterAppCommand.CanExecute(null));

        await harness.ViewModel.RegisterAppCommand.ExecuteAsync(null);
        Assert.True(harness.ViewModel.UnregisterAppCommand.CanExecute(null));

        await harness.ViewModel.UnregisterAppCommand.ExecuteAsync(null);
        Assert.Equal(1, harness.Desktop.UnregisterCalls);
        Assert.False(harness.ViewModel.UnregisterAppCommand.CanExecute(null));
        Assert.Contains("removed", harness.Messages.Shown.Last().Message);
    }

    [Fact]
    public void Unsupported_integration_hides_the_menu_and_disables_both_commands()
    {
        using var temp = new TempDirectory();
        var harness = new MainHarness(temp, desktop: new FakeDesktopIntegration(isSupported: false));

        Assert.False(harness.ViewModel.ShowSetupMenu);
        Assert.False(harness.ViewModel.RegisterAppCommand.CanExecute(null));
        Assert.False(harness.ViewModel.UnregisterAppCommand.CanExecute(null));
    }

    [Fact]
    public void Already_registered_entry_enables_unregister_at_start()
    {
        using var temp = new TempDirectory();
        var harness = new MainHarness(temp, desktop: new FakeDesktopIntegration(isRegistered: true));

        Assert.True(harness.ViewModel.UnregisterAppCommand.CanExecute(null));
    }
}
