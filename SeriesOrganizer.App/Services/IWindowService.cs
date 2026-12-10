namespace SeriesOrganizer.App.Services;

/// <summary>Window operations that view models need, without exposing window types.</summary>
public interface IWindowService
{
    /// <summary>Closes the main window, which ends the application.</summary>
    void CloseMainWindow();

    /// <summary>
    /// Shows the window registered for the view model's type as a modal dialog.
    /// </summary>
    /// <exception cref="InvalidOperationException">No window is registered for the view model's type.</exception>
    Task ShowDialogAsync(object viewModel);

    /// <summary>Opens the non-modal Series window; the task completes when that window is closed.</summary>
    /// <exception cref="InvalidOperationException">No Series window is registered.</exception>
    Task ShowSeriesAsync();

    /// <summary>Opens the non-modal Unrecognized window for the given file paths; completes when it is closed.</summary>
    /// <exception cref="InvalidOperationException">No Unrecognized window is registered.</exception>
    Task ShowUnrecognizedAsync(IReadOnlyList<string> files);

    /// <summary>Opens the modal Cleanup window; completes when it is closed.</summary>
    /// <exception cref="InvalidOperationException">No Cleanup window is registered.</exception>
    Task ShowCleanupAsync();

    /// <summary>Opens the modal Copy window; completes when it is closed.</summary>
    /// <exception cref="InvalidOperationException">No Copy window is registered.</exception>
    Task ShowCopyAsync();

    /// <summary>Opens the modal Settings window; completes when it is closed.</summary>
    /// <exception cref="InvalidOperationException">No Settings window is registered.</exception>
    Task ShowSettingsAsync();
}
