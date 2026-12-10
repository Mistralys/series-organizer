using Avalonia.Controls;
using SeriesOrganizer.App.ViewModels;

namespace SeriesOrganizer.App.Views;

/// <summary>
/// The modal Copy window. All behaviour lives in <see cref="CopyViewModel"/>; this closes on the view model's request
/// and releases the view model (cancelling a running copy) when the window closes.
/// </summary>
public partial class CopyWindow : Window
{
    private CopyViewModel? attached;

    public CopyWindow()
    {
        InitializeComponent();
        DataContextChanged += OnDataContextChanged;
        Closed += OnClosed;
    }

    private void OnDataContextChanged(object? sender, EventArgs e)
    {
        Detach();
        attached = DataContext as CopyViewModel;
        if (attached is not null)
        {
            attached.CloseRequested += OnCloseRequested;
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
