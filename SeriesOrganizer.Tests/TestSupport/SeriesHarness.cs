using System.Globalization;
using SeriesOrganizer.App.Localization;
using SeriesOrganizer.App.Services;
using SeriesOrganizer.App.ViewModels;
using SeriesOrganizer.App.Views;
using SeriesOrganizer.Core.Storage;

namespace SeriesOrganizer.Tests.TestSupport;

/// <summary>Returns queued picker results and records the requests.</summary>
internal sealed class FakeFilePicker : IFilePicker
{
    public Queue<string?> OpenResults { get; } = new();

    public Queue<string?> SaveResults { get; } = new();

    public int OpenRequests { get; private set; }

    public int SaveRequests { get; private set; }

    public Task<string?> PickOpenFileAsync(string title, string fileTypeName, IReadOnlyList<string> patterns)
    {
        OpenRequests++;
        return Task.FromResult(OpenResults.Count > 0 ? OpenResults.Dequeue() : null);
    }

    public Task<string?> PickSaveFileAsync(string title, string suggestedFileName, string fileTypeName,
        IReadOnlyList<string> patterns, string defaultExtension)
    {
        SaveRequests++;
        return Task.FromResult(SaveResults.Count > 0 ? SaveResults.Dequeue() : null);
    }
}

/// <summary>A <see cref="SeriesViewModel"/> wired to fakes over a temporary configuration directory.</summary>
internal sealed class SeriesHarness
{
    public SeriesHarness(TempDirectory temp)
    {
        Paths = new AppPaths(temp.Path);
        var settings = new SettingsStore(Paths);
        settings.Settings.Language = "en";
        Registry = new SeriesRegistry(Paths);
        Localization = new LocalizationService(settings, () => CultureInfo.GetCultureInfo("en"));
        Messages = new FakeMessageService();
        Files = new FakeFilePicker();
        ViewModel = new SeriesViewModel(Registry, Localization, Messages, Files);
    }

    public AppPaths Paths { get; }

    public SeriesRegistry Registry { get; }

    public LocalizationService Localization { get; }

    public FakeMessageService Messages { get; }

    public FakeFilePicker Files { get; }

    public SeriesViewModel ViewModel { get; }

    /// <summary>Creates the Series window bound to <see cref="ViewModel"/>; needs the headless Avalonia platform.</summary>
    public SeriesWindow CreateWindow()
    {
        LocalizationService.Current = Localization;
        return new SeriesWindow { DataContext = ViewModel };
    }
}
