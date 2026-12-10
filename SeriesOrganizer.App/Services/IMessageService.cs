namespace SeriesOrganizer.App.Services;

/// <summary>Shows messages and confirmations. Avalonia ships no message box, so this is backed by an own dialog.</summary>
public interface IMessageService
{
    /// <summary>Shows an information message with a single button and returns when it is closed.</summary>
    Task ShowAsync(string title, string message, string okText = "OK");

    /// <summary>
    /// Asks for confirmation. Cancel is the default and focused button; Escape and closing the window cancel.
    /// </summary>
    /// <returns>True only when the confirm button was pressed.</returns>
    Task<bool> ConfirmAsync(string title, string message, string confirmText, string cancelText);
}
