using Microsoft.AspNetCore.Mvc;
using RPGEconomy.Application.Abstractions.Services;

namespace RPGEconomy.API.Controllers;

[Route("api/settlements/{settlementId}/market")]
[ApiController]
public class MarketsController : ControllerBase
{
    private readonly IMarketService _marketService;

    public MarketsController(IMarketService marketService)
        => _marketService = marketService;

    // GET: api/settlements/{settlementId}/market/prices
    [HttpGet("prices")]
    public async Task<IActionResult> GetPrices(int settlementId)
    {
        var result = await _marketService.GetPricesAsync(settlementId);
        return this.ToOkOrNotFound(result);
    }

    // GET: api/settlements/{settlementId}/market/products/{productTypeId}
    [HttpGet("products/{productTypeId}")]
    public async Task<IActionResult> GetProduct(int settlementId, int productTypeId)
    {
        var result = await _marketService.GetProductAsync(settlementId, productTypeId);
        return this.ToOkOrDetectedFailure(result);
    }

    // POST: api/settlements/{settlementId}/market/products
    [HttpPost("products")]
    public async Task<IActionResult> RegisterProduct(int settlementId, [FromBody] RegisterProductRequest request)
    {
        var result = await _marketService.RegisterProductAsync(
            settlementId,
            request.ProductTypeId,
            request.InitialPrice);

        return this.ToOkOrDetectedFailure(result);
    }

    // PUT: api/settlements/{settlementId}/market/products/{productTypeId}
    [HttpPut("products/{productTypeId}")]
    public async Task<IActionResult> UpdateProductState(
        int settlementId,
        int productTypeId,
        [FromBody] UpdateMarketProductRequest request)
    {
        var result = await _marketService.UpdateProductStateAsync(
            settlementId,
            productTypeId,
            request.Supply,
            request.Demand);

        return this.ToOkOrDetectedFailure(result);
    }
}

public record RegisterProductRequest(int ProductTypeId, decimal InitialPrice);
public record UpdateMarketProductRequest(decimal Supply, decimal Demand);
