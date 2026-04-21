using DocumentProcessor.Application.Abstractions;
using DocumentProcessor.Infrastructure.Files;
using DocumentProcessor.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace DocumentProcessor.Infrastructure;

/// <summary>
/// DI registration for the Infrastructure layer (EF Core context, repository, file loader).
/// </summary>
public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("DocumentProcessor")
            ?? "Data Source=document-processor.db";

        services.AddDbContext<AppDbContext>(options =>
            options.UseSqlite(connectionString));

        services.AddScoped<IProcessRepository, ProcessRepository>();
        services.AddSingleton<IFileLoader, LocalFileLoader>();

        return services;
    }
}
