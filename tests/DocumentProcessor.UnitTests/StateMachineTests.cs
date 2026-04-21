using DocumentProcessor.Domain.Enums;
using DocumentProcessor.Domain.Exceptions;
using DocumentProcessor.Domain.StateMachine;
using FluentAssertions;
using Xunit;

namespace DocumentProcessor.UnitTests;

/// <summary>
/// Tests for the pure state machine. These guard the single most important invariant
/// of the system: that processes only move between states in ways we've explicitly allowed.
/// </summary>
public class StateMachineTests
{
    [Theory]
    [InlineData(ProcessStatus.Pending, ProcessStatus.Running)]
    [InlineData(ProcessStatus.Pending, ProcessStatus.Stopped)]
    [InlineData(ProcessStatus.Pending, ProcessStatus.Failed)]
    [InlineData(ProcessStatus.Running, ProcessStatus.Paused)]
    [InlineData(ProcessStatus.Running, ProcessStatus.Completed)]
    [InlineData(ProcessStatus.Running, ProcessStatus.Failed)]
    [InlineData(ProcessStatus.Running, ProcessStatus.Stopped)]
    [InlineData(ProcessStatus.Paused, ProcessStatus.Running)]
    [InlineData(ProcessStatus.Paused, ProcessStatus.Stopped)]
    [InlineData(ProcessStatus.Paused, ProcessStatus.Failed)]
    public void CanTransition_returns_true_for_allowed_transitions(ProcessStatus from, ProcessStatus to)
    {
        ProcessStateMachine.CanTransition(from, to).Should().BeTrue();
    }

    [Theory]
    [InlineData(ProcessStatus.Pending, ProcessStatus.Completed)]
    [InlineData(ProcessStatus.Pending, ProcessStatus.Paused)]
    [InlineData(ProcessStatus.Completed, ProcessStatus.Running)]
    [InlineData(ProcessStatus.Failed, ProcessStatus.Running)]
    [InlineData(ProcessStatus.Stopped, ProcessStatus.Running)]
    [InlineData(ProcessStatus.Running, ProcessStatus.Pending)]
    public void CanTransition_returns_false_for_disallowed_transitions(ProcessStatus from, ProcessStatus to)
    {
        ProcessStateMachine.CanTransition(from, to).Should().BeFalse();
    }

    [Theory]
    [InlineData(ProcessStatus.Completed)]
    [InlineData(ProcessStatus.Failed)]
    [InlineData(ProcessStatus.Stopped)]
    public void IsTerminal_is_true_for_terminal_states(ProcessStatus status)
    {
        ProcessStateMachine.IsTerminal(status).Should().BeTrue();
    }

    [Theory]
    [InlineData(ProcessStatus.Pending)]
    [InlineData(ProcessStatus.Running)]
    [InlineData(ProcessStatus.Paused)]
    public void IsTerminal_is_false_for_non_terminal_states(ProcessStatus status)
    {
        ProcessStateMachine.IsTerminal(status).Should().BeFalse();
    }

    [Fact]
    public void EnsureTransition_throws_for_invalid_moves()
    {
        var act = () => ProcessStateMachine.EnsureTransition(ProcessStatus.Completed, ProcessStatus.Running);
        act.Should().Throw<InvalidStateTransitionException>()
            .Which.From.Should().Be(ProcessStatus.Completed);
    }

    [Fact]
    public void EnsureTransition_is_silent_for_valid_moves()
    {
        var act = () => ProcessStateMachine.EnsureTransition(ProcessStatus.Running, ProcessStatus.Paused);
        act.Should().NotThrow();
    }
}
