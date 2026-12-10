using System.Globalization;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using SeriesOrganizer.App.Localization;
using SeriesOrganizer.Core.Storage;
using SeriesOrganizer.Tests.TestSupport;

namespace SeriesOrganizer.Tests.Localization;

/// <summary>Proves that text bound through the indexer follows a run-time language change, and the native-menu approach.</summary>
[Collection("Localization")]
public class LiveSwitchTests
{
    private static LocalizationService CreateService(TempDirectory temp)
    {
        var store = new SettingsStore(new AppPaths(temp.Path));
        store.Settings.Language = "en";
        return new LocalizationService(store, () => CultureInfo.GetCultureInfo("en"), new LocalizationServiceTests.FakeResources());
    }

    [AvaloniaFact]
    public void Markup_extension_text_follows_language_change()
    {
        using var temp = new TempDirectory();
        var service = CreateService(temp);
        var block = new TextBlock();
        block.Bind(TextBlock.TextProperty, (Avalonia.Data.BindingBase)new TExtension("Hello") { Service = service }.ProvideValue(null!));
        var window = new Window { Content = block };
        window.Show();

        Assert.Equal("Hello", block.Text);

        service.SetLanguage("de");

        Assert.Equal("Hallo", block.Text);
    }

    [AvaloniaFact]
    public void Missing_key_renders_bracketed()
    {
        using var temp = new TempDirectory();
        var block = new TextBlock();
        block.Bind(TextBlock.TextProperty, (Avalonia.Data.BindingBase)new TExtension("Nope") { Service = CreateService(temp) }.ProvideValue(null!));
        new Window { Content = block }.Show();

        Assert.Equal("[Nope]", block.Text);
    }

    [AvaloniaFact]
    public void Native_menu_spike_headers_commands_and_menu_bar()
    {
        using var temp = new TempDirectory();
        var service = CreateService(temp);
        var invoked = 0;
        var command = new TestCommand(() => invoked++);

        var item = new NativeMenuItem { Command = command };
        item.Bind(NativeMenuItem.HeaderProperty, (Avalonia.Data.BindingBase)new TExtension("Hello") { Service = service }.ProvideValue(null!));
        var menu = new NativeMenu();
        var top = new NativeMenuItem { Menu = new NativeMenu { item } };
        top.Bind(NativeMenuItem.HeaderProperty, (Avalonia.Data.BindingBase)new TExtension("Hello") { Service = service }.ProvideValue(null!));
        menu.Add(top);

        var bar = new NativeMenuBar();
        var window = new Window { Content = bar };
        NativeMenu.SetMenu(window, menu);
        window.Show();

        Assert.Same(menu, NativeMenu.GetMenu(window));
        Assert.NotNull(bar);
        Assert.Equal("Hello", item.Header);
        Assert.Equal("Hello", top.Header);
        Assert.True(((System.Windows.Input.ICommand)command).CanExecute(null));
        Assert.Same(command, item.Command);

        service.SetLanguage("de");

        Assert.Equal("Hallo", item.Header);
        Assert.Equal("Hallo", top.Header);
    }

    private sealed class TestCommand(Action action) : System.Windows.Input.ICommand
    {
        public event EventHandler? CanExecuteChanged { add { } remove { } }

        public bool CanExecute(object? parameter) => true;

        public void Execute(object? parameter) => action();
    }
}
