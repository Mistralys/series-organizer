using Avalonia.Controls;
using SeriesOrganizer.App.ViewModels;

namespace SeriesOrganizer.App.Views;

/// <summary>
/// The modal Cleanup window. All behaviour lives in <see cref="CleanupViewModel"/>; this starts the folder search when
/// the window opens, closes on the view model's request and releases the view model when the window closes.
/// </summary>
public partial class CleanupWindow : Window
{
    private CleanupViewModel? attached;

    public CleanupWindow()
    {
        InitializeComponent();
        DataContextChanged += OnDataContextChanged;
        Opened += OnOpened;
        Closed += OnClosed;
    }

    private void OnDataContextChanged(object? sender, EventArgs e)
    {
        Detach();
        attached = DataContext as CleanupViewModel;
        if (attached is not null)
        {
            attached.CloseRequested += OnCloseRequested;
        }
    }

    private async void OnOpened(object? sender, EventArgs e)
    {
        if (attached is not null)
        {
            await attached.InitializeAsync();
        }
    }

    private void OnCloseRequested(object? sender, EventArgs e) => Close();

    private void OnClosed(object? sender, EventArgs e)
    {
        var viewModel = attached;
        Detach();
        viewModel?.Dispose();
    }

    private void Detach()
    {
        if (attached is not null)
        {
            attached.CloseRequested -= OnCloseRequested;
            attached = null;
        }
    }
}
