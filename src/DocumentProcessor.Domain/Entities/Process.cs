using DocumentProcessor.Domain.Enums;

namespace DocumentProcessor.Domain.Entities;

/// <summary>
/// Aggregate root for a document processing job.
/// Transitions are currently set directly; will be hardened with a state machine
/// in the next commit so invariants are enforced in one place.
/// </summary>
public sealed class Process
{
    public Guid Id { get; private set; }
    public string FolderPath { get; private set; } = string.Empty;
    public int BatchSize { get; private set; }
    public ProcessStatus Status { get; private set; }
    public int TotalFiles { get; private set; }
    public int ProcessedFiles { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }
    public DateTimeOffset? StartedAt { get; private set; }
    public DateTimeOffset? CompletedAt { get; private set; }
    public string? ErrorMessage { get; private set; }

    public ProcessResults Results { get; private set; } = new();

    private Process() { }

    public static Process Create(string folderPath, int batchSize)
    {
        if (string.IsNullOrWhiteSpace(folderPath))
            throw new ArgumentException("Folder path is required.", nameof(folderPath));
        if (batchSize < 1)
            throw new ArgumentOutOfRangeException(nameof(batchSize), "Batch size must be >= 1.");

        return new Process
        {
            Id = Guid.NewGuid(),
            FolderPath = folderPath,
            BatchSize = batchSize,
            Status = ProcessStatus.Pending,
            CreatedAt = DateTimeOffset.UtcNow
        };
    }

    public void SetTotalFiles(int total)
    {
        if (total < 0) throw new ArgumentOutOfRangeException(nameof(total));
        TotalFiles = total;
    }

    public void MarkRunning()
    {
        Status = ProcessStatus.Running;
        StartedAt ??= DateTimeOffset.UtcNow;
    }

    public void MarkPaused() => Status = ProcessStatus.Paused;

    public void MarkCompleted()
    {
        Status = ProcessStatus.Completed;
        CompletedAt = DateTimeOffset.UtcNow;
    }

    public void MarkFailed(string errorMessage)
    {
        Status = ProcessStatus.Failed;
        ErrorMessage = errorMessage;
        CompletedAt = DateTimeOffset.UtcNow;
    }

    public void MarkStopped()
    {
        Status = ProcessStatus.Stopped;
        CompletedAt = DateTimeOffset.UtcNow;
    }

    public void ApplyBatchResult(ProcessResults batch)
    {
        Results.Merge(batch);
        ProcessedFiles += batch.FilesProcessed.Count;
    }

    public int ProgressPercentage
        => TotalFiles == 0 ? 0 : (int)Math.Round(100.0 * ProcessedFiles / TotalFiles);

    public DateTimeOffset? EstimatedCompletion
    {
        get
        {
            if (StartedAt is null || ProcessedFiles == 0 || ProcessedFiles >= TotalFiles)
                return null;

            var elapsed = DateTimeOffset.UtcNow - StartedAt.Value;
            var perFile = elapsed / ProcessedFiles;
            var remaining = TotalFiles - ProcessedFiles;
            return DateTimeOffset.UtcNow + (perFile * remaining);
        }
    }
}
