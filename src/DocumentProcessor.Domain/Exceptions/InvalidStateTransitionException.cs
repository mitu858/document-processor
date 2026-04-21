using DocumentProcessor.Domain.Enums;

namespace DocumentProcessor.Domain.Exceptions;

/// <summary>
/// Raised when code tries to move a process between incompatible states
/// (for example, restarting a COMPLETED process). The API translates this to HTTP 409.
/// </summary>
public sealed class InvalidStateTransitionException : DomainException
{
    public ProcessStatus From { get; }
    public ProcessStatus To { get; }

    public InvalidStateTransitionException(ProcessStatus from, ProcessStatus to)
        : base($"Invalid state transition: {from} -> {to}.")
    {
        From = from;
        To = to;
    }
}
