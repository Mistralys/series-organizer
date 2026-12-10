using SeriesOrganizer.App.Views;

namespace SeriesOrganizer.App.Services;

/// <summary><see cref="IMessageService"/> backed by <see cref="MessageDialog"/>, owned by the main window.</summary>
public sealed class AvaloniaMessageService : IMessageService
{
    private readonly WindowHost host;

    public AvaloniaMessageService(WindowHost host) => this.host = host;

    public async Task ShowAsync(string title, string message, string okText = "OK")
    {
        var dialog = MessageDialog.CreateInformation(title, message, okText);
        await dialog.ShowDialog<bool>(host.RequireMainWindow());
    }

    public Task<bool> ConfirmAsync(string title, string message, string confirmText, string cancelText)
    {
        var dialog = MessageDialog.CreateConfirmation(title, message, confirmText, cancelText);
        return dialog.ShowDialog<bool>(host.RequireMainWindow());
    }
}
