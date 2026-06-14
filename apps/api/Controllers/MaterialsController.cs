using BOMCraft.Api.Data;
using BOMCraft.Api.DTOs;
using BOMCraft.Api.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace BOMCraft.Api.Controllers;

[Authorize(Policy = "Viewer")]
[Route("api/materials")]
public class MaterialsController : ApiControllerBase
{
    private readonly AppDbContext _db;

    public MaterialsController(AppDbContext db) => _db = db;

    [HttpGet]
    public async Task<ActionResult<List<MaterialDto>>> List()
    {
        var items = await _db.Materials
            .Select(m => new MaterialDto(m.Id, m.Name, m.Unit, m.Notes, m.Listings.Count))
            .ToListAsync();
        return Ok(items);
    }

    [HttpPost]
    [Authorize(Policy = "Editor")]
    public async Task<ActionResult<MaterialDto>> Create(CreateMaterialRequest request)
    {
        var material = new Material
        {
            WorkspaceId = RequireWorkspaceId(),
            Name = request.Name,
            Unit = request.Unit,
            Notes = request.Notes
        };
        _db.Materials.Add(material);
        await _db.SaveChangesAsync();
        return Ok(new MaterialDto(material.Id, material.Name, material.Unit, material.Notes, 0));
    }

    [HttpPut("{id:guid}")]
    [Authorize(Policy = "Editor")]
    public async Task<ActionResult<MaterialDto>> Update(Guid id, UpdateMaterialRequest request)
    {
        var material = await _db.Materials.FindAsync(id);
        if (material is null) return NotFound();
        material.Name = request.Name;
        material.Unit = request.Unit;
        material.Notes = request.Notes;
        await _db.SaveChangesAsync();
        return Ok(new MaterialDto(material.Id, material.Name, material.Unit, material.Notes, material.Listings.Count));
    }

    [HttpDelete("{id:guid}")]
    [Authorize(Policy = "Manager")]
    public async Task<IActionResult> Delete(Guid id)
    {
        var material = await _db.Materials.FindAsync(id);
        if (material is null) return NotFound();
        _db.Materials.Remove(material);
        await _db.SaveChangesAsync();
        return NoContent();
    }

    [HttpGet("{id:guid}/listings")]
    public async Task<ActionResult<List<MaterialListingDto>>> Listings(Guid id)
    {
        var listings = await _db.MaterialListings.Where(l => l.MaterialId == id).ToListAsync();
        return Ok(listings.Select(MapListing).ToList());
    }

    [HttpDelete("listings/{listingId:guid}")]
    [Authorize(Policy = "Manager")]
    public async Task<IActionResult> DeleteListing(Guid listingId)
    {
        var listing = await _db.MaterialListings.FindAsync(listingId);
        if (listing is null) return NotFound();
        _db.MaterialListings.Remove(listing);
        await _db.SaveChangesAsync();
        return NoContent();
    }

    [HttpPut("listings/{listingId:guid}")]
    [Authorize(Policy = "Manager")]
    public async Task<ActionResult<MaterialListingDto>> UpdateListing(Guid listingId, UpsertMaterialListingRequest request)
    {
        var listing = await _db.MaterialListings.FindAsync(listingId);
        if (listing is null) return NotFound();
        if (request.IsDefault)
        {
            var defaults = await _db.MaterialListings
                .Where(x => x.MaterialId == listing.MaterialId && x.IsDefault && x.Id != listing.Id)
                .ToListAsync();
            foreach (var item in defaults) item.IsDefault = false;
        }

        listing.SupplierName = request.SupplierName;
        listing.Url = request.Url;
        listing.Price = request.Price;
        listing.ShippingCost = request.ShippingCost;
        listing.Currency = request.Currency;
        listing.PackCount = request.PackCount > 0 ? request.PackCount : 1;
        listing.UnitsPerPack = request.UnitsPerPack > 0 ? request.UnitsPerPack : 1;
        listing.MinimumOrderQuantity = request.MinimumOrderQuantity;
        listing.PriceBreakLabel = request.PriceBreakLabel;
        listing.IsDefault = request.IsDefault;
        await _db.SaveChangesAsync();
        return Ok(MapListing(listing));
    }

    [HttpPost("{id:guid}/listings")]
    [Authorize(Policy = "Manager")]
    public async Task<ActionResult<MaterialListingDto>> AddListing(Guid id, UpsertMaterialListingRequest request)
    {
        if (!await _db.Materials.AnyAsync(m => m.Id == id)) return NotFound();
        if (request.IsDefault)
        {
            var defaults = await _db.MaterialListings.Where(x => x.MaterialId == id && x.IsDefault).ToListAsync();
            foreach (var item in defaults) item.IsDefault = false;
        }

        var listing = new MaterialListing
        {
            MaterialId = id,
            SupplierName = request.SupplierName,
            Url = request.Url,
            Price = request.Price,
            ShippingCost = request.ShippingCost,
            Currency = request.Currency,
            PackCount = request.PackCount > 0 ? request.PackCount : 1,
            UnitsPerPack = request.UnitsPerPack > 0 ? request.UnitsPerPack : 1,
            MinimumOrderQuantity = request.MinimumOrderQuantity,
            PriceBreakLabel = request.PriceBreakLabel,
            IsDefault = request.IsDefault
        };
        _db.MaterialListings.Add(listing);
        await _db.SaveChangesAsync();
        return Ok(MapListing(listing));
    }

    private static MaterialListingDto MapListing(MaterialListing l)
    {
        var totalUnits = Math.Max(1m, l.PackCount) * Math.Max(1m, l.UnitsPerPack);
        var unitCost = (l.Price + l.ShippingCost) / totalUnits;
        return new MaterialListingDto(
            l.Id,
            l.MaterialId,
            l.SupplierName,
            l.Url,
            l.Price,
            l.ShippingCost,
            l.Currency,
            l.PackCount,
            l.UnitsPerPack,
            l.MinimumOrderQuantity,
            l.PriceBreakLabel,
            l.IsDefault,
            unitCost);
    }
}
