using Avalonia.Controls;
using SeriesOrganizer.App.ViewModels;

namespace SeriesOrganizer.App.Views;

/// <summary>
/// The modal Settings window. All behaviour lives in <see cref="SettingsViewModel"/>; this closes on the view model's request
/// and releases the view model when the window closes.
/// </summary>
public partial class SettingsWindow : Window
{
    private SettingsViewModel? attached;

    public SettingsWindow()
    {
        InitializeComponent();
        DataContextChanged += OnDataContextChanged;
        Closed += OnClosed;
    }

    private void OnDataContextChanged(object? sender, EventArgs e)
    {
        Detach();
        attached = DataContext as SettingsViewModel;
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
