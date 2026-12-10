using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using SeriesOrganizer.App.Services;
using SeriesOrganizer.App.Views;

namespace SeriesOrganizer.Tests.Ui;

public class MessageDialogTests
{
    private static (Window owner, AvaloniaMessageService service) CreateOwner()
    {
        var owner = new Window();
        owner.Show();
        return (owner, new AvaloniaMessageService(new WindowHost { MainWindow = owner }));
    }

    private static async Task<MessageDialog> WaitForDialogAsync(Window owner)
    {
        for (var i = 0; i < 100; i++)
        {
            Avalonia.Threading.Dispatcher.UIThread.RunJobs();
            var dialog = owner.OwnedWindows.OfType<MessageDialog>().FirstOrDefault();
            if (dialog is { IsLoaded: true })
            {
                return dialog;
            }

            await Task.Delay(10);
        }

        throw new TimeoutException("The dialog did not open.");
    }

    [AvaloniaFact]
    public async Task Confirm_has_cancel_as_default_and_focused_button()
    {
        var (owner, service) = CreateOwner();
        var task = service.ConfirmAsync("Title", "Message", "Delete", "Cancel");

        var dialog = await WaitForDialogAsync(owner);

        Assert.Equal("Cancel", dialog.CancelButton.Content);
        Assert.True(dialog.CancelButton.IsDefault);
        Assert.False(dialog.ConfirmButton.IsDefault);
        Assert.Same(dialog.CancelButton, dialog.DefaultButton);
        Assert.True(dialog.CancelButton.IsFocused);

        dialog.Close(false);
        Assert.False(await task);
    }

    [AvaloniaFact]
    public async Task Confirm_button_returns_true()
    {
        var (owner, service) = CreateOwner();
        var task = service.ConfirmAsync("Title", "Message", "Delete", "Cancel");

        var dialog = await WaitForDialogAsync(owner);
        dialog.ConfirmButton.RaiseEvent(new Avalonia.Interactivity.RoutedEventArgs(Button.ClickEvent));

        Assert.True(await task);
    }

    [AvaloniaFact]
    public async Task Cancel_button_returns_false()
    {
        var (owner, service) = CreateOwner();
        var task = service.ConfirmAsync("Title", "Message", "Delete", "Cancel");

        var dialog = await WaitForDialogAsync(owner);
        dialog.CancelButton.RaiseEvent(new Avalonia.Interactivity.RoutedEventArgs(Button.ClickEvent));

        Assert.False(await task);
    }

    [AvaloniaFact]
    public async Task Escape_returns_false()
    {
        var (owner, service) = CreateOwner();
        var task = service.ConfirmAsync("Title", "Message", "Delete", "Cancel");

        var dialog = await WaitForDialogAsync(owner);
        dialog.KeyPress(Key.Escape, RawInputModifiers.None, PhysicalKey.Escape, null);

        Assert.False(await task);
    }

    [AvaloniaFact]
    public async Task Closing_the_window_returns_false()
    {
        var (owner, service) = CreateOwner();
        var task = service.ConfirmAsync("Title", "Message", "Delete", "Cancel");

        var dialog = await WaitForDialogAsync(owner);
        dialog.Close();

        Assert.False(await task);
    }

    [AvaloniaFact]
    public async Task Show_closes_on_its_single_button()
    {
        var (owner, service) = CreateOwner();
        var task = service.ShowAsync("Title", "Message", "Got it");

        var dialog = await WaitForDialogAsync(owner);

        Assert.Equal("Got it", dialog.ConfirmButton.Content);
        Assert.False(dialog.CancelButton.IsVisible);

        dialog.ConfirmButton.RaiseEvent(new Avalonia.Interactivity.RoutedEventArgs(Button.ClickEvent));
        await task;

        Assert.Empty(owner.OwnedWindows);
    }
}
