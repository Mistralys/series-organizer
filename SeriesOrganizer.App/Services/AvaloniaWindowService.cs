using Avalonia.Controls;

namespace SeriesOrganizer.App.Services;

/// <summary>
/// <see cref="IWindowService"/> over the main window, with registries of window factories: per view model type
/// for generic dialogs and per <see cref="WindowKind"/> for the windows the main window opens.
/// </summary>
public sealed class AvaloniaWindowService : IWindowService
{
    private readonly WindowHost host;
    private readonly Dictionary<Type, Func<Window>> factories = new();
    private readonly Dictionary<WindowKind, Func<object?, Window>> kindFactories = new();

    public AvaloniaWindowService(WindowHost host) => this.host = host;

    /// <summary>Registers the window created for view models of type <typeparamref name="TViewModel"/>.</summary>
    public void Register<TViewModel>(Func<Window> windowFactory) =>
        factories[typeof(TViewModel)] = windowFactory;

    /// <summary>Registers the window for a <see cref="WindowKind"/>; the factory receives the opener's argument, if any.</summary>
    public void Register(WindowKind kind, Func<object?, Window> windowFactory) =>
        kindFactories[kind] = windowFactory;

    public void CloseMainWindow() => host.MainWindow?.Close();

    public Task ShowDialogAsync(object viewModel)
    {
        ArgumentNullException.ThrowIfNull(viewModel);

        if (!factories.TryGetValue(viewModel.GetType(), out var factory))
        {
            throw new InvalidOperationException($"No window is registered for {viewModel.GetType().Name}.");
        }

        var window = factory();
        window.DataContext = viewModel;
        return window.ShowDialog(host.RequireMainWindow());
    }

    public Task ShowSeriesAsync() => ShowModeless(WindowKind.Series, null);

    public Task ShowUnrecognizedAsync(IReadOnlyList<string> files)
    {
        ArgumentNullException.ThrowIfNull(files);

        return ShowModeless(WindowKind.Unrecognized, files);
    }

    public Task ShowCleanupAsync() => ShowModal(WindowKind.Cleanup, null);

    public Task ShowCopyAsync() => ShowModal(WindowKind.Copy, null);

    public Task ShowSettingsAsync() => ShowModal(WindowKind.Settings, null);

    private Window Create(WindowKind kind, object? argument)
    {
        if (!kindFactories.TryGetValue(kind, out var factory))
        {
            throw new InvalidOperationException($"No window is registered for {kind}.");
        }

        return factory(argument);
    }

    private Task ShowModal(WindowKind kind, object? argument) =>
        Create(kind, argument).ShowDialog(host.RequireMainWindow());

    private Task ShowModeless(WindowKind kind, object? argument)
    {
        var window = Create(kind, argument);
        var closed = new TaskCompletionSource();
        window.Closed += (_, _) => closed.TrySetResult();
        window.Show(host.RequireMainWindow());
        return closed.Task;
    }
}
