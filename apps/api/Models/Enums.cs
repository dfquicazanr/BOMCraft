namespace BOMCraft.Api.Models;

public enum WorkspaceRole
{
    Viewer = 0,
    Editor = 1,
    Manager = 2,
    Admin = 3
}

public enum BomOwnerType
{
    Product = 0,
    Variant = 1,
    Subassembly = 2
}

public enum BomLineType
{
    Subassembly = 0,
    PurchasedPart = 1,
    ManufacturedPart = 2
}

public enum SourcingType
{
    Purchased = 0,
    InHouse = 1
}

public enum MaterialCostPolicy
{
    ProportionalUsage = 0,
    FullPackPerBuild = 1
}

public enum ConsumableRuleType
{
    Fixed = 0,
    PercentOfMaterial = 1,
    UsageBased = 2
}

public enum WasteScope
{
    ProductVariant = 0,
    BomLine = 1
}
