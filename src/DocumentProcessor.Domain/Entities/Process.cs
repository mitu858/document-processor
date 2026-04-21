using DocumentProcessor.Domain.Enums;
using DocumentProcessor.Domain.StateMachine;

namespace DocumentProcessor.Domain.Entities;

/// <summary>
/// Aggregate root for a document processing job.
/// All state changes MUST go through the provided methods so that
/// ProcessStateMachine invariants are enforced - never mutate Status directly.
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

    /// <summary>
    /// Populated only when Status == FAILED. Captures the reason the process terminated
    /// unexpectedly, so the client can see it via GET /process/status.
    /// </summary>
    public string? ErrorMessage { get; private set; }

    /// <summary>
    /// Aggregated analytics. Lazily populated as batches complete.
    /// </summary>
    public ProcessResults Results { get; private set; } = new();

    // Parameterless ctor for EF Core materialization only. Keep private
    // so application code is forced through Create(...).
    private Process() { }

    /// <summary>
    /// Factory method. A new process always starts in PENDING with no progress.
    /// </summary>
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

    /// <summary>Records how many files the worker found in the target folder.</summary>
    public void SetTotalFiles(int total)
    {
        if (total < 0) throw new ArgumentOutOfRangeException(nameof(total));
        TotalFiles = total;
    }

    /// <summary>Transitions PENDING/PAUSED -> RUNNING.</summary>
    public void MarkRunning()
    {
        ProcessStateMachine.EnsureTransition(Status, ProcessStatus.Running);
        Status = ProcessStatus.Running;
        StartedAt ??= DateTimeOffset.UtcNow;
    }

    /// <summary>Transitions RUNNING -> PAUSED.</summary>
    public void MarkPaused()
    {
        ProcessStateMachine.EnsureTransition(Status, ProcessStatus.Paused);
        Status = ProcessStatus.Paused;
    }

    /// <summary>Transitions RUNNING -> COMPLETED (happy path, end of batches).</summary>
    public void MarkCompleted()
    {
        ProcessStateMachine.EnsureTransition(Status, ProcessStatus.Completed);
        Status = ProcessStatus.Completed;
        CompletedAt = DateTimeOffset.UtcNow;
    }

    /// <summary>Transitions current state -> FAILED with an error message.</summary>
    public void MarkFailed(string errorMessage)
    {
        ProcessStateMachine.EnsureTransition(Status, ProcessStatus.Failed);
        Status = ProcessStatus.Failed;
        ErrorMessage = errorMessage;
        CompletedAt = DateTimeOffset.UtcNow;
    }

    /// <summary>Transitions current state -> STOPPED (manual cancellation).</summary>
    public void MarkStopped()
    {
        ProcessStateMachine.EnsureTransition(Status, ProcessStatus.Stopped);
        Status = ProcessStatus.Stopped;
        CompletedAt = DateTimeOffset.UtcNow;
    }

    /// <summary>Merges a batch's analytics into the aggregate totals.</summary>
    public void ApplyBatchResult(ProcessResults batch)
    {
        Results.Merge(batch);
        ProcessedFiles += batch.FilesProcessed.Count;
    }

    /// <summary>Integer percentage of files processed so far, in [0, 100].</summary>
    public int ProgressPercentage
        => TotalFiles == 0 ? 0 : (int)Math.Round(100.0 * ProcessedFiles / TotalFiles);

    /// <summary>
    /// Rough estimate of when processing will finish, based on average per-file time so far.
    /// Returns null until we have at least one processed file and a StartedAt timestamp.
    /// </summary>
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
