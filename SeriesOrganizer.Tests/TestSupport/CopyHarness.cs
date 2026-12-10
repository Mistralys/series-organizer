using System.Globalization;
using SeriesOrganizer.App.Localization;
using SeriesOrganizer.App.ViewModels;
using SeriesOrganizer.App.Views;
using SeriesOrganizer.Core.Copying;
using SeriesOrganizer.Core.Storage;

namespace SeriesOrganizer.Tests.TestSupport;

/// <summary>Reports progress synchronously, so tests need no synchronization context.</summary>
internal sealed class DirectProgress : IProgress<CopyProgress>
{
    private readonly Action<CopyProgress> handler;

    public DirectProgress(Action<CopyProgress> handler) => this.handler = handler;

    public void Report(CopyProgress value) => handler(value);
}

/// <summary>A <see cref="CopyViewModel"/> wired to fakes over a temporary configuration directory.</summary>
internal sealed class CopyHarness
{
    public CopyHarness(TempDirectory temp, string? from = "/lib", string? copyTo = null, CopyViewModel.CopyFunc? copy = null)
    {
        Paths = new AppPaths(temp.Path);
        Settings = new SettingsStore(Paths);
        Settings.Settings.Language = "en";
        Settings.Settings.LastTargetFolder = from;
        Settings.Settings.LastCopyToFolder = copyTo;
        Localization = new LocalizationService(Settings, () => CultureInfo.GetCultureInfo("en"));
        Picker = new FakeFolderPicker();
        Calls = new List<(string? Source, string? Destination)>();

        CopyFunc = copy ?? ((s, d, p, t) =>
        {
            Calls.Add((s, d));
            return new CopyResult(CopyIssueCode.None, 2, 1, 10, Array.Empty<CopyError>());
        });
        ViewModel = new CopyViewModel(Settings, Localization, Picker, CopyFunc, handler => new DirectProgress(handler));
    }

    public AppPaths Paths { get; }

    public SettingsStore Settings { get; }

    public LocalizationService Localization { get; }

    public FakeFolderPicker Picker { get; }

    public CopyViewModel.CopyFunc CopyFunc { get; }

    public CopyViewModel ViewModel { get; }

    public List<(string? Source, string? Destination)> Calls { get; }

    /// <summary>Creates the Copy window bound to <see cref="ViewModel"/>; needs the headless Avalonia platform.</summary>
    public CopyWindow CreateWindow()
    {
        LocalizationService.Current = Localization;
        return new CopyWindow { DataContext = ViewModel };
    }
}
