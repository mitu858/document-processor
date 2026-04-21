using System.Text.Json;
using DocumentProcessor.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace DocumentProcessor.Infrastructure.Persistence;

/// <summary>
/// EF Core context for the Process aggregate. Uses SQLite as the backing store because:
///   - Zero setup for the evaluator (the DB file is created automatically on startup);
///   - Survives application restarts (requirement: "persist process states");
///   - The Repository pattern lets us swap to Postgres/SQL Server without touching services.
/// </summary>
public sealed class AppDbContext : DbContext
{
    public DbSet<Process> Processes => Set<Process>();

    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        // Serialize ProcessResults as JSON in a single column. For the volumes this
        // challenge targets (tens of files, hundreds of thousands of words), JSON
        // beats a separate table on complexity without meaningful cost. A richer
        // domain model would split word-frequency rows into their own table.
        var jsonOptions = new JsonSerializerOptions { WriteIndented = false };

        modelBuilder.Entity<Process>(e =>
        {
            e.ToTable("Processes");
            e.HasKey(p => p.Id);
            e.Property(p => p.FolderPath).IsRequired().HasMaxLength(1024);
            e.Property(p => p.Status).HasConversion<int>();
            e.Property(p => p.ErrorMessage).HasMaxLength(4000);
            e.Property(p => p.CreatedAt);
            e.Property(p => p.StartedAt);
            e.Property(p => p.CompletedAt);

            e.Property(p => p.Results)
                .HasConversion(
                    v => JsonSerializer.Serialize(v, jsonOptions),
                    v => JsonSerializer.Deserialize<ProcessResults>(v, jsonOptions) ?? new ProcessResults())
                .HasColumnType("TEXT");
        });
    }
}
