using DocumentProcessor.Application.Abstractions;
using DocumentProcessor.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace DocumentProcessor.Infrastructure.Persistence;

/// <summary>
/// EF Core-backed IProcessRepository. Kept thin on purpose - the domain rules
/// (valid transitions, progress math) live on the Process entity itself.
/// </summary>
public sealed class ProcessRepository : IProcessRepository
{
    private readonly AppDbContext _db;

    public ProcessRepository(AppDbContext db)
    {
        _db = db;
    }

    public async Task AddAsync(Process process, CancellationToken cancellationToken = default)
    {
        await _db.Processes.AddAsync(process, cancellationToken);
        await _db.SaveChangesAsync(cancellationToken);
    }

    public async Task UpdateAsync(Process process, CancellationToken cancellationToken = default)
    {
        // Attached-entity update. EF Core's change tracking handles dirty properties;
        // for the Results JSON column we force a write via EntityEntry.State = Modified.
        var entry = _db.Entry(process);
        if (entry.State == EntityState.Detached)
        {
            _db.Processes.Update(process);
        }
        else
        {
            entry.State = EntityState.Modified;
        }
        await _db.SaveChangesAsync(cancellationToken);
    }

    public Task<Process?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
        => _db.Processes.FirstOrDefaultAsync(p => p.Id == id, cancellationToken);

    public async Task<IReadOnlyList<Process>> ListAsync(CancellationToken cancellationToken = default)
    {
        var items = await _db.Processes
            .AsNoTracking()
            .OrderByDescending(p => p.CreatedAt)
            .ToListAsync(cancellationToken);
        return items;
    }
}
