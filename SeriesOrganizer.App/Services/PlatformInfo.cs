namespace SeriesOrganizer.App.Services;

/// <summary>Reads the platform from the runtime.</summary>
public sealed class PlatformInfo : IPlatformInfo
{
    public bool IsMacOS => OperatingSystem.IsMacOS();
}
