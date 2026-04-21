using System.Text.Json;
using DocumentProcessor.Api.Contracts;
using DocumentProcessor.Domain.Exceptions;

namespace DocumentProcessor.Api.Middleware;

/// <summary>
/// Catches exceptions thrown by downstream handlers and translates them into
/// consistent JSON error responses with the right HTTP status code. Keeps
/// controllers free of error-mapping boilerplate.
/// </summary>
public sealed class ExceptionHandlingMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<ExceptionHandlingMiddleware> _logger;

    public ExceptionHandlingMiddleware(RequestDelegate next, ILogger<ExceptionHandlingMiddleware> logger)
    {
        _next = next;
        _logger = logger;
    }

    public async Task Invoke(HttpContext context)
    {
        try
        {
            await _next(context);
        }
        catch (ProcessNotFoundException ex)
        {
            _logger.LogInformation("Process not found: {ProcessId}", ex.ProcessId);
            await WriteErrorAsync(context, StatusCodes.Status404NotFound,
                new ErrorResponse("process_not_found", ex.Message));
        }
        catch (InvalidStateTransitionException ex)
        {
            _logger.LogWarning("Invalid transition {From} -> {To}", ex.From, ex.To);
            await WriteErrorAsync(context, StatusCodes.Status409Conflict,
                new ErrorResponse("invalid_state_transition", ex.Message,
                    new { from = ex.From.ToString(), to = ex.To.ToString() }));
        }
        catch (DirectoryNotFoundException ex)
        {
            _logger.LogWarning("Target folder missing: {Message}", ex.Message);
            await WriteErrorAsync(context, StatusCodes.Status400BadRequest,
                new ErrorResponse("folder_not_found", ex.Message));
        }
        catch (ArgumentException ex)
        {
            _logger.LogWarning("Argument error: {Message}", ex.Message);
            await WriteErrorAsync(context, StatusCodes.Status400BadRequest,
                new ErrorResponse("invalid_argument", ex.Message));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Unhandled exception");
            await WriteErrorAsync(context, StatusCodes.Status500InternalServerError,
                new ErrorResponse("internal_error", "An unexpected error occurred."));
        }
    }

    private static async Task WriteErrorAsync(HttpContext context, int statusCode, ErrorResponse body)
    {
        // If the response has already started streaming, we can't change the status
        // or body - best effort only, log and continue.
        if (context.Response.HasStarted) return;

        context.Response.Clear();
        context.Response.StatusCode = statusCode;
        context.Response.ContentType = "application/json";
        await context.Response.WriteAsync(JsonSerializer.Serialize(body, new JsonSerializerOptions
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase
        }));
    }
}
