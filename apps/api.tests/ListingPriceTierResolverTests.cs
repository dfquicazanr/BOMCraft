using BOMCraft.Api.Models;
using BOMCraft.Api.Services;

namespace BOMCraft.Api.Tests;

public class ListingPriceTierResolverTests
{
    [Fact]
    public void ResolvePurchasedPartUnitPrice_PicksHighestApplicableTier()
    {
        var listing = new PurchasedPartListing
        {
            Price = 15.22m,
            Quantity = 1,
            PriceTiers =
            {
                new PurchasedPartListingPriceTier { MinOrderQuantity = 3, UnitPrice = 14.15m },
                new PurchasedPartListingPriceTier { MinOrderQuantity = 10, UnitPrice = 13.39m },
                new PurchasedPartListingPriceTier { MinOrderQuantity = 50, UnitPrice = 12.48m },
            }
        };

        var (price12, note12) = ListingPriceTierResolver.ResolvePurchasedPartUnitPrice(listing, 12);
        Assert.Equal(13.39m, price12);
        Assert.Equal("≥10", note12);

        var (price50, _) = ListingPriceTierResolver.ResolvePurchasedPartUnitPrice(listing, 50);
        Assert.Equal(12.48m, price50);

        var (price2, note2) = ListingPriceTierResolver.ResolvePurchasedPartUnitPrice(listing, 2);
        Assert.Equal(15.22m, price2);
        Assert.Contains("base price", note2);
    }
}
