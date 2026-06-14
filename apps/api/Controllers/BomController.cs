using BOMCraft.Api.Data;

using BOMCraft.Api.DTOs;

using BOMCraft.Api.Models;

using Microsoft.AspNetCore.Authorization;

using Microsoft.AspNetCore.Mvc;

using Microsoft.EntityFrameworkCore;



namespace BOMCraft.Api.Controllers;



[Authorize(Policy = "Viewer")]

[Route("api/bom")]

public class BomController : ApiControllerBase

{

    private readonly AppDbContext _db;



    public BomController(AppDbContext db) => _db = db;



    [HttpGet("{ownerType}/{ownerId:guid}")]

    public async Task<ActionResult<List<BomNodeDto>>> GetTree(string ownerType, Guid ownerId)

    {

        if (!Enum.TryParse<BomOwnerType>(ownerType, true, out var ot)) return BadRequest();

        var nodes = await _db.BomNodes

            .Include(n => n.PurchasedPart)

            .Include(n => n.ManufacturedPart)

            .Include(n => n.Subassembly)

            .Include(n => n.MaterialUsages)

            .Where(n => n.OwnerType == ot && n.OwnerId == ownerId)

            .ToListAsync();



        var roots = nodes.Where(n => n.ParentId is null).OrderBy(n => n.SortOrder);

        return Ok(roots.Select(r => MapNode(r, nodes)).ToList());

    }



    [HttpPost]

    [Authorize(Policy = "Editor")]

    public async Task<ActionResult<BomNodeDto>> Create(CreateBomNodeRequest request)

    {

        if (!Enum.TryParse<BomOwnerType>(request.OwnerType, true, out var ownerType)) return BadRequest();

        if (!Enum.TryParse<BomLineType>(request.LineType, true, out var lineType)) return BadRequest();

        var sourcing = Enum.TryParse<SourcingType>(request.SourcingType, true, out var st)

            ? st

            : SourcingType.Purchased;



        if (!IsValidLineReference(lineType, request)) return BadRequest("Invalid BOM line reference for line type.");



        var node = new BomNode

        {

            WorkspaceId = RequireWorkspaceId(),

            OwnerType = ownerType,

            OwnerId = request.OwnerId,

            ParentId = request.ParentId,

            LineType = lineType,

            PurchasedPartId = request.PurchasedPartId,

            ManufacturedPartId = request.ManufacturedPartId,

            SubassemblyId = request.SubassemblyId,

            Quantity = request.Quantity,

            Unit = request.Unit,

            SourcingType = sourcing,

            IsOptional = request.IsOptional,

            SortOrder = request.SortOrder,

            Notes = request.Notes

        };

        _db.BomNodes.Add(node);

        await _db.SaveChangesAsync();

        return Ok(new BomNodeDto(node.Id, node.ParentId, node.LineType.ToString(),

            node.PurchasedPartId, null, node.ManufacturedPartId, null,

            node.SubassemblyId, null, node.Quantity, node.Unit, node.SourcingType.ToString(),

            null, null, null, node.IsOptional, node.SortOrder, node.Notes, []));

    }



    [HttpPut("{id:guid}")]

    [Authorize(Policy = "Editor")]

    public async Task<ActionResult> Update(Guid id, UpdateBomNodeRequest request)

    {

        var node = await _db.BomNodes.FindAsync(id);

        if (node is null) return NotFound();

        node.Quantity = request.Quantity;

        node.Unit = request.Unit;

        node.SourcingType = request.SourcingType is not null &&

                            Enum.TryParse<SourcingType>(request.SourcingType, true, out var st)

            ? st

            : node.SourcingType;

        node.IsOptional = request.IsOptional;

        node.SortOrder = request.SortOrder;

        node.Notes = request.Notes;

        await _db.SaveChangesAsync();

        return NoContent();

    }



    [HttpDelete("{id:guid}")]

    [Authorize(Policy = "Editor")]

    public async Task<IActionResult> Delete(Guid id)

    {

        var node = await _db.BomNodes.FindAsync(id);

        if (node is null) return NotFound();

        _db.BomNodes.Remove(node);

        await _db.SaveChangesAsync();

        return NoContent();

    }



    private static bool IsValidLineReference(BomLineType lineType, CreateBomNodeRequest request) =>

        lineType switch

        {

            BomLineType.PurchasedPart => request.PurchasedPartId.HasValue,

            BomLineType.ManufacturedPart => request.ManufacturedPartId.HasValue,

            BomLineType.Subassembly => request.SubassemblyId.HasValue,

            _ => false

        };



    private static BomNodeDto MapNode(BomNode node, List<BomNode> all)

    {

        var children = all.Where(n => n.ParentId == node.Id).OrderBy(n => n.SortOrder)

            .Select(c => MapNode(c, all)).ToList();

        return new BomNodeDto(node.Id, node.ParentId, node.LineType.ToString(),

            node.PurchasedPartId, node.PurchasedPart?.Name, node.ManufacturedPartId, node.ManufacturedPart?.Name,

            node.SubassemblyId, node.Subassembly?.Name,

            node.Quantity, node.Unit, node.SourcingType.ToString(),

            node.MaterialUsages.FirstOrDefault(x => x.BomNodeId == node.Id)?.Amount,

            node.MaterialUsages.FirstOrDefault(x => x.BomNodeId == node.Id)?.Unit,

            node.MaterialUsages.FirstOrDefault(x => x.BomNodeId == node.Id)?.CostPolicyOverride?.ToString(),

            node.IsOptional, node.SortOrder, node.Notes, children);

    }

}

