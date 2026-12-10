namespace SeriesOrganizer.App.ViewModels;

/// <summary>One unrecognized file: its name without extension and its full path.</summary>
public sealed class UnrecognizedRow
{
    public UnrecognizedRow(string path)
    {
        Path = path;
        Name = System.IO.Path.GetFileNameWithoutExtension(path);
    }

    public string Name { get; }

    public string Path { get; }
}

/// <summary>The non-modal Unrecognized window: the files of the last scan that matched no known series.</summary>
public sealed class UnrecognizedViewModel : ViewModelBase
{
    public UnrecognizedViewModel(IEnumerable<string> files)
    {
        ArgumentNullException.ThrowIfNull(files);

        Rows = files.Select(f => new UnrecognizedRow(f)).ToList();
    }

    public IReadOnlyList<UnrecognizedRow> Rows { get; }
}
