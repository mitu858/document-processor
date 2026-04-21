using DocumentProcessor.Domain.Entities;

namespace DocumentProcessor.Application.Abstractions;

/// <summary>
/// Orchestrates the full lifecycle of a process: creation, start, pause/resume, stop,
/// and state reads. This is the single facade the API layer talks to.
/// </summary>
public interface IProcessManager
{
    /// <summary>
    /// Creates a new process in PENDING state, starts it asynchronously, and returns
    /// the fresh aggregate. The actual processing runs on a background task;
    /// this call returns as soon as the process is registered.
    /// </summary>
    Task<Process> StartNewAsync(string folderPath, int batchSize, CancellationToken cancellationToken = default);

    /// <summary>Request a stop. Returns the updated process.</summary>
    Task<Process> StopAsync(Guid processId, CancellationToken cancellationToken = default);

    /// <summary>Request a pause (RUNNING -> PAUSED). Returns the updated process.</summary>
    Task<Process> PauseAsync(Guid processId, CancellationToken cancellationToken = default);

    /// <summary>Request a resume (PAUSED -> RUNNING). Returns the updated process.</summary>
    Task<Process> ResumeAsync(Guid processId, CancellationToken cancellationToken = default);

    /// <summary>Read the current state of a single process.</summary>
    Task<Process> GetAsync(Guid processId, CancellationToken cancellationToken = default);

    /// <summary>List all processes, newest first.</summary>
    Task<IReadOnlyList<Process>> ListAsync(CancellationToken cancellationToken = default);
}
