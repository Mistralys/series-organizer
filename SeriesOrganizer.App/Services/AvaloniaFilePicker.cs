using Avalonia.Platform.Storage;

namespace SeriesOrganizer.App.Services;

/// <summary><see cref="IFilePicker"/> over the main window's storage provider.</summary>
public sealed class AvaloniaFilePicker : IFilePicker
{
    private readonly WindowHost host;

    public AvaloniaFilePicker(WindowHost host) => this.host = host;

    public async Task<string?> PickOpenFileAsync(string title, string fileTypeName, IReadOnlyList<string> patterns)
    {
        var files = await host.RequireMainWindow().StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions
        {
            Title = title,
            AllowMultiple = false,
            FileTypeFilter = new[] { new FilePickerFileType(fileTypeName) { Patterns = patterns } }
        });

        return files.Count == 0 ? null : files[0].TryGetLocalPath();
    }

    public async Task<string?> PickSaveFileAsync(string title, string suggestedFileName, string fileTypeName,
        IReadOnlyList<string> patterns, string defaultExtension)
    {
        var file = await host.RequireMainWindow().StorageProvider.SaveFilePickerAsync(new FilePickerSaveOptions
        {
            Title = title,
            SuggestedFileName = suggestedFileName,
            DefaultExtension = defaultExtension,
            ShowOverwritePrompt = true,
            FileTypeChoices = new[] { new FilePickerFileType(fileTypeName) { Patterns = patterns } }
        });

        return file?.TryGetLocalPath();
    }
}
