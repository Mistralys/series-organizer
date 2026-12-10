using CommunityToolkit.Mvvm.ComponentModel;

namespace SeriesOrganizer.App.ViewModels;

/// <summary>Base class of all view models. Deliberately free of Avalonia types so view models stay testable.</summary>
public abstract class ViewModelBase : ObservableObject
{
}
