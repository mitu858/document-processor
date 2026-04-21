namespace DocumentProcessor.Application.Abstractions;

/// <summary>
/// Abstraction over "where do text files come from". Today we load from the local
/// filesystem; tomorrow an S3- or blob-backed implementation could slot in without
/// touching business logic.
/// </summary>
public interface IFileLoader
{
    /// <summary>
    /// Enumerate the full set of text file paths in the target folder.
    /// Used once per process (at start) to determine total file count.
    /// </summary>
    IReadOnlyList<string> ListTextFiles(string folderPath);

    /// <summary>Asynchronously read the full content of a single file.</summary>
    Task<string> ReadFileAsync(string filePath, CancellationToken cancellationToken = default);
}
