using System.Globalization;
using SeriesOrganizer.App.Localization;
using SeriesOrganizer.App.ViewModels;
using SeriesOrganizer.Core.Media;
using SeriesOrganizer.Core.Storage;
using SeriesOrganizer.Tests.TestSupport;

namespace SeriesOrganizer.Tests.ViewModels;

[Collection("Localization")]
public class SettingsViewModelTests
{
    private sealed class Rig
    {
        public Rig(AppPaths paths, string language = "en")
        {
            Paths = paths;
            Store = new SettingsStore(paths);
            Store.Settings.Language = language;
            Localization = new LocalizationService(Store, () => CultureInfo.GetCultureInfo("en"));
            Messages = new FakeMessageService();
            ThemeCalls = new List<ThemeMode>();
            LanguageCalls = new List<string?>();
            ViewModel = new SettingsViewModel(Store, Localization, Messages,
                mode =>
                {
                    ThemeCalls.Add(mode);
                    Store.Settings.Theme = mode;
                    return Save();
                },
                code =>
                {
                    LanguageCalls.Add(code);
                    return Localization.SetLanguage(code);
                });
        }

        public AppPaths Paths { get; }

        public SettingsStore Store { get; }

        public LocalizationService Localization { get; }

        public FakeMessageService Messages { get; }

        public List<ThemeMode> ThemeCalls { get; }

        public List<string?> LanguageCalls { get; }

        public SettingsViewModel ViewModel { get; }

        private bool Save()
        {
            try
            {
                return Store.Save();
            }
            catch (IOException)
            {
                return false;
            }
        }
    }

    private static Rig Create(TempDirectory temp, string language = "en") => new(new AppPaths(temp.Path), language);

    [Fact]
    public void Offers_the_listed_languages_and_themes()
    {
        using var temp = new TempDirectory();
        var vm = Create(temp).ViewModel;

        Assert.Equal(new string?[] { null, "en", "de", "fr" }, vm.Languages.Select(l => l.Code));
        Assert.Equal(new[] { "Deutsch", "Français" }, vm.Languages.Skip(2).Select(l => l.Label));
        Assert.Equal(new[] { ThemeMode.Dark, ThemeMode.Light, ThemeMode.System }, vm.Themes.Select(t => t.Mode));
    }

    [Fact]
    public void Selecting_a_language_switches_and_persists_it_and_automatic_persists_null()
    {
        using var temp = new TempDirectory();
        var rig = Create(temp);

        rig.ViewModel.SelectedLanguage = rig.ViewModel.Languages.Single(l => l.Code == "de");
        Assert.Equal("de", rig.Localization.Language);
        Assert.Equal("de", new SettingsStore(rig.Paths).Settings.Language);

        rig.ViewModel.SelectedLanguage = rig.ViewModel.Languages[0];
        Assert.Null(new SettingsStore(rig.Paths).Settings.Language);
        Assert.Equal(new string?[] { "de", null }, rig.LanguageCalls);
        Assert.Equal(string.Empty, rig.ViewModel.StatusText);
    }

    [Fact]
    public void Selecting_a_theme_applies_and_persists_it()
    {
        using var temp = new TempDirectory();
        var rig = Create(temp);

        rig.ViewModel.SelectedTheme = rig.ViewModel.Themes.Single(t => t.Mode == ThemeMode.Light);

        Assert.Equal(new[] { ThemeMode.Light }, rig.ThemeCalls);
        Assert.Equal(ThemeMode.Light, new SettingsStore(rig.Paths).Settings.Theme);
    }

    [Fact]
    public void A_language_change_refreshes_labels_keeps_instances_and_selection_and_makes_no_extra_calls()
    {
        using var temp = new TempDirectory();
        var rig = Create(temp);
        var vm = rig.ViewModel;
        var languagesBefore = vm.Languages.ToArray();
        var themesBefore = vm.Themes.ToArray();
        var changed = new List<string?>();
        vm.Languages[0].PropertyChanged += (_, e) => changed.Add(e.PropertyName);
        vm.Themes[0].PropertyChanged += (_, e) => changed.Add(e.PropertyName);
        Assert.Equal("Dark", vm.Themes[0].Label);
        Assert.Equal("Automatic (system language)", vm.Languages[0].Label);

        var de = vm.Languages.Single(l => l.Code == "de");
        vm.SelectedLanguage = de;
        var languageCalls = rig.LanguageCalls.Count;
        var themeCalls = rig.ThemeCalls.Count;

        Assert.Equal(languagesBefore, vm.Languages);
        Assert.Equal(themesBefore, vm.Themes);
        Assert.Same(de, vm.SelectedLanguage);
        Assert.Equal(1, languageCalls);
        Assert.Equal(0, themeCalls);
        Assert.Equal(new[] { "Label", "Label" }, changed);
        Assert.Equal(rig.Localization.Format("Settings_Language_Automatic"), vm.Languages[0].Label);
        Assert.Equal(rig.Localization.Format("Settings_Theme_Dark"), vm.Themes[0].Label);
    }

    [Fact]
    public void A_theme_selection_survives_a_language_change_without_saving_again()
    {
        using var temp = new TempDirectory();
        var rig = Create(temp);
        var light = rig.ViewModel.Themes[1];
        rig.ViewModel.SelectedTheme = light;

        rig.ViewModel.SelectedLanguage = rig.ViewModel.Languages.Single(l => l.Code == "fr");

        Assert.Same(light, rig.ViewModel.SelectedTheme);
        Assert.Single(rig.ThemeCalls);
    }

    [Fact]
    public void An_unwritable_settings_location_reports_could_not_be_saved_without_throwing()
    {
        using var temp = new TempDirectory();
        var rig = new Rig(SettingsHarness.CreateWithOccupiedSettingsDirectory(temp));

        rig.ViewModel.SelectedLanguage = rig.ViewModel.Languages.Single(l => l.Code == "de");
        Assert.Equal(rig.Localization.Format("Settings_SaveFailed"), rig.ViewModel.StatusText);
        Assert.Equal("de", rig.Localization.Language);

        rig.ViewModel.SelectedTheme = rig.ViewModel.Themes[1];
        Assert.Equal(rig.Localization.Format("Settings_SaveFailed"), rig.ViewModel.StatusText);
    }

    [Fact]
    public void An_unreadable_settings_file_reports_the_unreadable_message()
    {
        using var temp = new TempDirectory();
        var paths = new AppPaths(temp.Path);
        using var handle = SettingsHarness.LockSettingsFile(paths);
        var rig = new Rig(paths);
        Assert.NotEqual(LoadIssue.None, rig.Store.LoadIssue);

        rig.ViewModel.SelectedTheme = rig.ViewModel.Themes[1];

        Assert.Equal(rig.Localization.Format("Settings_FileUnreadable"), rig.ViewModel.StatusText);
    }

    [Fact]
    public void The_initial_text_is_the_defaults_or_the_stored_list()
    {
        using var temp = new TempDirectory();
        Assert.Equal(ExtensionListParser.Format(MediaExtensions.DefaultProtectedExtensions), Create(temp).ViewModel.ProtectedExtensionsText);

        using var temp2 = new TempDirectory();
        var paths = new AppPaths(temp2.Path);
        var store = new SettingsStore(paths);
        store.Settings.CleanupProtectedExtensions = new[] { "pdf", "txt" };
        store.Save();

        Assert.Equal("pdf, txt", Create(temp2).ViewModel.ProtectedExtensionsText);
    }

    [Fact]
    public async Task Apply_with_invalid_tokens_saves_nothing_and_names_them()
    {
        using var temp = new TempDirectory();
        var rig = Create(temp);
        rig.ViewModel.ProtectedExtensionsText = "pdf, bad!, .x y";

        await rig.ViewModel.ApplyExtensionsCommand.ExecuteAsync(null);

        Assert.Null(rig.Store.Settings.CleanupProtectedExtensions);
        Assert.False(File.Exists(rig.Paths.SettingsFile));
        Assert.Equal("1 entry is not a valid extension: bad!", rig.ViewModel.StatusText);
    }

    [Fact]
    public async Task Apply_stores_the_normalised_list_and_reports_it()
    {
        using var temp = new TempDirectory();
        var rig = Create(temp);
        rig.ViewModel.ProtectedExtensionsText = ".PDF; txt  PDF";

        await rig.ViewModel.ApplyExtensionsCommand.ExecuteAsync(null);

        Assert.Equal(new[] { "pdf", "txt" }, new SettingsStore(rig.Paths).Settings.CleanupProtectedExtensions);
        Assert.Equal("pdf, txt", rig.ViewModel.ProtectedExtensionsText);
        Assert.Equal("Saved: 2 protected extensions.", rig.ViewModel.StatusText);
    }

    [Fact]
    public async Task Apply_stores_null_when_the_list_equals_the_defaults_as_a_set()
    {
        using var temp = new TempDirectory();
        var rig = Create(temp);
        rig.Store.Settings.CleanupProtectedExtensions = new[] { "pdf" };
        rig.ViewModel.ProtectedExtensionsText = string.Join(" ", MediaExtensions.DefaultProtectedExtensions.Reverse());

        await rig.ViewModel.ApplyExtensionsCommand.ExecuteAsync(null);

        Assert.Null(rig.Store.Settings.CleanupProtectedExtensions);
        Assert.Null(new SettingsStore(rig.Paths).Settings.CleanupProtectedExtensions);
        Assert.Equal("Using the built-in default list.", rig.ViewModel.StatusText);
    }

    [Fact]
    public async Task An_empty_list_asks_first_and_cancel_keeps_the_old_value()
    {
        using var temp = new TempDirectory();
        var rig = Create(temp);
        rig.Store.Settings.CleanupProtectedExtensions = new[] { "pdf" };
        rig.ViewModel.ProtectedExtensionsText = "  ";

        await rig.ViewModel.ApplyExtensionsCommand.ExecuteAsync(null);

        var confirm = Assert.Single(rig.Messages.Confirms);
        Assert.Equal("Remove all protection?", confirm.Title);
        Assert.Equal("Apply empty list", confirm.ConfirmText);
        Assert.Equal("Cancel", confirm.CancelText);
        Assert.Equal(new[] { "pdf" }, rig.Store.Settings.CleanupProtectedExtensions);
        Assert.False(File.Exists(rig.Paths.SettingsFile));
    }

    [Fact]
    public async Task An_empty_list_is_saved_after_confirmation()
    {
        using var temp = new TempDirectory();
        var rig = Create(temp);
        rig.Messages.ConfirmResult = true;
        rig.ViewModel.ProtectedExtensionsText = string.Empty;

        await rig.ViewModel.ApplyExtensionsCommand.ExecuteAsync(null);

        Assert.Empty(new SettingsStore(rig.Paths).Settings.CleanupProtectedExtensions!);
        Assert.Equal("Saved: 0 protected extensions.", rig.ViewModel.StatusText);
    }

    [Fact]
    public async Task Apply_reports_a_failing_save()
    {
        using var temp = new TempDirectory();
        var rig = new Rig(SettingsHarness.CreateWithOccupiedSettingsDirectory(temp));
        rig.ViewModel.ProtectedExtensionsText = "pdf";

        await rig.ViewModel.ApplyExtensionsCommand.ExecuteAsync(null);

        Assert.Equal(rig.Localization.Format("Settings_SaveFailed"), rig.ViewModel.StatusText);
    }

    [Fact]
    public void Reset_stores_null_and_restores_the_defaults_text()
    {
        using var temp = new TempDirectory();
        var rig = Create(temp);
        rig.Store.Settings.CleanupProtectedExtensions = new[] { "pdf" };
        rig.ViewModel.ProtectedExtensionsText = "pdf";

        rig.ViewModel.ResetExtensionsCommand.Execute(null);

        Assert.Null(new SettingsStore(rig.Paths).Settings.CleanupProtectedExtensions);
        Assert.Equal(ExtensionListParser.Format(MediaExtensions.DefaultProtectedExtensions), rig.ViewModel.ProtectedExtensionsText);
        Assert.Equal("Using the built-in default list.", rig.ViewModel.StatusText);
    }

    [Fact]
    public void Dispose_unsubscribes_and_is_repeatable()
    {
        using var temp = new TempDirectory();
        var rig = Create(temp);
        var changed = new List<string?>();
        rig.ViewModel.Themes[0].PropertyChanged += (_, e) => changed.Add(e.PropertyName);

        rig.ViewModel.Dispose();
        rig.ViewModel.Dispose();
        rig.Localization.SetLanguage("de");

        Assert.Empty(changed);
    }
}
