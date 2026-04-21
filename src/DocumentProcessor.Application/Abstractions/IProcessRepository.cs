using DocumentProcessor.Domain.Entities;

namespace DocumentProcessor.Application.Abstractions;

/// <summary>
/// Persistence contract for Process aggregates. Lives in Application (not Infrastructure)
/// so the business rules depend on an abstraction, following Dependency Inversion.
/// The Infrastructure project provides the EF Core implementation.
/// </summary>
public interface IProcessRepository
{
    /// <summary>Persist a brand-new process.</summary>
    Task AddAsync(Process process, CancellationToken cancellationToken = default);

    /// <summary>Persist updates to an existing process.</summary>
    Task UpdateAsync(Process process, CancellationToken cancellationToken = default);

    /// <summary>Fetch a process by id, or null if not found.</summary>
    Task<Process?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);

    /// <summary>
    /// List all known processes, newest first. For a production system this would paginate;
    /// the challenge spec treats it as a simple list so we return everything.
    /// </summary>
    Task<IReadOnlyList<Process>> ListAsync(CancellationToken cancellationToken = default);
}
