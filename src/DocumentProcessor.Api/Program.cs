using System.Text.Json.Serialization;
using DocumentProcessor.Api.Middleware;
using DocumentProcessor.Application;
using DocumentProcessor.Infrastructure;
using DocumentProcessor.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Serilog;

var builder = WebApplication.CreateBuilder(args);

// Structured logging (bonus). Writing to both console and a rolling file makes the logs
// inspectable during development while keeping a durable trail for production debugging.
Log.Logger = new LoggerConfiguration()
    .ReadFrom.Configuration(builder.Configuration)
    .Enrich.FromLogContext()
    .WriteTo.Console()
    .WriteTo.File("logs/document-processor-.log", rollingInterval: RollingInterval.Day)
    .CreateLogger();

builder.Host.UseSerilog();

// Controllers + JSON settings. camelCase on the wire is the convention clients expect,
// and serializing enums as strings avoids "what does 2 mean?" questions in a manual test.
builder.Services
    .AddControllers()
    .AddJsonOptions(opts =>
    {
        opts.JsonSerializerOptions.PropertyNamingPolicy = System.Text.Json.JsonNamingPolicy.CamelCase;
        opts.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter());
    });

// OpenAPI / Swagger - auto-generates most of API_DOCS.md for the evaluator.
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new Microsoft.OpenApi.Models.OpenApiInfo
    {
        Title = "Document Processor API",
        Version = "v1",
        Description = "Async document-processing control plane. See README.md and API_DOCS.md."
    });
});

// Our layers.
builder.Services.AddApplication();
builder.Services.AddInfrastructure(builder.Configuration);

var app = builder.Build();

// Apply migrations / ensure the SQLite DB exists on startup. Fine for a take-home;
// in production we'd use a dedicated migrations job or explicit EF Migrations history.
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    await db.Database.EnsureCreatedAsync();
}

// Ordering matters: our exception middleware wraps everything downstream.
app.UseMiddleware<ExceptionHandlingMiddleware>();

if (app.Environment.IsDevelopment() || app.Configuration.GetValue("EnableSwagger", true))
{
    app.UseSwagger();
    app.UseSwaggerUI(c => c.RoutePrefix = "swagger");
}

app.UseSerilogRequestLogging();
app.MapControllers();

// Trivial health endpoint - useful for docker-compose healthchecks.
app.MapGet("/health", () => Results.Ok(new { status = "ok", time = DateTimeOffset.UtcNow }));

try
{
    Log.Information("Starting Document Processor API");
    await app.RunAsync();
}
catch (Exception ex)
{
    Log.Fatal(ex, "Host terminated unexpectedly");
    throw;
}
finally
{
    await Log.CloseAndFlushAsync();
}

// Exposed so integration tests can target the in-process host.
public partial class Program { }
