using Avalonia.Controls;
using SeriesOrganizer.App.ViewModels;

namespace SeriesOrganizer.App.Views;

/// <summary>
/// The non-modal Series window. All behaviour lives in <see cref="SeriesViewModel"/>; this moves the focus back to
/// the name field after an add and releases the view model when the window closes.
/// </summary>
public partial class SeriesWindow : Window
{
    private SeriesViewModel? attached;

    public SeriesWindow()
    {
        InitializeComponent();
        DataContextChanged += OnDataContextChanged;
        Closed += OnClosed;
    }

    private void OnDataContextChanged(object? sender, EventArgs e)
    {
        Detach();
        attached = DataContext as SeriesViewModel;
        if (attached is not null)
        {
            attached.NameFocusRequested += OnNameFocusRequested;
        }
    }

    private void OnNameFocusRequested(object? sender, EventArgs e) => this.FindControl<TextBox>("NameBox")?.Focus();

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
            attached.NameFocusRequested -= OnNameFocusRequested;
            attached = null;
        }
    }
}
