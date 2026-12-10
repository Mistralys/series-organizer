using Avalonia.Controls;

namespace SeriesOrganizer.App.Services;

/// <summary>
/// Gives the Avalonia service implementations access to the main window, which owns dialogs and
/// provides the storage provider. Set once the main window exists.
/// </summary>
public sealed class WindowHost
{
    public Window? MainWindow { get; set; }

    /// <exception cref="InvalidOperationException">No main window has been set yet.</exception>
    public Window RequireMainWindow() =>
        MainWindow ?? throw new InvalidOperationException("The main window is not available yet.");
}
