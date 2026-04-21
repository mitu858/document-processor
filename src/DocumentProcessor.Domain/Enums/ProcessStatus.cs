namespace DocumentProcessor.Domain.Enums;

/// <summary>
/// Lifecycle states of a document processing job, per the challenge spec.
/// </summary>
public enum ProcessStatus
{
    /// <summary>Process created but not started.</summary>
    Pending = 0,

    /// <summary>Processing in progress.</summary>
    Running = 1,

    /// <summary>Process temporarily paused; can be resumed.</summary>
    Paused = 2,

    /// <summary>Process finished successfully.</summary>
    Completed = 3,

    /// <summary>Process terminated with errors.</summary>
    Failed = 4,

    /// <summary>Process manually stopped by the user.</summary>
    Stopped = 5
}
