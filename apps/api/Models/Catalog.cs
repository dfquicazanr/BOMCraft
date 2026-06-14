namespace BOMCraft.Api.Models;

public interface IWorkspaceEntity
{
    Guid WorkspaceId { get; set; }
}

public class PurchasedPart : IWorkspaceEntity
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid WorkspaceId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string Unit { get; set; } = "unit";
    public string? Sku { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
    public ICollection<PurchasedPartListing> Listings { get; set; } = new List<PurchasedPartListing>();
}

public class PurchasedPartListing
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid PurchasedPartId { get; set; }
    public PurchasedPart PurchasedPart { get; set; } = null!;
    public string SupplierName { get; set; } = string.Empty;
    public string? Url { get; set; }
    public decimal Price { get; set; }
    public decimal ShippingCost { get; set; }
    public decimal Quantity { get; set; } = 1;
    public string Currency { get; set; } = "USD";
    public bool IsDefault { get; set; }
    public ICollection<PurchasedPartListingPriceTier> PriceTiers { get; set; } = new List<PurchasedPartListingPriceTier>();
}

public class PurchasedPartListingPriceTier
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid PurchasedPartListingId { get; set; }
    public PurchasedPartListing Listing { get; set; } = null!;
    public decimal MinOrderQuantity { get; set; } = 1;
    public decimal UnitPrice { get; set; }
    public string? Label { get; set; }
    public int SortOrder { get; set; }
}

public class ManufacturedPart : IWorkspaceEntity
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid WorkspaceId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string Unit { get; set; } = "unit";
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
}

public class Material : IWorkspaceEntity
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid WorkspaceId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Unit { get; set; } = "g";
    public string? Notes { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public ICollection<MaterialListing> Listings { get; set; } = new List<MaterialListing>();
}

public class MaterialListing
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid MaterialId { get; set; }
    public Material Material { get; set; } = null!;
    public string SupplierName { get; set; } = string.Empty;
    public string? Url { get; set; }
    public decimal Price { get; set; }
    public decimal ShippingCost { get; set; }
    public decimal PackCount { get; set; } = 1;
    public decimal UnitsPerPack { get; set; } = 1;
    public int? MinimumOrderQuantity { get; set; }
    public string Currency { get; set; } = "USD";
    public string? PriceBreakLabel { get; set; }
    public bool IsDefault { get; set; }
}

public class Product : IWorkspaceEntity
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid WorkspaceId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
    public ICollection<ProductVariant> Variants { get; set; } = new List<ProductVariant>();
}

public class ProductVariant
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid ProductId { get; set; }
    public Product Product { get; set; } = null!;
    public string Name { get; set; } = string.Empty;
    public string? Sku { get; set; }
    public Guid? DefaultConfigurationId { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}

public class Subassembly : IWorkspaceEntity
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid WorkspaceId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}

public class BomNode : IWorkspaceEntity
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid WorkspaceId { get; set; }
    public Guid? ParentId { get; set; }
    public BomNode? Parent { get; set; }
    public ICollection<BomNode> Children { get; set; } = new List<BomNode>();
    public BomOwnerType OwnerType { get; set; }
    public Guid OwnerId { get; set; }
    public BomLineType LineType { get; set; }
    public Guid? PurchasedPartId { get; set; }
    public PurchasedPart? PurchasedPart { get; set; }
    public Guid? ManufacturedPartId { get; set; }
    public ManufacturedPart? ManufacturedPart { get; set; }
    public Guid? SubassemblyId { get; set; }
    public Subassembly? Subassembly { get; set; }
    public decimal Quantity { get; set; } = 1;
    public string Unit { get; set; } = "unit";
    public SourcingType SourcingType { get; set; } = SourcingType.Purchased;
    public bool IsOptional { get; set; }
    public int SortOrder { get; set; }
    public string? Notes { get; set; }
    public ICollection<MaterialUsage> MaterialUsages { get; set; } = new List<MaterialUsage>();
    public PrintJobCost? PrintJobCost { get; set; }
}
