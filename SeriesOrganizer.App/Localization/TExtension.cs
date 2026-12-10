using Avalonia.Data;
using Avalonia.Markup.Xaml;

namespace SeriesOrganizer.App.Localization;

/// <summary>
/// <c>{loc:T Key}</c>: a one-way binding to <see cref="LocalizationService"/> through its string indexer,
/// so the text follows run-time language changes.
/// </summary>
public sealed class TExtension : MarkupExtension
{
    public TExtension()
    {
    }

    public TExtension(string key) => Key = key;

    public string Key { get; set; } = string.Empty;

    /// <summary>Overrides the service; defaults to <see cref="LocalizationService.Current"/>.</summary>
    public LocalizationService? Service { get; set; }

    public override object ProvideValue(IServiceProvider serviceProvider)
    {
        var service = Service ?? LocalizationService.Current
            ?? throw new InvalidOperationException("LocalizationService is not available; create AppServices first.");

        return new Binding($"[{Key}]") { Source = service, Mode = BindingMode.OneWay };
    }
}
