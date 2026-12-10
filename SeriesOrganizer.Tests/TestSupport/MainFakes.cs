using SeriesOrganizer.App.Services;

namespace SeriesOrganizer.Tests.TestSupport;

/// <summary>Returns queued picker results and records the requests.</summary>
internal sealed class FakeFolderPicker : IFolderPicker
{
    public Queue<string?> Results { get; } = new();

    public List<(string Title, string? Start)> Requests { get; } = new();

    public Task<string?> PickFolderAsync(string title, string? startFolder = null)
    {
        Requests.Add((title, startFolder));
        return Task.FromResult(Results.Count > 0 ? Results.Dequeue() : null);
    }
}

internal sealed class FakeMessageService : IMessageService
{
    public List<(string Title, string Message)> Shown { get; } = new();

    public Task ShowAsync(string title, string message, string okText = "OK")
    {
        Shown.Add((title, message));
        return Task.CompletedTask;
    }

    public List<(string Title, string Message, string ConfirmText, string CancelText)> Confirms { get; } = new();

    /// <summary>The answer to every confirmation; false (cancel) by default.</summary>
    public bool ConfirmResult { get; set; }

    /// <summary>Runs while a confirmation is "open", e.g. to inspect the asking view model.</summary>
    public Action? WhileConfirmOpen { get; set; }

    public Task<bool> ConfirmAsync(string title, string message, string confirmText, string cancelText)
    {
        Confirms.Add((title, message, confirmText, cancelText));
        WhileConfirmOpen?.Invoke();
        return Task.FromResult(ConfirmResult);
    }
}

internal sealed class FakeWindowService : IWindowService
{
    public int CloseCount { get; private set; }

    public int SeriesOpened { get; private set; }

    public int CleanupOpened { get; private set; }

    public int CopyOpened { get; private set; }

    public int SettingsOpened { get; private set; }

    public IReadOnlyList<string>? UnrecognizedFiles { get; private set; }

    /// <summary>Runs while the (fake) Series window is open, e.g. to change the registry.</summary>
    public Action? WhileSeriesOpen { get; set; }

    public void CloseMainWindow() => CloseCount++;

    public Task ShowDialogAsync(object viewModel) => Task.CompletedTask;

    public Task ShowSeriesAsync()
    {
        SeriesOpened++;
        WhileSeriesOpen?.Invoke();
        return Task.CompletedTask;
    }

    public Task ShowUnrecognizedAsync(IReadOnlyList<string> files)
    {
        UnrecognizedFiles = files;
        return Task.CompletedTask;
    }

    public Task ShowCleanupAsync()
    {
        CleanupOpened++;
        return Task.CompletedTask;
    }

    public Task ShowCopyAsync()
    {
        CopyOpened++;
        return Task.CompletedTask;
    }

    public Task ShowSettingsAsync()
    {
        SettingsOpened++;
        return Task.CompletedTask;
    }
}

internal sealed class FakeDesktopIntegration(bool isSupported = true, bool isRegistered = false) : IDesktopIntegration
{
    public bool IsSupported { get; } = isSupported;

    public bool IsRegistered { get; private set; } = isRegistered;

    public int RegisterCalls { get; private set; }

    public int UnregisterCalls { get; private set; }

    /// <summary>When set, Register and Unregister fail with this text.</summary>
    public string? FailWith { get; set; }

    public DesktopRegistrationResult Register()
    {
        RegisterCalls++;
        if (FailWith is not null)
        {
            return new DesktopRegistrationResult(false, "/entry.desktop", FailWith);
        }

        IsRegistered = true;
        return new DesktopRegistrationResult(true, "/entry.desktop");
    }

    public DesktopRegistrationResult Unregister()
    {
        UnregisterCalls++;
        if (FailWith is not null)
        {
            return new DesktopRegistrationResult(false, "/entry.desktop", FailWith);
        }

        IsRegistered = false;
        return new DesktopRegistrationResult(true, "/entry.desktop");
    }
}

internal sealed class FakePlatformInfo(bool isMacOS) : IPlatformInfo
{
    public bool IsMacOS { get; } = isMacOS;
}
