namespace SeriesOrganizer.App.Services;

/// <summary>Lets the user choose a folder. Asynchronous because the platform pickers are.</summary>
public interface IFolderPicker
{
    /// <param name="title">The picker's title.</param>
    /// <param name="startFolder">Folder to open initially; ignored when null or not existing.</param>
    /// <returns>The chosen folder's local path, or null when cancelled.</returns>
    Task<string?> PickFolderAsync(string title, string? startFolder = null);
}
