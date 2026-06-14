namespace BOMCraft.Api.DTOs;



public record PurchasedPartDto(Guid Id, string Name, string? Description, string Unit, string? Sku, int ListingCount);

public record CreatePurchasedPartRequest(string Name, string? Description, string Unit, string? Sku);

public record UpdatePurchasedPartRequest(string Name, string? Description, string Unit, string? Sku);

public record PurchasedPartListingPriceTierDto(

    Guid Id, decimal MinOrderQuantity, decimal UnitPrice, string? Label);



public record UpsertPurchasedPartListingPriceTierRequest(

    decimal MinOrderQuantity, decimal UnitPrice, string? Label);



public record PurchasedPartListingDto(

    Guid Id, Guid PurchasedPartId, string SupplierName, string? Url, decimal Price, string Currency,

    decimal Quantity, decimal ShippingCost, bool IsDefault, decimal EffectiveUnitCost,

    List<PurchasedPartListingPriceTierDto> PriceTiers);

public record UpsertPurchasedPartListingRequest(

    string SupplierName, string? Url, decimal Price, string Currency, decimal Quantity, decimal ShippingCost, bool IsDefault,

    List<UpsertPurchasedPartListingPriceTierRequest>? PriceTiers);



public record ManufacturedPartDto(Guid Id, string Name, string? Description, string Unit);

public record CreateManufacturedPartRequest(string Name, string? Description, string Unit);

public record MaterialDto(Guid Id, string Name, string Unit, string? Notes, int ListingCount);

public record CreateMaterialRequest(string Name, string Unit, string? Notes);

public record UpdateMaterialRequest(string Name, string Unit, string? Notes);

public record MaterialListingDto(

    Guid Id, Guid MaterialId, string SupplierName, string? Url, decimal Price, decimal ShippingCost, string Currency,

    decimal PackCount, decimal UnitsPerPack, int? MinimumOrderQuantity, string? PriceBreakLabel, bool IsDefault, decimal EffectiveUnitCost);

public record UpsertMaterialListingRequest(

    string SupplierName, string? Url, decimal Price, decimal ShippingCost, string Currency,

    decimal PackCount, decimal UnitsPerPack, int? MinimumOrderQuantity, string? PriceBreakLabel, bool IsDefault);



public record ProductDto(Guid Id, string Name, string? Description, int VariantCount);

public record CreateProductRequest(string Name, string? Description);

public record ProductVariantDto(Guid Id, Guid ProductId, string Name, string? Sku, Guid? DefaultConfigurationId);

public record CreateVariantRequest(string Name, string? Sku);

public record UpdateVariantRequest(string Name, string? Sku, Guid? DefaultConfigurationId);



public record SubassemblyDto(Guid Id, string Name, string? Description);

public record CreateSubassemblyRequest(string Name, string? Description);



public record BomNodeDto(

    Guid Id, Guid? ParentId, string LineType,

    Guid? PurchasedPartId, string? PurchasedPartName,

    Guid? ManufacturedPartId, string? ManufacturedPartName,

    Guid? SubassemblyId, string? SubassemblyName, decimal Quantity, string Unit, string SourcingType,

    decimal? MaterialAmount, string? MaterialUnit, string? MaterialCostPolicyOverride,

    bool IsOptional, int SortOrder, string? Notes, List<BomNodeDto> Children);



public record CreateBomNodeRequest(

    string OwnerType, Guid OwnerId, Guid? ParentId, string LineType,

    Guid? PurchasedPartId, Guid? ManufacturedPartId, Guid? SubassemblyId, decimal Quantity, string Unit, string? SourcingType,

    bool IsOptional, int SortOrder, string? Notes);



public record UpdateBomNodeRequest(decimal Quantity, string Unit, string? SourcingType, bool IsOptional, int SortOrder, string? Notes);

