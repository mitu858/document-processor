using DocumentProcessor.Domain.Entities;
using DocumentProcessor.Domain.Enums;
using DocumentProcessor.Domain.Exceptions;
using FluentAssertions;
using Xunit;

namespace DocumentProcessor.UnitTests;

public class ProcessTests
{
    [Fact]
    public void Create_initializes_process_in_pending_state()
    {
        var p = Process.Create("./data/documents", 5);

        p.Status.Should().Be(ProcessStatus.Pending);
        p.Id.Should().NotBe(Guid.Empty);
        p.BatchSize.Should().Be(5);
        p.ProcessedFiles.Should().Be(0);
        p.StartedAt.Should().BeNull();
        p.CompletedAt.Should().BeNull();
    }

    [Fact]
    public void Create_rejects_empty_folder_path()
    {
        var act = () => Process.Create("", 5);
        act.Should().Throw<ArgumentException>();
    }

    [Fact]
    public void Create_rejects_non_positive_batch_size()
    {
        var act = () => Process.Create("./data", 0);
        act.Should().Throw<ArgumentOutOfRangeException>();
    }

    [Fact]
    public void MarkRunning_sets_StartedAt_and_transitions_to_Running()
    {
        var p = Process.Create("./data", 5);
        p.MarkRunning();

        p.Status.Should().Be(ProcessStatus.Running);
        p.StartedAt.Should().NotBeNull();
    }

    [Fact]
    public void Cannot_restart_a_completed_process()
    {
        var p = Process.Create("./data", 5);
        p.MarkRunning();
        p.MarkCompleted();

        var act = () => p.MarkRunning();
        act.Should().Throw<InvalidStateTransitionException>();
    }

    [Fact]
    public void ProgressPercentage_is_zero_when_total_files_is_zero()
    {
        var p = Process.Create("./data", 5);
        p.ProgressPercentage.Should().Be(0);
    }

    [Fact]
    public void ProgressPercentage_reflects_processed_files()
    {
        var p = Process.Create("./data", 5);
        p.SetTotalFiles(10);
        p.MarkRunning();

        p.ApplyBatchResult(new ProcessResults
        {
            FilesProcessed = { "a.txt", "b.txt", "c.txt" }
        });

        p.ProcessedFiles.Should().Be(3);
        p.ProgressPercentage.Should().Be(30);
    }

    [Fact]
    public void MarkFailed_stores_error_message_and_completes_timestamp()
    {
        var p = Process.Create("./data", 5);
        p.MarkRunning();
        p.MarkFailed("disk full");

        p.Status.Should().Be(ProcessStatus.Failed);
        p.ErrorMessage.Should().Be("disk full");
        p.CompletedAt.Should().NotBeNull();
    }
}
