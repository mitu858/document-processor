using DocumentProcessor.Api.Contracts;
using DocumentProcessor.Application.Abstractions;
using Microsoft.AspNetCore.Mvc;

namespace DocumentProcessor.Api.Controllers;

/// <summary>
/// Process control endpoints. The 5 required by the challenge spec are:
///   POST   /process/start
///   POST   /process/stop/{id}
///   GET    /process/status/{id}
///   GET    /process/list
///   GET    /process/results/{id}
/// Pause/resume are added as bonus; they exercise the same plumbing as stop.
/// </summary>
[ApiController]
[Route("process")]
[Produces("application/json")]
public sealed class ProcessController : ControllerBase
{
    private readonly IProcessManager _processManager;

    public ProcessController(IProcessManager processManager)
    {
        _processManager = processManager;
    }

    /// <summary>Start a new analysis process on a folder of .txt files.</summary>
    [HttpPost("start")]
    [ProducesResponseType(typeof(ProcessResponse), StatusCodes.Status202Accepted)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Start([FromBody] StartProcessRequest request, CancellationToken ct)
    {
        // ModelState validation triggers automatically thanks to [ApiController];
        // this belt-and-braces check keeps the response type consistent.
        if (!ModelState.IsValid) return ValidationProblem(ModelState);

        var process = await _processManager.StartNewAsync(request.FolderPath, request.BatchSize, ct);
        var dto = ProcessResponse.From(process);

        // 202 Accepted signals "we've queued this, it's not done yet" - the right
        // code for an async job endpoint that returns a reference to the work.
        return AcceptedAtAction(nameof(Status), new { processId = process.Id }, dto);
    }

    /// <summary>Stop a running (or paused) process.</summary>
    [HttpPost("stop/{processId:guid}")]
    [ProducesResponseType(typeof(ProcessResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Stop(Guid processId, CancellationToken ct)
    {
        var process = await _processManager.StopAsync(processId, ct);
        return Ok(ProcessResponse.From(process));
    }

    /// <summary>Pause a running process (bonus).</summary>
    [HttpPost("pause/{processId:guid}")]
    [ProducesResponseType(typeof(ProcessResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Pause(Guid processId, CancellationToken ct)
    {
        var process = await _processManager.PauseAsync(processId, ct);
        return Ok(ProcessResponse.From(process));
    }

    /// <summary>Resume a paused process (bonus).</summary>
    [HttpPost("resume/{processId:guid}")]
    [ProducesResponseType(typeof(ProcessResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Resume(Guid processId, CancellationToken ct)
    {
        var process = await _processManager.ResumeAsync(processId, ct);
        return Ok(ProcessResponse.From(process));
    }

    /// <summary>Get the current status (and progress/results so far) of a process.</summary>
    [HttpGet("status/{processId:guid}")]
    [ProducesResponseType(typeof(ProcessResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Status(Guid processId, CancellationToken ct)
    {
        var process = await _processManager.GetAsync(processId, ct);
        return Ok(ProcessResponse.From(process));
    }

    /// <summary>List all known processes, newest first.</summary>
    [HttpGet("list")]
    [ProducesResponseType(typeof(IEnumerable<ProcessResponse>), StatusCodes.Status200OK)]
    public async Task<IActionResult> List(CancellationToken ct)
    {
        var processes = await _processManager.ListAsync(ct);
        return Ok(processes.Select(ProcessResponse.From));
    }

    /// <summary>
    /// Get the analysis results of a completed process. Returns 409 if not yet finished -
    /// clients should poll /status to know when to call this.
    /// </summary>
    [HttpGet("results/{processId:guid}")]
    [ProducesResponseType(typeof(ProcessResultsDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Results(Guid processId, CancellationToken ct)
    {
        var process = await _processManager.GetAsync(processId, ct);

        // Results endpoint returns 409 while the process is still in-flight. This
        // prevents a client from mistaking partial progress for a final answer.
        if (!Domain.StateMachine.ProcessStateMachine.IsTerminal(process.Status))
        {
            return Conflict(new ErrorResponse(
                "process_not_finished",
                $"Process is still {process.Status}. Poll /process/status/{processId} until it is terminal."));
        }

        return Ok(ProcessResponse.From(process).Results);
    }
}
