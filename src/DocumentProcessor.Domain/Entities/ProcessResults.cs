namespace DocumentProcessor.Domain.Entities;

/// <summary>
/// Aggregated analytics for a process. Mutable by design - the worker accumulates
/// batch results into the parent Process as it advances.
/// </summary>
public sealed class ProcessResults
{
    public long TotalWords { get; set; }
    public long TotalLines { get; set; }
    public long TotalCharacters { get; set; }

    /// <summary>
    /// Files that have been fully processed so far. Used for progress reporting
    /// and to resume (if we ever add resume-from-checkpoint semantics).
    /// </summary>
    public List<string> FilesProcessed { get; set; } = new();

    /// <summary>
    /// Word frequency counts aggregated across all processed files.
    /// We keep the full map internally so batches can merge cleanly; the API
    /// exposes only the top-N most frequent words.
    /// </summary>
    public Dictionary<string, long> WordFrequencies { get; set; } = new();

    /// <summary>
    /// Running content summary - first few sentences of processed content,
    /// capped in length. A more sophisticated LLM-based summary would live
    /// in a separate Summarizer service; this is a lightweight extractive baseline.
    /// </summary>
    public string Summary { get; set; } = string.Empty;

    /// <summary>Returns the top-N most frequent words across all processed content.</summary>
    public IReadOnlyList<string> GetMostFrequentWords(int topN = 10)
        => WordFrequencies
            .OrderByDescending(kv => kv.Value)
            .ThenBy(kv => kv.Key)
            .Take(topN)
            .Select(kv => kv.Key)
            .ToList();

    /// <summary>Merges the results of one batch into the running totals.</summary>
    public void Merge(ProcessResults batch)
    {
        ArgumentNullException.ThrowIfNull(batch);

        TotalWords += batch.TotalWords;
        TotalLines += batch.TotalLines;
        TotalCharacters += batch.TotalCharacters;
        FilesProcessed.AddRange(batch.FilesProcessed);

        foreach (var (word, count) in batch.WordFrequencies)
        {
            WordFrequencies[word] = WordFrequencies.GetValueOrDefault(word) + count;
        }

        // Keep the first summary we got - it's an extractive summary of the earliest
        // content, which is a reasonable proxy for "what this corpus is about".
        if (string.IsNullOrEmpty(Summary) && !string.IsNullOrEmpty(batch.Summary))
        {
            Summary = batch.Summary;
        }
    }
}
