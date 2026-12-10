using Avalonia.Platform.Storage;

namespace SeriesOrganizer.App.Services;

/// <summary><see cref="IFolderPicker"/> over the main window's storage provider.</summary>
public sealed class AvaloniaFolderPicker : IFolderPicker
{
    private readonly WindowHost host;

    public AvaloniaFolderPicker(WindowHost host) => this.host = host;

    public async Task<string?> PickFolderAsync(string title, string? startFolder = null)
    {
        var provider = host.RequireMainWindow().StorageProvider;

        IStorageFolder? start = null;
        if (!string.IsNullOrWhiteSpace(startFolder) && Directory.Exists(startFolder))
        {
            start = await provider.TryGetFolderFromPathAsync(startFolder);
        }

        var folders = await provider.OpenFolderPickerAsync(new FolderPickerOpenOptions
        {
            Title = title,
            AllowMultiple = false,
            SuggestedStartLocation = start
        });

        return folders.Count == 0 ? null : folders[0].TryGetLocalPath();
    }
}
