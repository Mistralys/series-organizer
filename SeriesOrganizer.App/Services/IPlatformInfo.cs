namespace SeriesOrganizer.App.Services;

/// <summary>Platform facts, injected so view models stay platform-neutral.</summary>
public interface IPlatformInfo
{
    bool IsMacOS { get; }
}
