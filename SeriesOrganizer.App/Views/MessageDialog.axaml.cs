using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;

namespace SeriesOrganizer.App.Views;

/// <summary>
/// Modal message window. Closes with <c>true</c> only through the confirm/OK button; Escape, the
/// window's close button and the Cancel button all yield <c>false</c>.
/// </summary>
public partial class MessageDialog : Window
{
    public MessageDialog() => InitializeComponent();

    /// <summary>The button that gets focus when the dialog opens: Cancel for confirmations, OK for information.</summary>
    internal Button DefaultButton { get; private set; } = null!;

    /// <summary>A dialog with a single OK button.</summary>
    public static MessageDialog CreateInformation(string title, string message, string okText)
    {
        var dialog = new MessageDialog { Title = title };
        dialog.Configure(message, confirmText: okText, cancelText: null);
        return dialog;
    }

    /// <summary>A dialog with confirm and cancel buttons; cancel is the default.</summary>
    public static MessageDialog CreateConfirmation(string title, string message, string confirmText, string cancelText)
    {
        var dialog = new MessageDialog { Title = title };
        dialog.Configure(message, confirmText, cancelText);
        return dialog;
    }

    private void Configure(string message, string confirmText, string? cancelText)
    {
        MessageText.Text = message;

        var confirm = ConfirmButton;
        var cancel = CancelButton;

        confirm.Content = confirmText;
        confirm.Click += (_, _) => Close(true);

        if (cancelText is null)
        {
            // Information: the single button is both default and confirm.
            cancel.IsVisible = false;
            cancel.IsDefault = false;
            confirm.IsDefault = true;
            DefaultButton = confirm;
        }
        else
        {
            cancel.Content = cancelText;
            cancel.Click += (_, _) => Close(false);
            DefaultButton = cancel;
        }

        Opened += (_, _) => DefaultButton.Focus();
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        if (e.Key == Key.Escape && !e.Handled)
        {
            e.Handled = true;
            Close(false);
            return;
        }

        base.OnKeyDown(e);
    }
}
