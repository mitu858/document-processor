using DocumentProcessor.Application.Abstractions;
using DocumentProcessor.Application.Services;
using Microsoft.Extensions.DependencyInjection;

namespace DocumentProcessor.Application;

/// <summary>
/// DI registration for the Application layer. Kept here (not in Program.cs) so
/// the composition rules live next to the code they describe.
/// </summary>
public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        // DocumentAnalyzer is stateless and thread-safe -> singleton.
        services.AddSingleton<IDocumentAnalyzer, DocumentAnalyzer>();

        // ProcessManager owns the in-memory handle registry -> singleton.
        services.AddSingleton<IProcessManager, ProcessManager>();

        return services;
    }
}
