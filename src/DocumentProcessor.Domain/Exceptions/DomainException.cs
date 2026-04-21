namespace DocumentProcessor.Domain.Exceptions;

/// <summary>
/// Base class for all domain-specific exceptions. Catching this in the API middleware
/// lets us translate domain failures into consistent HTTP responses.
/// </summary>
public abstract class DomainException : Exception
{
    protected DomainException(string message) : base(message) { }
    protected DomainException(string message, Exception inner) : base(message, inner) { }
}
