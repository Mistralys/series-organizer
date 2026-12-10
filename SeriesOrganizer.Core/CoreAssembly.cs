namespace SeriesOrganizer.Core;

/// <summary>
/// Marker type used to reference the Core assembly (for example from tests).
/// </summary>
public static class CoreAssembly
{
    public static System.Reflection.Assembly Assembly => typeof(CoreAssembly).Assembly;
}
