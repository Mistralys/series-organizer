namespace SeriesOrganizer.Core.Storage;

public enum SeriesListFileFailure
{
    /// <summary>The file does not exist.</summary>
    Missing,

    /// <summary>The file exists but could not be read.</summary>
    Unreadable,

    /// <summary>The content is not a valid series list.</summary>
    Malformed,

    /// <summary>The file declares a format version this build does not support.</summary>
    UnsupportedVersion
}

/// <summary>An import file could not be used. Carries a typed reason and no localized text.</summary>
public sealed class SeriesListFileException : Exception
{
    public SeriesListFileException(SeriesListFileFailure reason, string path, string? detail = null)
        : base($"The series list '{path}' could not be imported ({reason}){(string.IsNullOrEmpty(detail) ? string.Empty : ": " + detail)}.")
    {
        Reason = reason;
        Path = path;
    }

    public SeriesListFileFailure Reason { get; }

    public string Path { get; }
}
