using BOMCraft.Api.Data;

using BOMCraft.Api.Models;

using BOMCraft.Api.Services;

using Microsoft.EntityFrameworkCore;



namespace BOMCraft.Api.Tests;



public class MaterialCostingTests

{

    [Fact]

    public async Task ProportionalUsage_UsesBundleTotalUnitsForUnitCost()

    {

        await using var db = CreateDbContext();

        var ids = await SeedScenarioAsync(db, MaterialCostPolicy.ProportionalUsage, null, 700m);



        var service = new CostEngineService(db, new PassthroughCurrencyConversionService());

        var breakdown = await service.CalculateAsync(ids.VariantId, ids.ConfigurationId);



        Assert.Equal(17.5m, breakdown.MaterialCost);

    }



    [Fact]

    public async Task FullPackPerBuild_ChargesWholeListingForBuild()

    {

        await using var db = CreateDbContext();

        var ids = await SeedScenarioAsync(db, MaterialCostPolicy.FullPackPerBuild, null, 700m);



        var service = new CostEngineService(db, new PassthroughCurrencyConversionService());

        var breakdown = await service.CalculateAsync(ids.VariantId, ids.ConfigurationId);



        Assert.Equal(100m, breakdown.MaterialCost);

    }



    [Fact]

    public async Task MaterialUsageOverride_TakesPrecedenceOverDefault()

    {

        await using var db = CreateDbContext();

        var ids = await SeedScenarioAsync(db, MaterialCostPolicy.ProportionalUsage, MaterialCostPolicy.FullPackPerBuild, 700m);



        var service = new CostEngineService(db, new PassthroughCurrencyConversionService());

        var breakdown = await service.CalculateAsync(ids.VariantId, ids.ConfigurationId);



        Assert.Equal(100m, breakdown.MaterialCost);

    }



    private sealed class PassthroughCurrencyConversionService : ICurrencyConversionService

    {

        public bool IsSupported(string currencyCode) => true;

        public string Normalize(string currencyCode) => currencyCode.ToUpperInvariant();

        public Task<decimal> ConvertAsync(decimal amount, string fromCurrency, string toCurrency) =>

            Task.FromResult(amount);

    }



    private static AppDbContext CreateDbContext()

    {

        var options = new DbContextOptionsBuilder<AppDbContext>()

            .UseInMemoryDatabase($"costing_{Guid.NewGuid():N}")

            .Options;

        return new AppDbContext(options);

    }



    private static async Task<(Guid VariantId, Guid ConfigurationId)> SeedScenarioAsync(

        AppDbContext db,

        MaterialCostPolicy defaultPolicy,

        MaterialCostPolicy? usageOverride,

        decimal gramsUsed)

    {

        var workspace = new Workspace

        {

            Id = Guid.NewGuid(),

            Name = "WS",

            Currency = "USD",

            ElectricityRatePerKwh = 0.2m,

            DefaultLaborHourlyRate = 20m

        };

        var product = new Product { Id = Guid.NewGuid(), WorkspaceId = workspace.Id, Name = "Violin" };

        var variant = new ProductVariant { Id = Guid.NewGuid(), ProductId = product.Id, Name = "Standard" };

        var config = new ProductionConfiguration

        {

            Id = Guid.NewGuid(),

            WorkspaceId = workspace.Id,

            ProductId = product.Id,

            VariantId = variant.Id,

            Name = "Default"

        };



        var material = new Material

        {

            Id = Guid.NewGuid(),

            WorkspaceId = workspace.Id,

            Name = "PLA",

            Unit = "g"

        };

        var listing = new MaterialListing

        {

            Id = Guid.NewGuid(),

            MaterialId = material.Id,

            SupplierName = "Bundle Supplier",

            Price = 100m,

            ShippingCost = 0m,

            PackCount = 4m,

            UnitsPerPack = 1000m,

            Currency = "USD",

            IsDefault = true

        };



        var mfgPart = new ManufacturedPart

        {

            Id = Guid.NewGuid(),

            WorkspaceId = workspace.Id,

            Name = "PLA Body",

            Unit = "unit"

        };



        var materialUsage = new MaterialUsage

        {

            Id = Guid.NewGuid(),

            ManufacturedPartId = mfgPart.Id,

            MaterialId = material.Id,

            Amount = gramsUsed,

            Unit = "g",

            CostPolicyOverride = usageOverride ?? defaultPolicy

        };



        var node = new BomNode

        {

            Id = Guid.NewGuid(),

            WorkspaceId = workspace.Id,

            OwnerType = BomOwnerType.Variant,

            OwnerId = variant.Id,

            LineType = BomLineType.ManufacturedPart,

            ManufacturedPartId = mfgPart.Id,

            Quantity = 1m,

            Unit = "unit",

            SortOrder = 1

        };



        db.Workspaces.Add(workspace);

        db.Products.Add(product);

        db.ProductVariants.Add(variant);

        db.ProductionConfigurations.Add(config);

        db.Materials.Add(material);

        db.MaterialListings.Add(listing);

        db.ManufacturedParts.Add(mfgPart);

        db.MaterialUsages.Add(materialUsage);

        db.BomNodes.Add(node);

        await db.SaveChangesAsync();



        return (variant.Id, config.Id);

    }

}

