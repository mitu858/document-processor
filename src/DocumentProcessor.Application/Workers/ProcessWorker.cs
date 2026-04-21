using DocumentProcessor.Application.Abstractions;
using DocumentProcessor.Domain.Entities;
using Microsoft.Extensions.Logging;

namespace DocumentProcessor.Application.Workers;

/// <summary>
/// The actual batch-processing loop for one Process. One ProcessWorker runs on a ThreadPool
/// thread per active process, orchestrated by ProcessManager. The worker is intentionally
/// small: it reads files in batches, offloads CPU-bound analysis to Task.Run so it doesn't
/// starve the thread pool with sync CPU work, and persists progress after each batch.
/// </summary>
public sealed class ProcessWorker
{
    private readonly IFileLoader _fileLoader;
    private readonly IDocumentAnalyzer _analyzer;
    private readonly IProcessRepository _repository;
    private readonly ILogger<ProcessWorker> _logger;

    public ProcessWorker(
        IFileLoader fileLoader,
        IDocumentAnalyzer analyzer,
        IProcessRepository repository,
        ILogger<ProcessWorker> logger)
    {
        _fileLoader = fileLoader;
        _analyzer = analyzer;
        _repository = repository;
        _logger = logger;
    }

    /// <summary>
    /// Run the full process to completion (or to cancellation/failure).
    /// Exceptions are caught and translated to MarkFailed so the process ends in a terminal state.
    /// </summary>
    public async Task RunAsync(Process process, ProcessHandle handle, CancellationToken cancellationToken)
    {
        var ct = cancellationToken;

        try
        {
            _logger.LogInformation("Worker starting for process {ProcessId} (folder={Folder}, batchSize={BatchSize})",
                process.Id, process.FolderPath, process.BatchSize);

            var files = _fileLoader.ListTextFiles(process.FolderPath);
            process.SetTotalFiles(files.Count);
            process.MarkRunning();
            await _repository.UpdateAsync(process, ct);

            if (files.Count == 0)
            {
                _logger.LogWarning("Process {ProcessId} found zero files in {Folder}", process.Id, process.FolderPath);
                process.MarkCompleted();
                await _repository.UpdateAsync(process, ct);
                return;
            }

            foreach (var batch in Batch(files, process.BatchSize))
            {
                // Respect a stop request before loading anything new.
                ct.ThrowIfCancellationRequested();

                // Block the loop while paused. This doesn't spin: ManualResetEventSlim
                // transitions to a kernel wait after a short spin period.
                handle.WaitIfPaused(ct);

                // If the pause wait was cancelled, we'll throw and transition to STOPPED below.
                ct.ThrowIfCancellationRequested();

                // If we come out of PAUSED the stored status is still Paused - flip back to Running
                // so GET /status reflects reality. Checked per batch so Resume takes effect quickly.
                if (process.Status == Domain.Enums.ProcessStatus.Paused)
                {
                    process.MarkRunning();
                    await _repository.UpdateAsync(process, ct);
                }

                var pairs = new List<(string, string)>(batch.Count);
                foreach (var path in batch)
                {
                    ct.ThrowIfCancellationRequested();
                    var content = await _fileLoader.ReadFileAsync(path, ct);
                    pairs.Add((Path.GetFileName(path), content));
                }

                // CPU-bound work on a dedicated thread. Without Task.Run here the analysis
                // would monopolize whatever thread this worker is on and degrade overall
                // throughput when multiple processes run concurrently.
                var batchResult = await Task.Run(() => _analyzer.AnalyzeBatch(pairs), ct);

                process.ApplyBatchResult(batchResult);
                await _repository.UpdateAsync(process, ct);

                _logger.LogInformation(
                    "Process {ProcessId} batch complete ({Processed}/{Total}, {Pct}%)",
                    process.Id, process.ProcessedFiles, process.TotalFiles, process.ProgressPercentage);
            }

            process.MarkCompleted();
            await _repository.UpdateAsync(process, ct);
            _logger.LogInformation("Process {ProcessId} completed", process.Id);
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested)
        {
            // Stop requested by the user.
            _logger.LogInformation("Process {ProcessId} stopped by request", process.Id);
            // Re-fetch in case the status was already mutated to STOPPED from the API thread.
            var latest = await _repository.GetByIdAsync(process.Id, CancellationToken.None);
            if (latest is not null && latest.Status is not Domain.Enums.ProcessStatus.Stopped)
            {
                latest.MarkStopped();
                await _repository.UpdateAsync(latest, CancellationToken.None);
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Process {ProcessId} failed unexpectedly", process.Id);
            try
            {
                var latest = await _repository.GetByIdAsync(process.Id, CancellationToken.None);
                if (latest is not null && !Domain.StateMachine.ProcessStateMachine.IsTerminal(latest.Status))
                {
                    latest.MarkFailed(ex.Message);
                    await _repository.UpdateAsync(latest, CancellationToken.None);
                }
            }
            catch (Exception persistEx)
            {
                _logger.LogError(persistEx, "Failed to persist FAILED state for process {ProcessId}", process.Id);
            }
        }
    }

    // Simple yielding batcher - avoids LINQ overhead and materializes each batch once.
    private static IEnumerable<List<T>> Batch<T>(IReadOnlyList<T> source, int size)
    {
        var buffer = new List<T>(size);
        foreach (var item in source)
        {
            buffer.Add(item);
            if (buffer.Count == size)
            {
                yield return buffer;
                buffer = new List<T>(size);
            }
        }
        if (buffer.Count > 0) yield return buffer;
    }
}
