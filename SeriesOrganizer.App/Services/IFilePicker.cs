namespace SeriesOrganizer.App.Services;

/// <summary>Lets the user choose a file to open or a file to save to.</summary>
public interface IFilePicker
{
    /// <param name="title">The picker's title.</param>
    /// <param name="fileTypeName">Display name of the single offered file type, e.g. "JSON files".</param>
    /// <param name="patterns">Glob patterns of the file type, e.g. <c>*.json</c>.</param>
    /// <returns>The chosen file's local path, or null when cancelled.</returns>
    Task<string?> PickOpenFileAsync(string title, string fileTypeName, IReadOnlyList<string> patterns);

    /// <param name="title">The picker's title.</param>
    /// <param name="suggestedFileName">File name pre-filled in the dialog.</param>
    /// <param name="fileTypeName">Display name of the single offered file type.</param>
    /// <param name="patterns">Glob patterns of the file type.</param>
    /// <param name="defaultExtension">Extension appended when the user gives none, without leading dot.</param>
    /// <returns>The chosen target path, or null when cancelled.</returns>
    Task<string?> PickSaveFileAsync(string title, string suggestedFileName, string fileTypeName,
        IReadOnlyList<string> patterns, string defaultExtension);
}
