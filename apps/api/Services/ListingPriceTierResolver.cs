using BOMCraft.Api.Models;

namespace BOMCraft.Api.Services;

public static class ListingPriceTierResolver
{
    public static (decimal UnitPrice, string? TierNote) ResolvePurchasedPartUnitPrice(
        PurchasedPartListing listing,
        decimal orderQuantity)
    {
        if (orderQuantity <= 0) orderQuantity = 1;

        var tiers = listing.PriceTiers
            .OrderByDescending(t => t.MinOrderQuantity)
            .ToList();

        if (tiers.Count > 0)
        {
            var tier = tiers.FirstOrDefault(t => orderQuantity >= t.MinOrderQuantity);
            if (tier is not null)
            {
                var note = tier.Label ?? $"≥{tier.MinOrderQuantity:G29}";
                return (tier.UnitPrice, note);
            }
        }

        var baseUnit = listing.Quantity > 0
            ? listing.Price / listing.Quantity
            : listing.Price;
        return (baseUnit, tiers.Count > 0 ? "below minimum tier (base price)" : null);
    }
}
