using BOMCraft.Api.Data;
using BOMCraft.Api.DTOs;
using BOMCraft.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace BOMCraft.Api.Services;

public interface ICostEngineService
{
    Task<CostBreakdownDto> CalculateRetailAsync(Guid variantId, string? targetCurrency = null, decimal? buildQuantity = null);
    Task<CostBreakdownDto> CalculateAsync(Guid variantId, Guid configurationId, string? targetCurrency = null, decimal? buildQuantityOverride = null);
    Task<CompareResultDto> CompareAsync(Guid variantId, IEnumerable<Guid> configurationIds, string? targetCurrency = null);
    Task<ProductCostMatrixDto> ProductMatrixAsync(Guid productId, int minQuantity, int maxQuantity, string? targetCurrency = null);
}

public class CostEngineService : ICostEngineService
{
    private readonly AppDbContext _db;
    private readonly ICurrencyConversionService _fx;

    public CostEngineService(AppDbContext db, ICurrencyConversionService fx)
    {
        _db = db;
        _fx = fx;
    }

    public async Task<CostBreakdownDto> CalculateRetailAsync(
        Guid variantId,
        string? targetCurrency = null,
        decimal? buildQuantity = null)
    {
        var variant = await _db.ProductVariants
            .Include(v => v.Product)
            .FirstAsync(v => v.Id == variantId);

        var retailConfig = new ProductionConfiguration
        {
            Id = Guid.Empty,
            WorkspaceId = variant.Product.WorkspaceId,
            ProductId = variant.ProductId,
            VariantId = variant.Id,
            Name = "Retail",
            BuildQuantity = 1,
            Lines = new List<ConfigurationLine>()
        };

        return await BuildBreakdownAsync(variant, retailConfig, targetCurrency, buildQuantity ?? 1);
    }

    public async Task<CostBreakdownDto> CalculateAsync(Guid variantId, Guid configurationId, string? targetCurrency = null, decimal? buildQuantityOverride = null)
    {
        var variant = await _db.ProductVariants
            .Include(v => v.Product)
            .FirstAsync(v => v.Id == variantId);

        var config = await _db.ProductionConfigurations
            .Include(c => c.Lines)
            .FirstAsync(c => c.Id == configurationId);

        return await BuildBreakdownAsync(variant, config, targetCurrency, buildQuantityOverride);
    }

    public async Task<CompareResultDto> CompareAsync(Guid variantId, IEnumerable<Guid> configurationIds, string? targetCurrency = null)
    {
        var variant = await _db.ProductVariants.Include(v => v.Product).FirstAsync(v => v.Id == variantId);
        var breakdowns = new List<CostBreakdownDto>();

        foreach (var configId in configurationIds)
        {
            var config = await _db.ProductionConfigurations
                .Include(c => c.Lines)
                .FirstAsync(c => c.Id == configId);
            breakdowns.Add(await BuildBreakdownAsync(variant, config, targetCurrency, null));
        }

        return new CompareResultDto(variant.Id, variant.Name, breakdowns);
    }

    public async Task<ProductCostMatrixDto> ProductMatrixAsync(
        Guid productId,
        int minQuantity,
        int maxQuantity,
        string? targetCurrency = null)
    {
        if (minQuantity < 1) minQuantity = 1;
        if (maxQuantity < minQuantity) maxQuantity = minQuantity;
        if (maxQuantity - minQuantity > 499) maxQuantity = minQuantity + 499;

        var variants = await _db.ProductVariants
            .Where(v => v.ProductId == productId)
            .OrderBy(v => v.Name)
            .ToListAsync();

        var rows = new List<CostMatrixVariantRowDto>();
        string? quoteCurrency = null;

        foreach (var variant in variants)
        {
            var cells = new List<CostMatrixCellDto>();
            for (var q = minQuantity; q <= maxQuantity; q++)
            {
                var breakdown = await CalculateRetailAsync(variant.Id, targetCurrency, q);
                quoteCurrency ??= breakdown.Currency;
                cells.Add(new CostMatrixCellDto(q, breakdown.TotalCost, breakdown.CostPerUnit));
            }

            rows.Add(new CostMatrixVariantRowDto(
                variant.Id,
                variant.Name,
                Guid.Empty,
                "Retail",
                cells));
        }

        return new ProductCostMatrixDto(
            quoteCurrency ?? targetCurrency ?? "USD",
            minQuantity,
            maxQuantity,
            rows);
    }

    private async Task<CostBreakdownDto> BuildBreakdownAsync(
        ProductVariant variant,
        ProductionConfiguration config,
        string? targetCurrency,
        decimal? buildQuantityOverride)
    {
        var workspace = await _db.Workspaces.FirstAsync(w => w.Id == config.WorkspaceId);
        var workspaceCurrency = _fx.Normalize(workspace.Currency);
        var quoteCurrency = string.IsNullOrWhiteSpace(targetCurrency) ? workspaceCurrency : _fx.Normalize(targetCurrency);
        if (!_fx.IsSupported(quoteCurrency))
            throw new InvalidOperationException($"Unsupported quote currency '{quoteCurrency}'.");
        var buildQuantity = buildQuantityOverride is > 0
            ? buildQuantityOverride.Value
            : (config.BuildQuantity > 0 ? config.BuildQuantity : 1);
        var configLines = config.Lines.ToDictionary(l => l.BomNodeId);

        var variantNodes = await LoadBomTreeAsync(BomOwnerType.Variant, variant.Id);
        var productNodes = await LoadBomTreeAsync(BomOwnerType.Product, variant.ProductId);
        var allNodes = MergeTrees(productNodes, variantNodes);

        var lines = new List<CostLineItemDto>();
        var (materialCost, printCost) = await ExpandNodesAsync(allNodes, configLines, workspace, workspaceCurrency, buildQuantity, lines);

        var laborSteps = await _db.LaborSteps.Where(l => l.ProductVariantId == variant.Id).ToListAsync();
        var laborCost = laborSteps.Sum(l =>
        {
            var rate = l.HourlyRateOverride ?? workspace.DefaultLaborHourlyRate;
            return rate * (l.Minutes / 60m) * buildQuantity;
        });
        foreach (var step in laborSteps)
        {
            var rate = step.HourlyRateOverride ?? workspace.DefaultLaborHourlyRate;
            var stepCost = rate * step.Minutes / 60m * buildQuantity;
            lines.Add(new CostLineItemDto(step.Name, "Labor", step.Minutes * buildQuantity, "min", rate / 60m, stepCost, null));
        }

        var consumableRules = await _db.ConsumableRules
            .Where(c => c.ProductVariantId == variant.Id)
            .ToListAsync();
        decimal consumableCost = 0;
        foreach (var rule in consumableRules)
        {
            var cost = rule.RuleType switch
            {
                ConsumableRuleType.Fixed => rule.Value * buildQuantity,
                ConsumableRuleType.PercentOfMaterial => materialCost * rule.Value / 100m,
                ConsumableRuleType.UsageBased => rule.Value * buildQuantity,
                _ => 0m
            };
            consumableCost += cost;
            lines.Add(new CostLineItemDto(rule.Name, "Consumable", buildQuantity, "ea", cost / buildQuantity, cost, rule.RuleType.ToString()));
        }

        var wasteMargins = await _db.WasteMargins
            .Where(w => w.ProductVariantId == variant.Id)
            .ToListAsync();
        var subtotal = materialCost + printCost + laborCost + consumableCost;
        decimal wasteCost = 0;
        var variantWaste = wasteMargins.FirstOrDefault(w => w.Scope == WasteScope.ProductVariant);
        if (variantWaste is not null)
        {
            wasteCost = subtotal * variantWaste.Percent / 100m;
            lines.Add(new CostLineItemDto("Product waste margin", "Waste", variantWaste.Percent, "%", subtotal, wasteCost, null));
        }

        var total = subtotal + wasteCost;

        if (quoteCurrency != workspaceCurrency)
        {
            total = await _fx.ConvertAsync(total, workspaceCurrency, quoteCurrency);
            materialCost = await _fx.ConvertAsync(materialCost, workspaceCurrency, quoteCurrency);
            laborCost = await _fx.ConvertAsync(laborCost, workspaceCurrency, quoteCurrency);
            printCost = await _fx.ConvertAsync(printCost, workspaceCurrency, quoteCurrency);
            consumableCost = await _fx.ConvertAsync(consumableCost, workspaceCurrency, quoteCurrency);
            wasteCost = await _fx.ConvertAsync(wasteCost, workspaceCurrency, quoteCurrency);

            for (var i = 0; i < lines.Count; i++)
            {
                var line = lines[i];
                var lineCost = await _fx.ConvertAsync(line.LineCost, workspaceCurrency, quoteCurrency);
                var unitCost = await _fx.ConvertAsync(line.UnitCost, workspaceCurrency, quoteCurrency);
                lines[i] = line with { UnitCost = unitCost, LineCost = lineCost };
            }
        }

        var costPerUnit = buildQuantity > 0 ? total / buildQuantity : total;

        return new CostBreakdownDto(
            config.Id,
            config.Name,
            quoteCurrency,
            buildQuantity,
            costPerUnit,
            total,
            materialCost,
            laborCost,
            printCost,
            consumableCost,
            wasteCost,
            lines);
    }

    private async Task<(decimal Material, decimal Print)> ExpandNodesAsync(
        List<BomNode> nodes,
        Dictionary<Guid, ConfigurationLine> configLines,
        Workspace workspace,
        string workspaceCurrency,
        decimal buildQuantity,
        List<CostLineItemDto> lines)
    {
        decimal materialCost = 0, printCost = 0;

        foreach (var node in nodes.OrderBy(n => n.SortOrder))
        {
            configLines.TryGetValue(node.Id, out var overrideLine);
            if (overrideLine?.Include == false) continue;
            if (node.IsOptional && overrideLine?.Include != true) continue;

            var qty = overrideLine?.QuantityOverride ?? node.Quantity;

            if (node.LineType == BomLineType.Subassembly && node.SubassemblyId.HasValue)
            {
                var subNodes = await LoadBomTreeAsync(BomOwnerType.Subassembly, node.SubassemblyId.Value);
                var sub = await ExpandNodesAsync(subNodes, configLines, workspace, workspaceCurrency, buildQuantity, lines);
                materialCost += sub.Material;
                printCost += sub.Print;
                continue;
            }

            if (node.LineType == BomLineType.PurchasedPart && node.PurchasedPartId.HasValue)
            {
                var purchasedPart = await _db.PurchasedParts
                    .Include(p => p.Listings)
                    .ThenInclude(l => l.PriceTiers)
                    .FirstOrDefaultAsync(p => p.Id == node.PurchasedPartId.Value);
                if (purchasedPart is null) continue;

                var purchasedListing = purchasedPart.Listings.FirstOrDefault(l => l.IsDefault) ?? purchasedPart.Listings.FirstOrDefault();
                if (purchasedListing is null) continue;

                var orderQty = buildQuantity * qty;
                var (unitPrice, tierNote) = ListingPriceTierResolver.ResolvePurchasedPartUnitPrice(purchasedListing, orderQty);
                if (!string.Equals(purchasedListing.Currency, workspaceCurrency, StringComparison.OrdinalIgnoreCase))
                {
                    unitPrice = await _fx.ConvertAsync(unitPrice, purchasedListing.Currency, workspaceCurrency);
                }
                var shipping = purchasedListing.ShippingCost;
                if (!string.Equals(purchasedListing.Currency, workspaceCurrency, StringComparison.OrdinalIgnoreCase))
                {
                    shipping = await _fx.ConvertAsync(shipping, purchasedListing.Currency, workspaceCurrency);
                }
                var lineCost = unitPrice * orderQty + shipping;
                materialCost += lineCost;
                var notes = tierNote is null
                    ? purchasedListing.SupplierName
                    : $"{purchasedListing.SupplierName} ({tierNote})";
                lines.Add(new CostLineItemDto(
                    purchasedPart.Name, "Material", orderQty, purchasedPart.Unit, unitPrice, lineCost, notes));
                printCost += await AddPrintJobCostAsync(node, workspace, buildQuantity, qty, lines);
                continue;
            }

            if (node.LineType == BomLineType.ManufacturedPart && node.ManufacturedPartId.HasValue)
            {
                var mfgPart = await _db.ManufacturedParts.FirstOrDefaultAsync(p => p.Id == node.ManufacturedPartId.Value);
                if (mfgPart is null) continue;

                var usages = await _db.MaterialUsages
                    .Include(u => u.Material)
                    .Where(u => u.ManufacturedPartId == mfgPart.Id)
                    .ToListAsync();

                decimal partLineCost = 0;
                foreach (var usage in usages)
                {
                    if (usage.MaterialId is null) continue;
                    var material = await _db.Materials
                        .Include(m => m.Listings)
                        .FirstOrDefaultAsync(m => m.Id == usage.MaterialId.Value);
                    if (material is null) continue;
                    var materialListing = material.Listings.FirstOrDefault(l => l.IsDefault) ?? material.Listings.FirstOrDefault();
                    if (materialListing is null) continue;
                    var policy = usage.CostPolicyOverride ?? MaterialCostPolicy.ProportionalUsage;
                    var usageAmount = usage.Amount * qty * buildQuantity;
                    var lineCost = CalculateMaterialCostForListing(policy, materialListing, usageAmount, usage.Unit, material.Unit);
                    if (!string.Equals(materialListing.Currency, workspaceCurrency, StringComparison.OrdinalIgnoreCase))
                    {
                        lineCost = await _fx.ConvertAsync(lineCost, materialListing.Currency, workspaceCurrency);
                    }
                    partLineCost += lineCost;
                    lines.Add(new CostLineItemDto(
                        $"{mfgPart.Name} · {material.Name}",
                        "Material",
                        usageAmount,
                        usage.Unit,
                        usageAmount > 0 ? lineCost / usageAmount : lineCost,
                        lineCost,
                        $"{materialListing.SupplierName} ({policy})"));
                }

                var machineUsages = await _db.ManufacturedPartMachineUsages
                    .Include(u => u.MachineProfile)
                    .Where(u => u.ManufacturedPartId == mfgPart.Id)
                    .ToListAsync();

                foreach (var machineUsage in machineUsages)
                {
                    var machine = machineUsage.MachineProfile;
                    var (costPerBuild, runMinutes) = CalculateMachineRunCost(
                        machine, workspace, machineUsage.DurationMinutes);
                    var totalMachine = costPerBuild * qty * buildQuantity;
                    var totalMinutes = runMinutes * qty * buildQuantity;
                    printCost += totalMachine;
                    lines.Add(new CostLineItemDto(
                        $"{mfgPart.Name} · {machine.Name}",
                        "Print",
                        totalMinutes,
                        "min",
                        totalMinutes > 0 ? totalMachine / totalMinutes : totalMachine,
                        totalMachine,
                        "Machine time (electricity + hourly rate)"));
                }

                materialCost += partLineCost;
                printCost += await AddPrintJobCostAsync(node, workspace, buildQuantity, qty, lines);
                continue;
            }
        }

        return (materialCost, printCost);
    }

    private async Task<decimal> AddPrintJobCostAsync(
        BomNode node,
        Workspace workspace,
        decimal buildQuantity,
        decimal bomQty,
        List<CostLineItemDto> lines)
    {
        if (node.PrintJobCost is null) return 0;

        var machine = await _db.MachineProfiles.FindAsync(node.PrintJobCost.MachineProfileId);
        if (machine is null) return 0;

        var (costPerBuild, runMinutes) = CalculateMachineRunCost(
            machine, workspace, node.PrintJobCost.DurationMinutes);
        var totalPrint = costPerBuild * buildQuantity * bomQty;
        var printMinutes = runMinutes * buildQuantity * bomQty;
        lines.Add(new CostLineItemDto(
            $"Print: {machine.Name}", "Print", printMinutes, "min",
            totalPrint / Math.Max(printMinutes, 1), totalPrint, null));
        return totalPrint;
    }

    private static decimal CalculateMaterialCostForListing(
        MaterialCostPolicy policy,
        MaterialListing listing,
        decimal amountUsed,
        string amountUnit,
        string listingUnit)
    {
        var totalPackUnits = Math.Max(1m, listing.PackCount) * Math.Max(1m, listing.UnitsPerPack);
        var listingTotalCost = listing.Price + listing.ShippingCost;
        var normalizedAmount = NormalizeAmount(amountUsed, amountUnit, listingUnit);
        if (normalizedAmount <= 0) return 0;
        if (policy == MaterialCostPolicy.FullPackPerBuild)
        {
            var packsNeeded = (decimal)Math.Ceiling(normalizedAmount / totalPackUnits);
            return packsNeeded * listingTotalCost;
        }
        return (listingTotalCost / totalPackUnits) * normalizedAmount;
    }

    private static (decimal CostPerBuild, decimal DurationMinutes) CalculateMachineRunCost(
        MachineProfile machine,
        Workspace workspace,
        decimal durationMinutes)
    {
        var hours = durationMinutes / 60m;
        var electricityKwh = machine.PowerWatts / 1000m * hours;
        var elecCost = electricityKwh * workspace.ElectricityRatePerKwh;
        var machineCost = (machine.CostPerHour ?? 0) * hours;
        return (elecCost + machineCost, durationMinutes);
    }

    private static decimal NormalizeAmount(decimal amount, string sourceUnit, string targetUnit)
    {
        var from = sourceUnit.Trim().ToLowerInvariant();
        var to = targetUnit.Trim().ToLowerInvariant();
        if (from == to) return amount;
        if (from == "kg" && to == "g") return amount * 1000m;
        if (from == "g" && to == "kg") return amount / 1000m;
        return amount;
    }

    private async Task<List<BomNode>> LoadBomTreeAsync(BomOwnerType ownerType, Guid ownerId)
    {
        var all = await _db.BomNodes
            .Include(n => n.PurchasedPart)
            .Include(n => n.ManufacturedPart)
            .Include(n => n.Subassembly)
            .Include(n => n.MaterialUsages)
            .Include(n => n.PrintJobCost)
            .Where(n => n.OwnerType == ownerType && n.OwnerId == ownerId)
            .ToListAsync();

        return all.Where(n => n.ParentId is null).OrderBy(n => n.SortOrder).ToList();
    }

    private static List<BomNode> MergeTrees(List<BomNode> product, List<BomNode> variant)
        => product.Concat(variant).OrderBy(n => n.SortOrder).ToList();
}
