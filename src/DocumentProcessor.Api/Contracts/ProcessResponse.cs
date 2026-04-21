using DocumentProcessor.Domain.Entities;
using DocumentProcessor.Domain.Enums;

namespace DocumentProcessor.Api.Contracts;

/// <summary>Progress block inside ProcessResponse.</summary>
public sealed class ProcessProgressDto
{
    public int TotalFiles { get; set; }
    public int ProcessedFiles { get; set; }
    public int Percentage { get; set; }
}

/// <summary>Results block inside ProcessResponse.</summary>
public sealed class ProcessResultsDto
{
    public long TotalWords { get; set; }
    public long TotalLines { get; set; }
    public long TotalCharacters { get; set; }
    public IReadOnlyList<string> MostFrequentWords { get; set; } = Array.Empty<string>();
    public IReadOnlyList<string> FilesProcessed { get; set; } = Array.Empty<string>();
    public string Summary { get; set; } = string.Empty;
}

/// <summary>
/// API representation of a Process. The shape matches the challenge PDF sample
/// (process_id, status, progress, started_at, estimated_completion, results)
/// while camelCasing is handled by the JSON serializer settings in Program.cs.
/// </summary>
public sealed class ProcessResponse
{
    public Guid ProcessId { get; set; }
    public ProcessStatus Status { get; set; }
    public ProcessProgressDto Progress { get; set; } = new();
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset? StartedAt { get; set; }
    public DateTimeOffset? CompletedAt { get; set; }
    public DateTimeOffset? EstimatedCompletion { get; set; }
    public string? ErrorMessage { get; set; }
    public ProcessResultsDto Results { get; set; } = new();

    /// <summary>Maps a domain Process to the API response shape.</summary>
    public static ProcessResponse From(Process p) => new()
    {
        ProcessId = p.Id,
        Status = p.Status,
        Progress = new ProcessProgressDto
        {
            TotalFiles = p.TotalFiles,
            ProcessedFiles = p.ProcessedFiles,
            Percentage = p.ProgressPercentage
        },
        CreatedAt = p.CreatedAt,
        StartedAt = p.StartedAt,
        CompletedAt = p.CompletedAt,
        EstimatedCompletion = p.EstimatedCompletion,
        ErrorMessage = p.ErrorMessage,
        Results = new ProcessResultsDto
        {
            TotalWords = p.Results.TotalWords,
            TotalLines = p.Results.TotalLines,
            TotalCharacters = p.Results.TotalCharacters,
            MostFrequentWords = p.Results.GetMostFrequentWords(10),
            FilesProcessed = p.Results.FilesProcessed.ToList(),
            Summary = p.Results.Summary
        }
    };
}
