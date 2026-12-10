namespace SeriesOrganizer.Tests.TestSupport;

/// <summary>
/// A unique per-test directory under <see cref="Path.GetTempPath"/>, deleted on dispose.
/// </summary>
public sealed class TempDirectory : IDisposable
{
    public TempDirectory()
    {
        Path = System.IO.Path.Combine(
            System.IO.Path.GetTempPath(),
            "SeriesOrganizerTests-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(Path);
    }

    public string Path { get; }

    /// <summary>Combines the given segments below the temp directory.</summary>
    public string Combine(params string[] segments) =>
        System.IO.Path.Combine([Path, .. segments]);

    public void Dispose()
    {
        try
        {
            if (Directory.Exists(Path))
            {
                Directory.Delete(Path, recursive: true);
            }
        }
        catch (IOException)
        {
            // Best effort: a locked temp file must not fail the test run.
        }
        catch (UnauthorizedAccessException)
        {
        }
    }
}
