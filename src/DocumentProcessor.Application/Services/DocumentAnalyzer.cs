using System.Text;
using System.Text.RegularExpressions;
using DocumentProcessor.Application.Abstractions;
using DocumentProcessor.Domain.Entities;

namespace DocumentProcessor.Application.Services;

/// <summary>
/// Pure text analyzer. All methods are CPU-bound and side-effect free,
/// which is why callers offload them to a background thread with Task.Run.
/// Kept in Application (not Infrastructure) because it implements a business rule,
/// not an integration with an external system.
/// </summary>
public sealed class DocumentAnalyzer : IDocumentAnalyzer
{
    // A minimal English stop-word list. Removing these makes the "most frequent words"
    // result meaningful instead of dominated by "the / of / and / to / a".
    // We keep it small intentionally - a configurable list could live in appsettings.
    private static readonly HashSet<string> StopWords = new(StringComparer.OrdinalIgnoreCase)
    {
        "the", "a", "an", "and", "or", "but", "of", "in", "on", "at", "to", "for",
        "with", "as", "by", "is", "are", "was", "were", "be", "been", "being",
        "have", "has", "had", "do", "does", "did", "this", "that", "these", "those",
        "i", "you", "he", "she", "it", "we", "they", "them", "his", "her", "its",
        "their", "our", "my", "your", "not", "no", "so", "if", "then", "than",
        "there", "here", "what", "which", "who", "whom", "from", "into", "about"
    };

    // Matches runs of letters (including accented), ignoring punctuation and numbers.
    // Compiled for speed since we run it repeatedly across batches.
    private static readonly Regex WordPattern = new(
        @"[\p{L}]+",
        RegexOptions.Compiled | RegexOptions.CultureInvariant);

    public ProcessResults AnalyzeDocument(string fileName, string content)
    {
        ArgumentNullException.ThrowIfNull(fileName);
        ArgumentNullException.ThrowIfNull(content);

        var results = new ProcessResults
        {
            TotalCharacters = content.Length,
            TotalLines = CountLines(content),
            FilesProcessed = { fileName }
        };

        foreach (Match match in WordPattern.Matches(content))
        {
            results.TotalWords++;
            var word = match.Value.ToLowerInvariant();
            if (StopWords.Contains(word)) continue;
            results.WordFrequencies[word] = results.WordFrequencies.GetValueOrDefault(word) + 1;
        }

        results.Summary = BuildExtractiveSummary(content);
        return results;
    }

    public ProcessResults AnalyzeBatch(IEnumerable<(string FileName, string Content)> batch)
    {
        ArgumentNullException.ThrowIfNull(batch);

        var aggregate = new ProcessResults();
        foreach (var (fileName, content) in batch)
        {
            aggregate.Merge(AnalyzeDocument(fileName, content));
        }
        return aggregate;
    }

    // Line count including the final line if the file doesn't end with a newline.
    private static int CountLines(string content)
    {
        if (content.Length == 0) return 0;
        var count = 1;
        foreach (var c in content)
        {
            if (c == '\n') count++;
        }
        // If the file ended with a newline, we over-counted by one.
        if (content[^1] == '\n') count--;
        return count;
    }

    // Lightweight extractive summary: first 2 non-empty sentences, capped at 300 chars.
    // A production system would use an LLM-based summarizer; this is a deliberate
    // baseline that's fast, deterministic, and needs no external dependencies.
    private static string BuildExtractiveSummary(string content)
    {
        const int maxSentences = 2;
        const int maxLength = 300;

        var sb = new StringBuilder();
        var taken = 0;
        var start = 0;
        for (var i = 0; i < content.Length && taken < maxSentences; i++)
        {
            var c = content[i];
            if (c is '.' or '!' or '?')
            {
                var sentence = content.Substring(start, i - start + 1).Trim();
                if (sentence.Length > 3)
                {
                    if (sb.Length > 0) sb.Append(' ');
                    sb.Append(sentence);
                    taken++;
                }
                start = i + 1;
            }
        }

        var summary = sb.ToString();
        return summary.Length > maxLength ? summary[..maxLength] + "..." : summary;
    }
}
