using DocumentProcessor.Domain.Entities;

namespace DocumentProcessor.Application.Abstractions;

/// <summary>
/// Pure text analysis contract. Implementations should be CPU-bound and side-effect free,
/// which lets callers offload them with Task.Run to keep the event loop responsive.
/// </summary>
public interface IDocumentAnalyzer
{
    /// <summary>
    /// Extract statistics (word/line/character counts, frequency map, summary) from
    /// a single document's content.
    /// </summary>
    ProcessResults AnalyzeDocument(string fileName, string content);

    /// <summary>
    /// Analyze a batch of (fileName, content) pairs and return the merged ProcessResults.
    /// A convenience over calling AnalyzeDocument per file.
    /// </summary>
    ProcessResults AnalyzeBatch(IEnumerable<(string FileName, string Content)> batch);
}
