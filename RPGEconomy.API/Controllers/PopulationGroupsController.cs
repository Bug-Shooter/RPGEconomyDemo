using Microsoft.AspNetCore.Mvc;
using RPGEconomy.Application.Abstractions.Services;
using RPGEconomy.Application.DTOs;

namespace RPGEconomy.API.Controllers;

[Route("api/settlements/{settlementId}/population-groups")]
[ApiController]
public class PopulationGroupsController : ControllerBase
{
    private readonly IPopulationGroupService _populationGroupService;

    public PopulationGroupsController(IPopulationGroupService populationGroupService)
        => _populationGroupService = populationGroupService;

    [HttpGet]
    public async Task<IActionResult> GetBySettlement(int settlementId)
    {
        var result = await _populationGroupService.GetBySettlementIdAsync(settlementId);
        return this.ToOkOrNotFound(result);
    }

    [HttpGet("{id}")]
    public async Task<IActionResult> GetById(int settlementId, int id)
    {
        var result = await _populationGroupService.GetByIdAsync(id);
        return this.ToOkOrNotFound(result);
    }

    [HttpPost]
    public async Task<IActionResult> Create(int settlementId, [FromBody] CreatePopulationGroupRequest request)
    {
        var result = await _populationGroupService.CreateAsync(
            settlementId,
            request.Name,
            request.PopulationSize,
            request.ReserveCoverageTicks,
            request.ConsumptionProfile);

        if (!result.IsSuccess)
            return BadRequest(result.Error);

        return CreatedAtAction(
            nameof(GetById),
            new { settlementId, id = result.Value!.Id },
            result.Value);
    }

    [HttpPut("{id}")]
    public async Task<IActionResult> Update(int settlementId, int id, [FromBody] CreatePopulationGroupRequest request)
    {
        var result = await _populationGroupService.UpdateAsync(
            id,
            request.Name,
            request.PopulationSize,
            request.ReserveCoverageTicks,
            request.ConsumptionProfile);

        return this.ToOkOrBadRequest(result);
    }

    [HttpDelete("{id}")]
    public async Task<IActionResult> Delete(int settlementId, int id)
    {
        var result = await _populationGroupService.DeleteAsync(id);
        return this.ToNoContentOrNotFound(result);
    }
}

public record CreatePopulationGroupRequest(
    string Name,
    int PopulationSize,
    decimal ReserveCoverageTicks,
    IReadOnlyList<ConsumptionProfileItemDto> ConsumptionProfile);
