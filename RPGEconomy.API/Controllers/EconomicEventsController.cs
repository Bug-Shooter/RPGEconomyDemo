using Microsoft.AspNetCore.Mvc;
using RPGEconomy.Application.Abstractions.Services;
using RPGEconomy.Application.DTOs;

namespace RPGEconomy.API.Controllers;

[Route("api/settlements/{settlementId}/economic-events")]
[ApiController]
public class EconomicEventsController : ControllerBase
{
    private readonly IEconomicEventService _economicEventService;

    public EconomicEventsController(IEconomicEventService economicEventService)
        => _economicEventService = economicEventService;

    [HttpGet]
    public async Task<IActionResult> GetBySettlement(int settlementId)
    {
        var result = await _economicEventService.GetBySettlementIdAsync(settlementId);
        return this.ToOkOrNotFound(result);
    }

    [HttpGet("{id}")]
    public async Task<IActionResult> GetById(int settlementId, int id)
    {
        var result = await _economicEventService.GetByIdAsync(id);
        return this.ToOkOrNotFound(result);
    }

    [HttpPost]
    public async Task<IActionResult> Create(int settlementId, [FromBody] CreateEconomicEventRequest request)
    {
        var result = await _economicEventService.CreateAsync(
            settlementId,
            request.Name,
            request.IsEnabled,
            request.StartDay,
            request.EndDay,
            request.Effects);

        if (!result.IsSuccess)
            return BadRequest(result.Error);

        return CreatedAtAction(nameof(GetById), new { settlementId, id = result.Value!.Id }, result.Value);
    }

    [HttpPut("{id}")]
    public async Task<IActionResult> Update(int settlementId, int id, [FromBody] CreateEconomicEventRequest request)
    {
        var result = await _economicEventService.UpdateAsync(
            id,
            request.Name,
            request.IsEnabled,
            request.StartDay,
            request.EndDay,
            request.Effects);

        return this.ToOkOrBadRequest(result);
    }

    [HttpPost("{id}/activate")]
    public async Task<IActionResult> Activate(int settlementId, int id)
    {
        var result = await _economicEventService.ActivateAsync(id);
        return this.ToNoContentOrBadRequest(result);
    }

    [HttpPost("{id}/deactivate")]
    public async Task<IActionResult> Deactivate(int settlementId, int id)
    {
        var result = await _economicEventService.DeactivateAsync(id);
        return this.ToNoContentOrBadRequest(result);
    }
}

public record CreateEconomicEventRequest(
    string Name,
    bool IsEnabled,
    int StartDay,
    int? EndDay,
    IReadOnlyList<EconomicEffectDto> Effects);
