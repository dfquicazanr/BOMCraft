using BOMCraft.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BOMCraft.Api.Controllers;

[Authorize(Policy = "Viewer")]
[Route("api/cost")]
public class CostController : ApiControllerBase
{
    private readonly ICostEngineService _costEngine;

    public CostController(ICostEngineService costEngine) => _costEngine = costEngine;

    [HttpGet("variants/{variantId:guid}")]
    public async Task<IActionResult> RetailBreakdown(
        Guid variantId,
        [FromQuery] string? currency = null,
        [FromQuery] decimal? buildQuantity = null)
    {
        var result = await _costEngine.CalculateRetailAsync(variantId, currency, buildQuantity);
        return Ok(result);
    }

    [HttpGet("variants/{variantId:guid}/configurations/{configurationId:guid}")]
    public async Task<IActionResult> Breakdown(
        Guid variantId,
        Guid configurationId,
        [FromQuery] string? currency = null,
        [FromQuery] decimal? buildQuantity = null)
    {
        var result = await _costEngine.CalculateAsync(variantId, configurationId, currency, buildQuantity);
        return Ok(result);
    }

    [HttpGet("products/{productId:guid}/matrix")]
    public async Task<IActionResult> ProductMatrix(
        Guid productId,
        [FromQuery] string? currency = null,
        [FromQuery] int minQuantity = 1,
        [FromQuery] int maxQuantity = 50)
    {
        var result = await _costEngine.ProductMatrixAsync(productId, minQuantity, maxQuantity, currency);
        return Ok(result);
    }
}
