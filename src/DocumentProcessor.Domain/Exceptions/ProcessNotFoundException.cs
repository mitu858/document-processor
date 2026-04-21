namespace DocumentProcessor.Domain.Exceptions;

/// <summary>
/// Raised when a referenced process id does not exist. The API translates this to HTTP 404.
/// </summary>
public sealed class ProcessNotFoundException : DomainException
{
    public Guid ProcessId { get; }

    public ProcessNotFoundException(Guid processId)
        : base($"Process {processId} was not found.")
    {
        ProcessId = processId;
    }
}
