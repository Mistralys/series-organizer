namespace SeriesOrganizer.App.Services;

/// <summary>Outcome of registering or removing the application's desktop launcher entry.</summary>
/// <param name="Success">Whether the operation completed.</param>
/// <param name="EntryPath">The launcher file that was written or removed; null when unsupported.</param>
/// <param name="Error">The failure text of the underlying exception; null on success.</param>
public sealed record DesktopRegistrationResult(bool Success, string? EntryPath = null, string? Error = null);

/// <summary>
/// Registers the running application with the desktop environment (a Linux <c>.desktop</c> launcher), so it can be
/// found in the application menu and pinned to the dock or taskbar. Injected so view models stay platform-neutral.
/// </summary>
public interface IDesktopIntegration
{
    /// <summary>False where registration makes no sense: other operating systems, sandboxes, or no usable executable path.</summary>
    bool IsSupported { get; }

    /// <summary>Whether a launcher entry written by this application currently exists.</summary>
    bool IsRegistered { get; }

    /// <summary>Writes (or rewrites) the launcher entry and its icon for the current executable location.</summary>
    DesktopRegistrationResult Register();

    /// <summary>Removes the launcher entry and icon. Succeeds when they are already gone.</summary>
    DesktopRegistrationResult Unregister();
}

/// <summary>Used where desktop registration is not available.</summary>
public sealed class UnsupportedDesktopIntegration : IDesktopIntegration
{
    public bool IsSupported => false;

    public bool IsRegistered => false;

    public DesktopRegistrationResult Register() => new(false, null, "Desktop registration is not supported here.");

    public DesktopRegistrationResult Unregister() => new(false, null, "Desktop registration is not supported here.");
}
