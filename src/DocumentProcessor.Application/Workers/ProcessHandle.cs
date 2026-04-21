namespace DocumentProcessor.Application.Workers;

/// <summary>
/// In-memory handle to a running worker. Holds the Task we spawned, a CancellationTokenSource
/// to signal stop, and a pause gate to suspend/resume the batch loop.
///
/// A ManualResetEventSlim is used (over plain async primitives) because:
///  1. It natively supports Wait(CancellationToken), so the pause wait cancels cleanly on stop;
///  2. The worker runs on a ThreadPool thread via Task.Run - a brief synchronous wait there
///     is acceptable and dramatically simpler than hand-rolling a fully-async mres.
/// </summary>
public sealed class ProcessHandle : IDisposable
{
    public Guid ProcessId { get; }
    public CancellationTokenSource Cts { get; } = new();
    public ManualResetEventSlim PauseGate { get; } = new(initialState: true);
    public Task? WorkerTask { get; set; }

    public ProcessHandle(Guid processId)
    {
        ProcessId = processId;
    }

    /// <summary>Block (or async-wait) if paused; returns immediately if running.</summary>
    public void WaitIfPaused(CancellationToken ct) => PauseGate.Wait(ct);

    /// <summary>Pause the worker loop (it will wait on the gate between batches).</summary>
    public void Pause() => PauseGate.Reset();

    /// <summary>Resume a paused worker.</summary>
    public void Resume() => PauseGate.Set();

    /// <summary>Signal cancellation - the worker will observe this between batches.</summary>
    public void Stop() => Cts.Cancel();

    public void Dispose()
    {
        Cts.Dispose();
        PauseGate.Dispose();
    }
}
