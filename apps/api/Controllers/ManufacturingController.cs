using BOMCraft.Api.Data;
using BOMCraft.Api.DTOs;
using BOMCraft.Api.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace BOMCraft.Api.Controllers;

[Authorize(Policy = "Viewer")]
[Route("api/manufacturing")]
public class ManufacturingController : ApiControllerBase
{
    private readonly AppDbContext _db;

    public ManufacturingController(AppDbContext db) => _db = db;

    [HttpGet("machines")]
    public async Task<ActionResult<List<MachineProfileDto>>> Machines()
    {
        var items = await _db.MachineProfiles
            .Select(m => new MachineProfileDto(m.Id, m.Name, m.PowerWatts, m.CostPerHour, m.Notes))
            .ToListAsync();
        return Ok(items);
    }

    [HttpPost("machines")]
    [Authorize(Policy = "Manager")]
    public async Task<ActionResult<MachineProfileDto>> CreateMachine(CreateMachineProfileRequest request)
    {
        var m = new MachineProfile
        {
            WorkspaceId = RequireWorkspaceId(),
            Name = request.Name,
            PowerWatts = request.PowerWatts,
            CostPerHour = request.CostPerHour,
            Notes = request.Notes
        };
        _db.MachineProfiles.Add(m);
        await _db.SaveChangesAsync();
        return Ok(new MachineProfileDto(m.Id, m.Name, m.PowerWatts, m.CostPerHour, m.Notes));
    }

    [HttpPut("machines/{id:guid}")]
    [Authorize(Policy = "Manager")]
    public async Task<ActionResult<MachineProfileDto>> UpdateMachine(Guid id, UpdateMachineProfileRequest request)
    {
        var m = await _db.MachineProfiles.FindAsync(id);
        if (m is null) return NotFound();
        m.Name = request.Name;
        m.PowerWatts = request.PowerWatts;
        m.CostPerHour = request.CostPerHour;
        m.Notes = request.Notes;
        await _db.SaveChangesAsync();
        return Ok(new MachineProfileDto(m.Id, m.Name, m.PowerWatts, m.CostPerHour, m.Notes));
    }

    [HttpDelete("machines/{id:guid}")]
    [Authorize(Policy = "Manager")]
    public async Task<IActionResult> DeleteMachine(Guid id)
    {
        var m = await _db.MachineProfiles.FindAsync(id);
        if (m is null) return NotFound();
        _db.MachineProfiles.Remove(m);
        await _db.SaveChangesAsync();
        return NoContent();
    }

    [HttpPut("bom-nodes/{bomNodeId:guid}/material")]
    [Authorize(Policy = "Editor")]
    public async Task<ActionResult<MaterialUsageDto>> UpsertMaterial(Guid bomNodeId, UpsertMaterialUsageRequest request)
    {
        MaterialCostPolicy? overridePolicy = null;
        if (!string.IsNullOrWhiteSpace(request.CostPolicyOverride))
        {
            if (!Enum.TryParse<MaterialCostPolicy>(request.CostPolicyOverride, true, out var parsedPolicy))
            {
                return BadRequest();
            }
            overridePolicy = parsedPolicy;
        }

        var existing = await _db.MaterialUsages.FirstOrDefaultAsync(m => m.BomNodeId == bomNodeId);
        if (existing is null)
        {
            existing = new MaterialUsage
            {
                BomNodeId = bomNodeId,
                Amount = request.Amount,
                Unit = request.Unit,
                CostPolicyOverride = overridePolicy
            };
            _db.MaterialUsages.Add(existing);
        }
        else
        {
            existing.Amount = request.Amount;
            existing.Unit = request.Unit;
            existing.CostPolicyOverride = overridePolicy;
        }
        await _db.SaveChangesAsync();
        return Ok(new MaterialUsageDto(existing.Id, bomNodeId, existing.Amount, existing.Unit, existing.CostPolicyOverride?.ToString()));
    }

    [HttpPut("bom-nodes/{bomNodeId:guid}/print")]
    [Authorize(Policy = "Editor")]
    public async Task<ActionResult<PrintJobCostDto>> UpsertPrint(Guid bomNodeId, UpsertPrintJobRequest request)
    {
        var machine = await _db.MachineProfiles.FindAsync(request.MachineProfileId);
        if (machine is null) return BadRequest();

        var existing = await _db.PrintJobCosts.Include(p => p.MachineProfile)
            .FirstOrDefaultAsync(p => p.BomNodeId == bomNodeId);
        if (existing is null)
        {
            existing = new PrintJobCost
            {
                BomNodeId = bomNodeId,
                MachineProfileId = request.MachineProfileId,
                DurationMinutes = request.DurationMinutes
            };
            _db.PrintJobCosts.Add(existing);
        }
        else
        {
            existing.MachineProfileId = request.MachineProfileId;
            existing.DurationMinutes = request.DurationMinutes;
        }
        await _db.SaveChangesAsync();
        return Ok(new PrintJobCostDto(existing.Id, existing.BomNodeId, existing.MachineProfileId,
            machine.Name, existing.DurationMinutes));
    }

    [HttpGet("variants/{variantId:guid}/labor")]
    public async Task<ActionResult<List<LaborStepDto>>> Labor(Guid variantId)
    {
        var steps = await _db.LaborSteps
            .Where(l => l.ProductVariantId == variantId)
            .OrderBy(l => l.SortOrder)
            .Select(l => new LaborStepDto(l.Id, l.Name, l.Minutes, l.HourlyRateOverride, l.SortOrder))
            .ToListAsync();
        return Ok(steps);
    }

    [HttpPost("variants/{variantId:guid}/labor")]
    [Authorize(Policy = "Editor")]
    public async Task<ActionResult<LaborStepDto>> AddLabor(Guid variantId, UpsertLaborStepRequest request)
    {
        var step = new LaborStep
        {
            ProductVariantId = variantId,
            Name = request.Name,
            Minutes = request.Minutes,
            HourlyRateOverride = request.HourlyRateOverride,
            SortOrder = request.SortOrder
        };
        _db.LaborSteps.Add(step);
        await _db.SaveChangesAsync();
        return Ok(new LaborStepDto(step.Id, step.Name, step.Minutes, step.HourlyRateOverride, step.SortOrder));
    }

    [HttpDelete("labor/{id:guid}")]
    [Authorize(Policy = "Editor")]
    public async Task<IActionResult> DeleteLabor(Guid id)
    {
        var step = await _db.LaborSteps.FindAsync(id);
        if (step is null) return NotFound();
        _db.LaborSteps.Remove(step);
        await _db.SaveChangesAsync();
        return NoContent();
    }

    [HttpPut("labor/{id:guid}")]
    [Authorize(Policy = "Editor")]
    public async Task<ActionResult<LaborStepDto>> UpdateLabor(Guid id, UpsertLaborStepRequest request)
    {
        var step = await _db.LaborSteps.FindAsync(id);
        if (step is null) return NotFound();
        step.Name = request.Name;
        step.Minutes = request.Minutes;
        step.HourlyRateOverride = request.HourlyRateOverride;
        step.SortOrder = request.SortOrder;
        await _db.SaveChangesAsync();
        return Ok(new LaborStepDto(step.Id, step.Name, step.Minutes, step.HourlyRateOverride, step.SortOrder));
    }

    [HttpGet("variants/{variantId:guid}/consumables")]
    public async Task<ActionResult<List<ConsumableRuleDto>>> Consumables(Guid variantId)
    {
        var rules = await _db.ConsumableRules
            .Where(c => c.ProductVariantId == variantId)
            .Select(c => new ConsumableRuleDto(c.Id, c.ProductVariantId, c.BomNodeId, c.Name, c.RuleType.ToString(), c.Value))
            .ToListAsync();
        return Ok(rules);
    }

    [HttpPost("variants/{variantId:guid}/consumables")]
    [Authorize(Policy = "Editor")]
    public async Task<ActionResult<ConsumableRuleDto>> AddConsumable(Guid variantId, UpsertConsumableRuleRequest request)
    {
        if (!Enum.TryParse<ConsumableRuleType>(request.RuleType, true, out var ruleType)) return BadRequest();
        var rule = new ConsumableRule
        {
            WorkspaceId = RequireWorkspaceId(),
            ProductVariantId = variantId,
            BomNodeId = request.BomNodeId,
            Name = request.Name,
            RuleType = ruleType,
            Value = request.Value
        };
        _db.ConsumableRules.Add(rule);
        await _db.SaveChangesAsync();
        return Ok(new ConsumableRuleDto(rule.Id, rule.ProductVariantId, rule.BomNodeId, rule.Name, rule.RuleType.ToString(), rule.Value));
    }

    [HttpPut("consumables/{id:guid}")]
    [Authorize(Policy = "Editor")]
    public async Task<ActionResult<ConsumableRuleDto>> UpdateConsumable(Guid id, UpsertConsumableRuleRequest request)
    {
        if (!Enum.TryParse<ConsumableRuleType>(request.RuleType, true, out var ruleType)) return BadRequest();
        var rule = await _db.ConsumableRules.FindAsync(id);
        if (rule is null) return NotFound();
        rule.BomNodeId = request.BomNodeId;
        rule.Name = request.Name;
        rule.RuleType = ruleType;
        rule.Value = request.Value;
        await _db.SaveChangesAsync();
        return Ok(new ConsumableRuleDto(rule.Id, rule.ProductVariantId, rule.BomNodeId, rule.Name, rule.RuleType.ToString(), rule.Value));
    }

    [HttpDelete("consumables/{id:guid}")]
    [Authorize(Policy = "Editor")]
    public async Task<IActionResult> DeleteConsumable(Guid id)
    {
        var rule = await _db.ConsumableRules.FindAsync(id);
        if (rule is null) return NotFound();
        _db.ConsumableRules.Remove(rule);
        await _db.SaveChangesAsync();
        return NoContent();
    }

    [HttpGet("variants/{variantId:guid}/waste")]
    public async Task<ActionResult<List<WasteMarginDto>>> Waste(Guid variantId)
    {
        var margins = await _db.WasteMargins
            .Where(w => w.ProductVariantId == variantId)
            .Select(w => new WasteMarginDto(w.Id, w.Scope.ToString(), w.BomNodeId, w.Percent))
            .ToListAsync();
        return Ok(margins);
    }

    [HttpPost("variants/{variantId:guid}/waste")]
    [Authorize(Policy = "Editor")]
    public async Task<ActionResult<WasteMarginDto>> AddWaste(Guid variantId, UpsertWasteMarginRequest request)
    {
        if (!Enum.TryParse<WasteScope>(request.Scope, true, out var scope)) return BadRequest();
        var margin = new WasteMargin
        {
            WorkspaceId = RequireWorkspaceId(),
            Scope = scope,
            ProductVariantId = variantId,
            BomNodeId = request.BomNodeId,
            Percent = request.Percent
        };
        _db.WasteMargins.Add(margin);
        await _db.SaveChangesAsync();
        return Ok(new WasteMarginDto(margin.Id, margin.Scope.ToString(), margin.BomNodeId, margin.Percent));
    }

    [HttpPut("waste/{id:guid}")]
    [Authorize(Policy = "Editor")]
    public async Task<ActionResult<WasteMarginDto>> UpdateWaste(Guid id, UpsertWasteMarginRequest request)
    {
        if (!Enum.TryParse<WasteScope>(request.Scope, true, out var scope)) return BadRequest();
        var margin = await _db.WasteMargins.FindAsync(id);
        if (margin is null) return NotFound();
        margin.Scope = scope;
        margin.BomNodeId = request.BomNodeId;
        margin.Percent = request.Percent;
        await _db.SaveChangesAsync();
        return Ok(new WasteMarginDto(margin.Id, margin.Scope.ToString(), margin.BomNodeId, margin.Percent));
    }

    [HttpDelete("waste/{id:guid}")]
    [Authorize(Policy = "Editor")]
    public async Task<IActionResult> DeleteWaste(Guid id)
    {
        var margin = await _db.WasteMargins.FindAsync(id);
        if (margin is null) return NotFound();
        _db.WasteMargins.Remove(margin);
        await _db.SaveChangesAsync();
        return NoContent();
    }
}
