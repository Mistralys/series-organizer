namespace SeriesOrganizer.App.Services;

/// <summary>The application windows the main window opens through <see cref="IWindowService"/>.</summary>
public enum WindowKind
{
    Series,
    Unrecognized,
    Cleanup,
    Copy,
    Settings
}
