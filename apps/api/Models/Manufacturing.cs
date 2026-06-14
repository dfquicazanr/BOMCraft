namespace BOMCraft.Api.Models;

public class MachineProfile : IWorkspaceEntity
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid WorkspaceId { get; set; }
    public string Name { get; set; } = string.Empty;
    public decimal PowerWatts { get; set; }
    public decimal? CostPerHour { get; set; }
    public string? Notes { get; set; }
}

public class MaterialUsage
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid? BomNodeId { get; set; }
    public BomNode? BomNode { get; set; }
    public Guid? ManufacturedPartId { get; set; }
    public ManufacturedPart? ManufacturedPart { get; set; }
    public Guid? MaterialId { get; set; }
    public Material? Material { get; set; }
    public decimal Amount { get; set; }
    public string Unit { get; set; } = "g";
    public MaterialCostPolicy? CostPolicyOverride { get; set; }
}

public class PrintJobCost
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid BomNodeId { get; set; }
    public BomNode BomNode { get; set; } = null!;
    public Guid MachineProfileId { get; set; }
    public MachineProfile MachineProfile { get; set; } = null!;
    public decimal DurationMinutes { get; set; }
}

public class ManufacturedPartMachineUsage
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid ManufacturedPartId { get; set; }
    public ManufacturedPart ManufacturedPart { get; set; } = null!;
    public Guid MachineProfileId { get; set; }
    public MachineProfile MachineProfile { get; set; } = null!;
    public decimal DurationMinutes { get; set; }
}

public class LaborStep
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid ProductVariantId { get; set; }
    public ProductVariant Variant { get; set; } = null!;
    public string Name { get; set; } = string.Empty;
    public decimal Minutes { get; set; }
    public decimal? HourlyRateOverride { get; set; }
    public int SortOrder { get; set; }
}

public class ConsumableRule : IWorkspaceEntity
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid WorkspaceId { get; set; }
    public Guid ProductVariantId { get; set; }
    public ProductVariant Variant { get; set; } = null!;
    public Guid? BomNodeId { get; set; }
    public BomNode? BomNode { get; set; }
    public string Name { get; set; } = string.Empty;
    public ConsumableRuleType RuleType { get; set; }
    public decimal Value { get; set; }
}

public class WasteMargin : IWorkspaceEntity
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid WorkspaceId { get; set; }
    public WasteScope Scope { get; set; }
    public Guid ProductVariantId { get; set; }
    public ProductVariant Variant { get; set; } = null!;
    public Guid? BomNodeId { get; set; }
    public BomNode? BomNode { get; set; }
    public decimal Percent { get; set; }
}
