using System.Collections.Concurrent;
using DocumentProcessor.Application.Abstractions;
using DocumentProcessor.Application.Workers;
using DocumentProcessor.Domain.Entities;
using DocumentProcessor.Domain.Exceptions;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace DocumentProcessor.Application.Services;

/// <summary>
/// Singleton orchestrator. Holds the in-memory registry of active workers (handles),
/// spawns them on start, and translates API-level commands (stop/pause/resume) into
/// signals on the corresponding handle. All state transitions are validated against
/// ProcessStateMachine via the Process entity's methods.
///
/// Lifetime contract:
///  - This class is registered as Singleton because the handle registry MUST survive
///    across HTTP requests (otherwise stop/pause/resume issued by a second request
///    would find an empty registry).
///  - IProcessRepository is Scoped (it wraps DbContext, which is not thread-safe).
///    A Singleton cannot receive a Scoped service by constructor injection, so we
///    resolve the repository on demand from IServiceScopeFactory inside a tight
///    using-scope per operation. This is the canonical pattern for mixing lifetimes.
///
/// Concurrency notes:
///  - The handle registry is a ConcurrentDictionary (many readers + occasional writers);
///  - Each worker runs on its own Task via Task.Run, so concurrent processes run in parallel;
///  - State mutations on a single Process go through entity methods (the state machine
///    ensures only valid transitions) and are then persisted, so no "lost update" windows
///    on status changes for a single process.
/// </summary>
public sealed class ProcessManager : IProcessManager, IAsyncDisposable
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<ProcessManager> _logger;
    private readonly ILoggerFactory _loggerFactory;

    // ProcessId -> handle for active workers. Completed/Failed/Stopped processes
    // eventually get removed from this map, but the data lives on in the repository.
    private readonly ConcurrentDictionary<Guid, ProcessHandle> _handles = new();

    public ProcessManager(
        IServiceScopeFactory scopeFactory,
        ILogger<ProcessManager> logger,
        ILoggerFactory loggerFactory)
    {
        _scopeFactory = scopeFactory;
        _logger = logger;
        _loggerFactory = loggerFactory;
    }

    public async Task<Process> StartNewAsync(string folderPath, int batchSize, CancellationToken cancellationToken = default)
    {
        var process = Process.Create(folderPath, batchSize);

        // Scope is contained: we only use it to persist the initial record.
        // The worker (spawned below) creates its own scope inside RunWorkerAsync,
        // so by the time this scope disposes, no one is still using its DbContext.
        using (var scope = _scopeFactory.CreateScope())
        {
            var repo = scope.ServiceProvider.GetRequiredService<IProcessRepository>();
            await repo.AddAsync(process, cancellationToken);
        }

        var handle = new ProcessHandle(process.Id);
        _handles[process.Id] = handle;

        // Fire-and-forget the worker on the thread pool. We keep a reference to the
        // Task on the handle for diagnostics and graceful shutdown.
        handle.WorkerTask = Task.Run(() => RunWorkerAsync(process.Id, handle), handle.Cts.Token);

        _logger.LogInformation("Process {ProcessId} registered and started", process.Id);
        return process;
    }

    public async Task<Process> StopAsync(Guid processId, CancellationToken cancellationToken = default)
    {
        using var scope = _scopeFactory.CreateScope();
        var repo = scope.ServiceProvider.GetRequiredService<IProcessRepository>();

        var process = await LoadOrThrowAsync(repo, processId, cancellationToken);

        // The state machine refuses transitions from terminal states - surface that
        // as the domain exception the API middleware translates to 409.
        if (Domain.StateMachine.ProcessStateMachine.IsTerminal(process.Status))
        {
            throw new InvalidStateTransitionException(process.Status, Domain.Enums.ProcessStatus.Stopped);
        }

        // Mark STOPPED immediately for a snappy API response, then signal the worker.
        // The worker will observe cancellation on its next batch boundary and exit.
        process.MarkStopped();
        await repo.UpdateAsync(process, cancellationToken);

        if (_handles.TryGetValue(processId, out var handle))
        {
            // If paused, releasing the gate lets the worker observe cancellation.
            handle.Resume();
            handle.Stop();
        }

        return process;
    }

    public async Task<Process> PauseAsync(Guid processId, CancellationToken cancellationToken = default)
    {
        using var scope = _scopeFactory.CreateScope();
        var repo = scope.ServiceProvider.GetRequiredService<IProcessRepository>();

        var process = await LoadOrThrowAsync(repo, processId, cancellationToken);
        process.MarkPaused(); // state machine enforces RUNNING -> PAUSED
        await repo.UpdateAsync(process, cancellationToken);

        if (_handles.TryGetValue(processId, out var handle))
        {
            handle.Pause();
        }
        return process;
    }

    public async Task<Process> ResumeAsync(Guid processId, CancellationToken cancellationToken = default)
    {
        using var scope = _scopeFactory.CreateScope();
        var repo = scope.ServiceProvider.GetRequiredService<IProcessRepository>();

        var process = await LoadOrThrowAsync(repo, processId, cancellationToken);
        process.MarkRunning(); // state machine enforces PAUSED -> RUNNING
        await repo.UpdateAsync(process, cancellationToken);

        if (_handles.TryGetValue(processId, out var handle))
        {
            handle.Resume();
        }
        return process;
    }

    public async Task<Process> GetAsync(Guid processId, CancellationToken cancellationToken = default)
    {
        using var scope = _scopeFactory.CreateScope();
        var repo = scope.ServiceProvider.GetRequiredService<IProcessRepository>();
        return await LoadOrThrowAsync(repo, processId, cancellationToken);
    }

    public async Task<IReadOnlyList<Process>> ListAsync(CancellationToken cancellationToken = default)
    {
        using var scope = _scopeFactory.CreateScope();
        var repo = scope.ServiceProvider.GetRequiredService<IProcessRepository>();
        return await repo.ListAsync(cancellationToken);
    }

    // Tiny helper to keep each operation's scope block readable.
    private static async Task<Process> LoadOrThrowAsync(IProcessRepository repo, Guid processId, CancellationToken ct)
    {
        var process = await repo.GetByIdAsync(processId, ct);
        return process ?? throw new ProcessNotFoundException(processId);
    }

    // Runs inside its own DI scope so the worker gets its own DbContext/Repository instance
    // (important because DbContext is scoped and not thread-safe across the app).
    private async Task RunWorkerAsync(Guid processId, ProcessHandle handle)
    {
        using var scope = _scopeFactory.CreateScope();
        var sp = scope.ServiceProvider;

        var repo = sp.GetRequiredService<IProcessRepository>();
        var fileLoader = sp.GetRequiredService<IFileLoader>();
        var analyzer = sp.GetRequiredService<IDocumentAnalyzer>();
        var worker = new ProcessWorker(fileLoader, analyzer, repo, _loggerFactory.CreateLogger<ProcessWorker>());

        try
        {
            // Reload the process inside the scope so the worker's DbContext tracks it.
            var scoped = await repo.GetByIdAsync(processId, CancellationToken.None);
            if (scoped is null)
            {
                _logger.LogWarning("Process {ProcessId} vanished before worker could pick it up", processId);
                return;
            }
            await worker.RunAsync(scoped, handle, handle.Cts.Token);
        }
        finally
        {
            if (_handles.TryRemove(processId, out var removed))
            {
                removed.Dispose();
            }
        }
    }

    public async ValueTask DisposeAsync()
    {
        // Graceful shutdown: signal every active worker to stop and wait briefly.
        // This runs during application shutdown so the web host drains cleanly.
        foreach (var kv in _handles)
        {
            kv.Value.Resume(); // let any paused worker observe the cancel
            kv.Value.Stop();
        }
        foreach (var kv in _handles)
        {
            if (kv.Value.WorkerTask is { } task)
            {
                try { await task.WaitAsync(TimeSpan.FromSeconds(5)); }
                catch { /* we're shutting down */ }
            }
            kv.Value.Dispose();
        }
    }
}
