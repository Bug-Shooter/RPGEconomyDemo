using Microsoft.AspNetCore.Mvc;
using RPGEconomy.Application.Abstractions.Services;
using RPGEconomy.Application.DTOs;
using RPGEconomy.Application.Services;

namespace RPGEconomy.API.Controllers;

[Route("api/worlds/{worldId}/simulation")]
[ApiController]
public class SimulationController : ControllerBase
{
    private const string IdempotencyKeyHeader = "Idempotency-Key";

    private readonly ISimulationService _simulationService;

    public SimulationController(ISimulationService simulationService)
        => _simulationService = simulationService;

    [HttpPost("advance")]
    public async Task<IActionResult> Advance(int worldId, [FromBody] AdvanceTimeRequest request)
    {
        if (!Request.Headers.TryGetValue(IdempotencyKeyHeader, out var idempotencyKey) ||
            string.IsNullOrWhiteSpace(idempotencyKey))
        {
            return BadRequest("Idempotency-Key header is required");
        }

        var result = await _simulationService.AdvanceAsync(
            new RunSimulationCommand(worldId, request.Days),
            idempotencyKey.ToString(),
            HttpContext.RequestAborted);

        if (!result.IsSuccess)
            return ToFailureResponse(result.Error);

        return AcceptedAtAction(
            nameof(GetJob),
            new { worldId, jobId = result.Value!.Id },
            result.Value);
    }

    [HttpGet("jobs/{jobId:int}")]
    public async Task<IActionResult> GetJob(int worldId, int jobId)
    {
        var result = await _simulationService.GetJobAsync(worldId, jobId, HttpContext.RequestAborted);
        return result.IsSuccess ? Ok(result.Value) : ToFailureResponse(result.Error);
    }

    [HttpGet("jobs")]
    public async Task<IActionResult> GetJobs(int worldId)
    {
        var result = await _simulationService.GetJobsAsync(worldId, HttpContext.RequestAborted);
        return result.IsSuccess ? Ok(result.Value) : ToFailureResponse(result.Error);
    }

    [HttpPost("jobs/{jobId:int}/cancel")]
    public async Task<IActionResult> Cancel(int worldId, int jobId, [FromQuery] bool force = false)
    {
        var result = await _simulationService.CancelAsync(worldId, jobId, force, HttpContext.RequestAborted);
        return result.IsSuccess ? Ok(result.Value) : ToFailureResponse(result.Error);
    }

    private IActionResult ToFailureResponse(string? error)
    {
        error ??= "Simulation request failed";

        if (error.StartsWith(SimulationService.ActiveJobConflictPrefix, StringComparison.Ordinal))
        {
            var activeJobId = int.Parse(error[SimulationService.ActiveJobConflictPrefix.Length..]);
            return Conflict(new ActiveSimulationJobConflict(activeJobId));
        }

        if (error.StartsWith(SimulationService.IdempotencyConflictPrefix, StringComparison.Ordinal))
            return Conflict(error[SimulationService.IdempotencyConflictPrefix.Length..]);

        if (error.StartsWith(SimulationService.NotFoundPrefix, StringComparison.Ordinal))
            return NotFound(error[SimulationService.NotFoundPrefix.Length..]);

        return BadRequest(error);
    }
}

public record AdvanceTimeRequest(int Days);

public record ActiveSimulationJobConflict(int ActiveJobId);
