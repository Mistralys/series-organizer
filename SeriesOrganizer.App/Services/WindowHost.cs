using Avalonia.Controls;

namespace SeriesOrganizer.App.Services;

/// <summary>
/// Gives the Avalonia service implementations access to the main window, which owns dialogs and
/// provides the storage provider. Set once the main window exists.
/// </summary>
public sealed class WindowHost
{
    public Window? MainWindow { get; set; }

    /// <summary>
    /// Brings the application to the front: restores a minimised main window and activates the topmost dialog or
    /// secondary window when one is open, otherwise the main window. Window managers may only flag the window
    /// (for example GNOME on Wayland) rather than take focus.
    /// </summary>
    public void BringToFront()
    {
        if (MainWindow is not { } main)
        {
            return;
        }

        if (main.WindowState == WindowState.Minimized)
        {
            main.WindowState = WindowState.Normal;
        }

        (main.OwnedWindows.LastOrDefault() ?? main).Activate();
    }

    /// <exception cref="InvalidOperationException">No main window has been set yet.</exception>
    public Window RequireMainWindow() =>
        MainWindow ?? throw new InvalidOperationException("The main window is not available yet.");
}
