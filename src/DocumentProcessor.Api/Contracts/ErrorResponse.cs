namespace DocumentProcessor.Api.Contracts;

/// <summary>
/// Standard error envelope returned for all non-2xx responses. Centralising this
/// shape makes clients predictable ("I always get {code, message, details?}").
/// </summary>
public sealed class ErrorResponse
{
    public string Code { get; set; } = string.Empty;
    public string Message { get; set; } = string.Empty;
    public object? Details { get; set; }

    public ErrorResponse() { }

    public ErrorResponse(string code, string message, object? details = null)
    {
        Code = code;
        Message = message;
        Details = details;
    }
}
