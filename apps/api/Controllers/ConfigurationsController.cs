using BOMCraft.Api.Data;
using BOMCraft.Api.DTOs;
using BOMCraft.Api.Models;
using BOMCraft.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace BOMCraft.Api.Controllers;

[Authorize(Policy = "Viewer")]
[Route("api/configurations")]
public class ConfigurationsController : ApiControllerBase
{
    private readonly AppDbContext _db;
    private readonly ICostEngineService _costEngine;

    public ConfigurationsController(AppDbContext db, ICostEngineService costEngine)
    {
        _db = db;
        _costEngine = costEngine;
    }

    [HttpGet]
    public async Task<ActionResult<List<ProductionConfigurationDto>>> List([FromQuery] Guid? productId, [FromQuery] Guid? variantId)
    {
        var query = _db.ProductionConfigurations.AsQueryable();
        if (productId.HasValue) query = query.Where(c => c.ProductId == productId);
        if (variantId.HasValue) query = query.Where(c => c.VariantId == variantId);

        var items = await query
            .OrderBy(c => c.SortOrder)
            .ThenBy(c => c.Name)
            .Select(c => new ProductionConfigurationDto(c.Id, c.ProductId, c.VariantId, c.Name, c.Description, c.BuildQuantity, c.SortOrder, c.Lines.Count))
            .ToListAsync();
        return Ok(items);
    }

    [HttpPost]
    [Authorize(Policy = "Manager")]
    public async Task<ActionResult<ProductionConfigurationDto>> Create(CreateConfigurationRequest request)
    {
        var maxSort = await _db.ProductionConfigurations
            .Where(c => c.VariantId == request.VariantId && c.ProductId == request.ProductId)
            .Select(c => (int?)c.SortOrder)
            .MaxAsync() ?? -1;

        var config = new ProductionConfiguration
        {
            WorkspaceId = RequireWorkspaceId(),
            ProductId = request.ProductId,
            VariantId = request.VariantId,
            Name = request.Name,
            Description = request.Description,
            BuildQuantity = request.BuildQuantity > 0 ? request.BuildQuantity : 1,
            SortOrder = maxSort + 1
        };
        _db.ProductionConfigurations.Add(config);
        await _db.SaveChangesAsync();
        return CreatedAtAction(nameof(List), new { },
            new ProductionConfigurationDto(config.Id, config.ProductId, config.VariantId, config.Name, config.Description, config.BuildQuantity, config.SortOrder, 0));
    }

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<ProductionConfigurationDto>> Get(Guid id)
    {
        var c = await _db.ProductionConfigurations.Include(x => x.Lines).FirstOrDefaultAsync(x => x.Id == id);
        return c is null
            ? NotFound()
            : Ok(new ProductionConfigurationDto(c.Id, c.ProductId, c.VariantId, c.Name, c.Description, c.BuildQuantity, c.SortOrder, c.Lines.Count));
    }

    [HttpPut("{id:guid}")]
    [Authorize(Policy = "Manager")]
    public async Task<ActionResult<ProductionConfigurationDto>> Update(Guid id, UpdateConfigurationRequest request)
    {
        var c = await _db.ProductionConfigurations.Include(x => x.Lines).FirstOrDefaultAsync(x => x.Id == id);
        if (c is null) return NotFound();
        c.Name = request.Name;
        c.Description = request.Description;
        c.BuildQuantity = request.BuildQuantity > 0 ? request.BuildQuantity : 1;
        await _db.SaveChangesAsync();
        return Ok(new ProductionConfigurationDto(c.Id, c.ProductId, c.VariantId, c.Name, c.Description, c.BuildQuantity, c.SortOrder, c.Lines.Count));
    }

    [HttpPost("{id:guid}/move")]
    [Authorize(Policy = "Manager")]
    public async Task<IActionResult> Move(Guid id, [FromQuery] string direction)
    {
        var config = await _db.ProductionConfigurations.FindAsync(id);
        if (config is null) return NotFound();

        var siblings = await _db.ProductionConfigurations
            .Where(c => c.VariantId == config.VariantId && c.ProductId == config.ProductId)
            .OrderBy(c => c.SortOrder)
            .ThenBy(c => c.Name)
            .ToListAsync();

        var index = siblings.FindIndex(c => c.Id == id);
        if (index < 0) return NotFound();

        ProductionConfiguration? swapWith = direction.ToLowerInvariant() switch
        {
            "up" when index > 0 => siblings[index - 1],
            "down" when index < siblings.Count - 1 => siblings[index + 1],
            _ => null
        };

        if (swapWith is null) return NoContent();

        (config.SortOrder, swapWith.SortOrder) = (swapWith.SortOrder, config.SortOrder);
        await _db.SaveChangesAsync();
        return NoContent();
    }

    [HttpGet("{id:guid}/lines")]
    public async Task<ActionResult<List<ConfigurationLineDto>>> Lines(Guid id)
    {
        var lines = await _db.ConfigurationLines
            .Where(l => l.ConfigurationId == id)
            .Select(l => new ConfigurationLineDto(l.Id, l.BomNodeId, l.Include, l.QuantityOverride))
            .ToListAsync();
        return Ok(lines);
    }

    [HttpPut("{id:guid}/lines")]
    [Authorize(Policy = "Manager")]
    public async Task<ActionResult<ConfigurationLineDto>> UpsertLine(Guid id, UpsertConfigurationLineRequest request)
    {
        var existing = await _db.ConfigurationLines
            .FirstOrDefaultAsync(l => l.ConfigurationId == id && l.BomNodeId == request.BomNodeId);

        if (existing is null)
        {
            existing = new ConfigurationLine
            {
                ConfigurationId = id,
                BomNodeId = request.BomNodeId,
                Include = request.Include,
                QuantityOverride = request.QuantityOverride
            };
            _db.ConfigurationLines.Add(existing);
        }
        else
        {
            existing.Include = request.Include;
            existing.QuantityOverride = request.QuantityOverride;
        }

        await _db.SaveChangesAsync();
        return Ok(new ConfigurationLineDto(existing.Id, existing.BomNodeId, existing.Include,
            existing.QuantityOverride));
    }

    [HttpDelete("lines/{lineId:guid}")]
    [Authorize(Policy = "Manager")]
    public async Task<IActionResult> DeleteLine(Guid lineId)
    {
        var line = await _db.ConfigurationLines.FindAsync(lineId);
        if (line is null) return NotFound();
        _db.ConfigurationLines.Remove(line);
        await _db.SaveChangesAsync();
        return NoContent();
    }

    [HttpPost("compare")]
    public async Task<ActionResult<CompareResultDto>> Compare(CompareConfigurationsRequest request)
    {
        var result = await _costEngine.CompareAsync(request.VariantId, request.ConfigurationIds, request.TargetCurrency);
        return Ok(result);
    }

    [HttpDelete("{id:guid}")]
    [Authorize(Policy = "Manager")]
    public async Task<IActionResult> Delete(Guid id)
    {
        var config = await _db.ProductionConfigurations.FindAsync(id);
        if (config is null) return NotFound();
        _db.ProductionConfigurations.Remove(config);
        await _db.SaveChangesAsync();
        return NoContent();
    }
}
