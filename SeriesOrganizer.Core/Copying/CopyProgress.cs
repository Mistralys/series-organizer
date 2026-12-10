namespace SeriesOrganizer.Core.Copying;

/// <summary>Progress after a file was handled (copied or skipped as up to date).</summary>
/// <param name="CurrentFile">Full path of the source file just handled.</param>
public sealed record CopyProgress(string CurrentFile, int FilesDone, int FilesTotal, long BytesDone, long BytesTotal);
