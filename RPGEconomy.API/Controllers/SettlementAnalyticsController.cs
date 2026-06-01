using Microsoft.AspNetCore.Mvc;
using RPGEconomy.Application.Abstractions.Analytics;
using RPGEconomy.Application.Abstractions.Services;
using RPGEconomy.Application.Services;

namespace RPGEconomy.API.Controllers;

[Route("api/settlements/{settlementId}/analytics")]
[ApiController]
public class SettlementAnalyticsController : ControllerBase
{
    private readonly ISettlementAnalyticsService _analyticsService;

    public SettlementAnalyticsController(ISettlementAnalyticsService analyticsService)
        => _analyticsService = analyticsService;

    [HttpGet]
    public async Task<IActionResult> AnalyzeSettlement(int settlementId)
    {
        var result = await _analyticsService.AnalyzeSettlementAsync(settlementId, HttpContext.RequestAborted);
        if (result.IsSuccess)
            return Ok(result.Value);

        var error = result.Error ?? "Analytics request failed";
        if (error.StartsWith(SettlementAnalyticsService.NotFoundPrefix, StringComparison.Ordinal))
            return NotFound(error[SettlementAnalyticsService.NotFoundPrefix.Length..]);

        if (error.StartsWith(AnalyticsErrorPrefixes.ServiceUnavailable, StringComparison.Ordinal))
            return StatusCode(StatusCodes.Status503ServiceUnavailable, error[AnalyticsErrorPrefixes.ServiceUnavailable.Length..]);

        return BadRequest(error);
    }
}
