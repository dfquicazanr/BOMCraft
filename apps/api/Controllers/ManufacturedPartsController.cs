using BOMCraft.Api.Data;
using BOMCraft.Api.DTOs;
using BOMCraft.Api.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace BOMCraft.Api.Controllers;

[Authorize(Policy = "Viewer")]
[Route("api/manufactured-parts")]
public class ManufacturedPartsController : ApiControllerBase
{
    private readonly AppDbContext _db;

    public ManufacturedPartsController(AppDbContext db) => _db = db;

    [HttpGet]
    public async Task<ActionResult<List<ManufacturedPartDto>>> List()
    {
        var parts = await _db.ManufacturedParts
            .Select(p => new ManufacturedPartDto(p.Id, p.Name, p.Description, p.Unit))
            .ToListAsync();
        return Ok(parts);
    }

    [HttpPost]
    [Authorize(Policy = "Editor")]
    public async Task<ActionResult<ManufacturedPartDto>> Create(CreateManufacturedPartRequest request)
    {
        var part = new ManufacturedPart
        {
            WorkspaceId = RequireWorkspaceId(),
            Name = request.Name,
            Description = request.Description,
            Unit = request.Unit
        };
        _db.ManufacturedParts.Add(part);
        await _db.SaveChangesAsync();
        return Ok(new ManufacturedPartDto(part.Id, part.Name, part.Description, part.Unit));
    }

    [HttpDelete("{id:guid}")]
    [Authorize(Policy = "Manager")]
    public async Task<IActionResult> Delete(Guid id)
    {
        var part = await _db.ManufacturedParts.FindAsync(id);
        if (part is null) return NotFound();
        _db.ManufacturedParts.Remove(part);
        await _db.SaveChangesAsync();
        return NoContent();
    }

    [HttpGet("{id:guid}/materials")]
    public async Task<ActionResult<List<ManufacturedPartMaterialUsageDto>>> Materials(Guid id)
    {
        var usages = await _db.MaterialUsages
            .Where(u => u.ManufacturedPartId == id && u.MaterialId != null)
            .Select(u => new ManufacturedPartMaterialUsageDto(
                u.Id,
                u.ManufacturedPartId!.Value,
                u.MaterialId!.Value,
                u.Amount,
                u.Unit,
                u.CostPolicyOverride == null ? null : u.CostPolicyOverride.ToString()))
            .ToListAsync();
        return Ok(usages);
    }

    [HttpPost("{id:guid}/materials")]
    [Authorize(Policy = "Editor")]
    public async Task<ActionResult<ManufacturedPartMaterialUsageDto>> AddMaterial(Guid id, UpsertManufacturedPartMaterialUsageRequest request)
    {
        if (!await _db.ManufacturedParts.AnyAsync(p => p.Id == id)) return NotFound();
        if (!await _db.Materials.AnyAsync(m => m.Id == request.MaterialId)) return BadRequest();
        MaterialCostPolicy? policy = null;
        if (!string.IsNullOrWhiteSpace(request.CostPolicyOverride))
        {
            if (!Enum.TryParse<MaterialCostPolicy>(request.CostPolicyOverride, true, out var parsed))
            {
                return BadRequest();
            }
            policy = parsed;
        }
        var usage = new MaterialUsage
        {
            ManufacturedPartId = id,
            MaterialId = request.MaterialId,
            Amount = request.Amount,
            Unit = request.Unit,
            CostPolicyOverride = policy
        };
        _db.MaterialUsages.Add(usage);
        await _db.SaveChangesAsync();
        return Ok(new ManufacturedPartMaterialUsageDto(usage.Id, id, request.MaterialId, usage.Amount, usage.Unit, usage.CostPolicyOverride?.ToString()));
    }

    [HttpPut("materials/{usageId:guid}")]
    [Authorize(Policy = "Editor")]
    public async Task<ActionResult<ManufacturedPartMaterialUsageDto>> UpdateMaterial(
        Guid usageId,
        UpsertManufacturedPartMaterialUsageRequest request)
    {
        var usage = await _db.MaterialUsages.FindAsync(usageId);
        if (usage is null || usage.ManufacturedPartId is null) return NotFound();
        if (!await _db.Materials.AnyAsync(m => m.Id == request.MaterialId)) return BadRequest();

        MaterialCostPolicy? policy = null;
        if (!string.IsNullOrWhiteSpace(request.CostPolicyOverride))
        {
            if (!Enum.TryParse<MaterialCostPolicy>(request.CostPolicyOverride, true, out var parsed))
                return BadRequest();
            policy = parsed;
        }

        usage.MaterialId = request.MaterialId;
        usage.Amount = request.Amount;
        usage.Unit = request.Unit;
        usage.CostPolicyOverride = policy;
        await _db.SaveChangesAsync();

        return Ok(new ManufacturedPartMaterialUsageDto(
            usage.Id,
            usage.ManufacturedPartId.Value,
            request.MaterialId,
            usage.Amount,
            usage.Unit,
            usage.CostPolicyOverride?.ToString()));
    }

    [HttpDelete("materials/{usageId:guid}")]
    [Authorize(Policy = "Editor")]
    public async Task<IActionResult> DeleteMaterial(Guid usageId)
    {
        var usage = await _db.MaterialUsages.FindAsync(usageId);
        if (usage is null) return NotFound();
        _db.MaterialUsages.Remove(usage);
        await _db.SaveChangesAsync();
        return NoContent();
    }

    [HttpGet("{id:guid}/machines")]
    public async Task<ActionResult<List<ManufacturedPartMachineUsageDto>>> Machines(Guid id)
    {
        if (!await _db.ManufacturedParts.AnyAsync(p => p.Id == id)) return NotFound();

        var usages = await _db.ManufacturedPartMachineUsages
            .Where(u => u.ManufacturedPartId == id)
            .Include(u => u.MachineProfile)
            .Select(u => new ManufacturedPartMachineUsageDto(
                u.Id,
                u.ManufacturedPartId,
                u.MachineProfileId,
                u.MachineProfile.Name,
                u.DurationMinutes))
            .ToListAsync();
        return Ok(usages);
    }

    [HttpPost("{id:guid}/machines")]
    [Authorize(Policy = "Editor")]
    public async Task<ActionResult<ManufacturedPartMachineUsageDto>> AddMachine(Guid id, UpsertManufacturedPartMachineUsageRequest request)
    {
        if (!await _db.ManufacturedParts.AnyAsync(p => p.Id == id)) return NotFound();
        if (request.DurationMinutes <= 0) return BadRequest("Duration must be greater than zero.");

        var machine = await _db.MachineProfiles.FindAsync(request.MachineProfileId);
        if (machine is null) return BadRequest("Machine profile not found.");

        var usage = new ManufacturedPartMachineUsage
        {
            ManufacturedPartId = id,
            MachineProfileId = request.MachineProfileId,
            DurationMinutes = request.DurationMinutes
        };
        _db.ManufacturedPartMachineUsages.Add(usage);
        await _db.SaveChangesAsync();
        return Ok(new ManufacturedPartMachineUsageDto(
            usage.Id, id, machine.Id, machine.Name, usage.DurationMinutes));
    }

    [HttpPut("machines/{usageId:guid}")]
    [Authorize(Policy = "Editor")]
    public async Task<ActionResult<ManufacturedPartMachineUsageDto>> UpdateMachine(
        Guid usageId,
        UpsertManufacturedPartMachineUsageRequest request)
    {
        var usage = await _db.ManufacturedPartMachineUsages
            .Include(u => u.MachineProfile)
            .FirstOrDefaultAsync(u => u.Id == usageId);
        if (usage is null) return NotFound();
        if (request.DurationMinutes <= 0) return BadRequest("Duration must be greater than zero.");

        var machine = await _db.MachineProfiles.FindAsync(request.MachineProfileId);
        if (machine is null) return BadRequest("Machine profile not found.");

        usage.MachineProfileId = request.MachineProfileId;
        usage.DurationMinutes = request.DurationMinutes;
        await _db.SaveChangesAsync();

        return Ok(new ManufacturedPartMachineUsageDto(
            usage.Id,
            usage.ManufacturedPartId,
            machine.Id,
            machine.Name,
            usage.DurationMinutes));
    }

    [HttpDelete("machines/{usageId:guid}")]
    [Authorize(Policy = "Editor")]
    public async Task<IActionResult> DeleteMachine(Guid usageId)
    {
        var usage = await _db.ManufacturedPartMachineUsages.FindAsync(usageId);
        if (usage is null) return NotFound();
        _db.ManufacturedPartMachineUsages.Remove(usage);
        await _db.SaveChangesAsync();
        return NoContent();
    }
}
