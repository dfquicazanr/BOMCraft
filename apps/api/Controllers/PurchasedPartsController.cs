using BOMCraft.Api.Data;
using BOMCraft.Api.DTOs;
using BOMCraft.Api.Models;
using BOMCraft.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace BOMCraft.Api.Controllers;

[Authorize(Policy = "Viewer")]
[Route("api/purchased-parts")]
public class PurchasedPartsController : ApiControllerBase
{
    private readonly AppDbContext _db;

    public PurchasedPartsController(AppDbContext db) => _db = db;

    [HttpGet]
    public async Task<ActionResult<List<PurchasedPartDto>>> List()
    {
        var items = await _db.PurchasedParts
            .Select(p => new PurchasedPartDto(p.Id, p.Name, p.Description, p.Unit, p.Sku, p.Listings.Count))
            .ToListAsync();
        return Ok(items);
    }

    [HttpPost]
    [Authorize(Policy = "Editor")]
    public async Task<ActionResult<PurchasedPartDto>> Create(CreatePurchasedPartRequest request)
    {
        var part = new PurchasedPart
        {
            WorkspaceId = RequireWorkspaceId(),
            Name = request.Name,
            Description = request.Description,
            Unit = request.Unit,
            Sku = request.Sku
        };
        _db.PurchasedParts.Add(part);
        await _db.SaveChangesAsync();
        return Ok(new PurchasedPartDto(part.Id, part.Name, part.Description, part.Unit, part.Sku, 0));
    }

    [HttpPut("{id:guid}")]
    [Authorize(Policy = "Editor")]
    public async Task<ActionResult<PurchasedPartDto>> Update(Guid id, UpdatePurchasedPartRequest request)
    {
        var part = await _db.PurchasedParts.FindAsync(id);
        if (part is null) return NotFound();
        part.Name = request.Name;
        part.Description = request.Description;
        part.Unit = request.Unit;
        part.Sku = request.Sku;
        part.UpdatedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync();
        return Ok(new PurchasedPartDto(part.Id, part.Name, part.Description, part.Unit, part.Sku, part.Listings.Count));
    }

    [HttpDelete("{id:guid}")]
    [Authorize(Policy = "Manager")]
    public async Task<IActionResult> Delete(Guid id)
    {
        var part = await _db.PurchasedParts.FindAsync(id);
        if (part is null) return NotFound();
        _db.PurchasedParts.Remove(part);
        await _db.SaveChangesAsync();
        return NoContent();
    }

    [HttpGet("{id:guid}/listings")]
    public async Task<ActionResult<List<PurchasedPartListingDto>>> Listings(Guid id)
    {
        var listings = await _db.PurchasedPartListings
            .Include(l => l.PriceTiers)
            .Where(l => l.PurchasedPartId == id)
            .ToListAsync();
        return Ok(listings.Select(MapListing).ToList());
    }

    [HttpPost("{id:guid}/listings")]
    [Authorize(Policy = "Manager")]
    public async Task<ActionResult<PurchasedPartListingDto>> AddListing(Guid id, UpsertPurchasedPartListingRequest request)
    {
        if (!await _db.PurchasedParts.AnyAsync(p => p.Id == id)) return NotFound();
        await ClearDefaultIfNeeded(id, request.IsDefault);

        var listing = new PurchasedPartListing
        {
            PurchasedPartId = id,
            SupplierName = request.SupplierName,
            Url = request.Url,
            Price = request.Price,
            Currency = request.Currency,
            Quantity = request.Quantity,
            ShippingCost = request.ShippingCost,
            IsDefault = request.IsDefault
        };
        _db.PurchasedPartListings.Add(listing);
        await _db.SaveChangesAsync();
        await ReplaceTiersAsync(listing.Id, request.PriceTiers);
        await _db.Entry(listing).Collection(l => l.PriceTiers).LoadAsync();
        return Ok(MapListing(listing));
    }

    [HttpPut("listings/{listingId:guid}")]
    [Authorize(Policy = "Manager")]
    public async Task<ActionResult<PurchasedPartListingDto>> UpdateListing(Guid listingId, UpsertPurchasedPartListingRequest request)
    {
        var listing = await _db.PurchasedPartListings
            .Include(l => l.PriceTiers)
            .FirstOrDefaultAsync(l => l.Id == listingId);
        if (listing is null) return NotFound();
        if (request.IsDefault)
        {
            await ClearDefaultIfNeeded(listing.PurchasedPartId, true, listing.Id);
        }

        listing.SupplierName = request.SupplierName;
        listing.Url = request.Url;
        listing.Price = request.Price;
        listing.Currency = request.Currency;
        listing.Quantity = request.Quantity;
        listing.ShippingCost = request.ShippingCost;
        listing.IsDefault = request.IsDefault;
        await _db.SaveChangesAsync();
        if (request.PriceTiers is not null)
        {
            await ReplaceTiersAsync(listing.Id, request.PriceTiers);
            await _db.Entry(listing).Collection(l => l.PriceTiers).LoadAsync();
        }
        return Ok(MapListing(listing));
    }

    [HttpDelete("listings/{listingId:guid}")]
    [Authorize(Policy = "Manager")]
    public async Task<IActionResult> DeleteListing(Guid listingId)
    {
        var listing = await _db.PurchasedPartListings.FindAsync(listingId);
        if (listing is null) return NotFound();
        _db.PurchasedPartListings.Remove(listing);
        await _db.SaveChangesAsync();
        return NoContent();
    }

    private async Task ClearDefaultIfNeeded(Guid purchasedPartId, bool isDefault, Guid? exceptListingId = null)
    {
        if (!isDefault) return;
        var defaults = await _db.PurchasedPartListings
            .Where(x => x.PurchasedPartId == purchasedPartId && x.IsDefault && x.Id != exceptListingId)
            .ToListAsync();
        foreach (var item in defaults) item.IsDefault = false;
    }

    private async Task ReplaceTiersAsync(Guid listingId, List<UpsertPurchasedPartListingPriceTierRequest>? tiers)
    {
        if (tiers is null) return;
        var existing = await _db.PurchasedPartListingPriceTiers
            .Where(t => t.PurchasedPartListingId == listingId)
            .ToListAsync();
        _db.PurchasedPartListingPriceTiers.RemoveRange(existing);

        var sort = 0;
        foreach (var tier in tiers.OrderBy(t => t.MinOrderQuantity))
        {
            _db.PurchasedPartListingPriceTiers.Add(new PurchasedPartListingPriceTier
            {
                PurchasedPartListingId = listingId,
                MinOrderQuantity = tier.MinOrderQuantity > 0 ? tier.MinOrderQuantity : 1,
                UnitPrice = tier.UnitPrice,
                Label = tier.Label,
                SortOrder = sort++
            });
        }
        await _db.SaveChangesAsync();
    }

    private static PurchasedPartListingDto MapListing(PurchasedPartListing listing)
    {
        var (unitCost, _) = ListingPriceTierResolver.ResolvePurchasedPartUnitPrice(listing, 1);
        var tierDtos = listing.PriceTiers
            .OrderBy(t => t.MinOrderQuantity)
            .Select(t => new PurchasedPartListingPriceTierDto(t.Id, t.MinOrderQuantity, t.UnitPrice, t.Label))
            .ToList();
        return new PurchasedPartListingDto(
            listing.Id,
            listing.PurchasedPartId,
            listing.SupplierName,
            listing.Url,
            listing.Price,
            listing.Currency,
            listing.Quantity,
            listing.ShippingCost,
            listing.IsDefault,
            unitCost,
            tierDtos);
    }
}
