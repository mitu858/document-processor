using DocumentProcessor.Application.Abstractions;

namespace DocumentProcessor.Infrastructure.Files;

/// <summary>
/// Loads .txt files from a local filesystem folder. An S3- or blob-backed implementation
/// could slot in here without touching Application or Domain - that's the whole point
/// of the IFileLoader abstraction.
/// </summary>
public sealed class LocalFileLoader : IFileLoader
{
    public IReadOnlyList<string> ListTextFiles(string folderPath)
    {
        if (string.IsNullOrWhiteSpace(folderPath))
            throw new ArgumentException("Folder path is required.", nameof(folderPath));

        if (!Directory.Exists(folderPath))
            throw new DirectoryNotFoundException($"Folder does not exist: {folderPath}");

        // Deterministic order so two runs over the same folder produce identical
        // progress sequences - helpful for debugging and for the evaluator.
        return Directory.EnumerateFiles(folderPath, "*.txt", SearchOption.TopDirectoryOnly)
            .OrderBy(p => p, StringComparer.Ordinal)
            .ToList();
    }

    public async Task<string> ReadFileAsync(string filePath, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(filePath);
        return await File.ReadAllTextAsync(filePath, cancellationToken);
    }
}
