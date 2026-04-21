using DocumentProcessor.Domain.Enums;
using DocumentProcessor.Domain.Exceptions;

namespace DocumentProcessor.Domain.StateMachine;

/// <summary>
/// Pure state machine for process lifecycle. No side effects, no I/O, fully unit-testable.
/// Encapsulating transitions here (instead of scattering `if (status == ...)` checks across
/// services) is the simplest way to avoid inconsistent state logic and race conditions.
/// </summary>
public static class ProcessStateMachine
{
    // Lookup of allowed "from -> set of allowed to" transitions.
    // Any pair not in this map is rejected by CanTransition / EnsureTransition.
    private static readonly IReadOnlyDictionary<ProcessStatus, IReadOnlySet<ProcessStatus>> Allowed =
        new Dictionary<ProcessStatus, IReadOnlySet<ProcessStatus>>
        {
            [ProcessStatus.Pending]   = new HashSet<ProcessStatus> { ProcessStatus.Running, ProcessStatus.Stopped, ProcessStatus.Failed },
            [ProcessStatus.Running]   = new HashSet<ProcessStatus> { ProcessStatus.Paused, ProcessStatus.Completed, ProcessStatus.Failed, ProcessStatus.Stopped },
            [ProcessStatus.Paused]    = new HashSet<ProcessStatus> { ProcessStatus.Running, ProcessStatus.Stopped, ProcessStatus.Failed },
            // Terminal states - no transitions out
            [ProcessStatus.Completed] = new HashSet<ProcessStatus>(),
            [ProcessStatus.Failed]    = new HashSet<ProcessStatus>(),
            [ProcessStatus.Stopped]   = new HashSet<ProcessStatus>()
        };

    /// <summary>
    /// Returns true if transitioning from <paramref name="from"/> to <paramref name="to"/>
    /// is allowed by the lifecycle rules.
    /// </summary>
    public static bool CanTransition(ProcessStatus from, ProcessStatus to)
        => Allowed.TryGetValue(from, out var toSet) && toSet.Contains(to);

    /// <summary>
    /// Validates a transition and throws a domain exception if it's not allowed.
    /// Call this before mutating a Process.Status to guarantee the invariant.
    /// </summary>
    public static void EnsureTransition(ProcessStatus from, ProcessStatus to)
    {
        if (!CanTransition(from, to))
            throw new InvalidStateTransitionException(from, to);
    }

    /// <summary>
    /// True when a process can no longer change state (COMPLETED / FAILED / STOPPED).
    /// </summary>
    public static bool IsTerminal(ProcessStatus status)
        => Allowed.TryGetValue(status, out var toSet) && toSet.Count == 0;
}
