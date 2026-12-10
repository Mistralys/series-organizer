using System.Globalization;
using SeriesOrganizer.App.Localization;
using SeriesOrganizer.App.ViewModels;
using SeriesOrganizer.App.Views;
using SeriesOrganizer.Core.Cleanup;
using SeriesOrganizer.Core.Models;
using SeriesOrganizer.Core.Storage;

namespace SeriesOrganizer.Tests.TestSupport;

/// <summary>A <see cref="CleanupViewModel"/> wired to fakes over a temporary configuration directory.</summary>
internal sealed class CleanupHarness
{
    public CleanupHarness(TempDirectory temp, string? root = "/lib", Func<string, IEnumerable<string>, IReadOnlyList<EmptyFolder>>? find = null,
        CleanupViewModel.DeleteFunc? delete = null)
    {
        Paths = new AppPaths(temp.Path);
        Settings = new SettingsStore(Paths);
        Settings.Settings.Language = "en";
        Settings.Settings.LastRootFolder = root;
        Localization = new LocalizationService(Settings, () => CultureInfo.GetCultureInfo("en"));
        Messages = new FakeMessageService();

        FindCalls = new List<(string Root, string[] Protected)>();
        Deleted = new List<EmptyFolder>();
        Folders = new List<EmptyFolder>();

        CleanupViewModel.FindFunc findFunc = (r, p, _) =>
        {
            var protectedList = p.ToArray();
            FindCalls.Add((r, protectedList));
            return find is not null ? find(r, protectedList) : Folders.ToList();
        };
        CleanupViewModel.DeleteFunc deleteFunc = delete ?? (folders =>
        {
            var list = folders.ToList();
            Deleted.AddRange(list);
            foreach (var f in list)
            {
                Folders.Remove(f);
            }

            return new CleanupResult(list, Array.Empty<CleanupFailure>());
        });

        ViewModel = new CleanupViewModel(Settings, Localization, Messages, findFunc, deleteFunc);
    }

    public AppPaths Paths { get; }

    public SettingsStore Settings { get; }

    public LocalizationService Localization { get; }

    public FakeMessageService Messages { get; }

    public CleanupViewModel ViewModel { get; }

    public List<(string Root, string[] Protected)> FindCalls { get; }

    /// <summary>The folders the fake search returns; the default fake delete removes from it.</summary>
    public List<EmptyFolder> Folders { get; }

    public List<EmptyFolder> Deleted { get; }

    public static EmptyFolder Folder(string relative, params string[] protectedFiles)
    {
        var folder = new EmptyFolder(Path.Combine("/lib", relative), "/lib");
        folder.SetProtectedFiles(protectedFiles);
        return folder;
    }

    /// <summary>Creates the Cleanup window bound to <see cref="ViewModel"/>; needs the headless Avalonia platform.</summary>
    public CleanupWindow CreateWindow()
    {
        LocalizationService.Current = Localization;
        return new CleanupWindow { DataContext = ViewModel };
    }
}
