using Avalonia.Controls;
using SeriesOrganizer.App.ViewModels;

namespace SeriesOrganizer.App.Views;

/// <summary>The main window. All behaviour lives in <see cref="MainViewModel"/>; this only reports start-up warnings.</summary>
public partial class MainWindow : Window
{
    public MainWindow()
    {
        InitializeComponent();
        Opened += OnOpened;
    }

    private async void OnOpened(object? sender, EventArgs e)
    {
        if (DataContext is MainViewModel viewModel)
        {
            await viewModel.InitializeAsync();
        }
    }
}
