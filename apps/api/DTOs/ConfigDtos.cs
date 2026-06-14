namespace BOMCraft.Api.DTOs;

public record ProductionConfigurationDto(
    Guid Id, Guid ProductId, Guid? VariantId, string Name, string? Description, decimal BuildQuantity, int SortOrder, int LineCount);

public record CreateConfigurationRequest(Guid ProductId, Guid? VariantId, string Name, string? Description, decimal BuildQuantity = 1);
public record UpdateConfigurationRequest(string Name, string? Description, decimal BuildQuantity = 1);

public record ConfigurationLineDto(
    Guid Id, Guid BomNodeId, bool? Include, decimal? QuantityOverride);

public record UpsertConfigurationLineRequest(
    Guid BomNodeId, bool? Include, decimal? QuantityOverride);

public record CompareConfigurationsRequest(Guid VariantId, List<Guid> ConfigurationIds, string? TargetCurrency = null);

public record CostBreakdownDto(
    Guid ConfigurationId,
    string ConfigurationName,
    string Currency,
    decimal BuildQuantity,
    decimal CostPerUnit,
    decimal TotalCost,
    decimal MaterialCost,
    decimal LaborCost,
    decimal PrintCost,
    decimal ConsumableCost,
    decimal WasteCost,
    List<CostLineItemDto> Lines);

public record CostLineItemDto(
    string Name, string Category, decimal Quantity, string Unit,
    decimal UnitCost, decimal LineCost, string? Notes);

public record CompareResultDto(Guid VariantId, string VariantName, List<CostBreakdownDto> Configurations);

public record CostMatrixCellDto(decimal BuildQuantity, decimal TotalCost, decimal CostPerUnit);

public record CostMatrixVariantRowDto(
    Guid VariantId,
    string VariantName,
    Guid ConfigurationId,
    string ConfigurationName,
    List<CostMatrixCellDto> Cells);

public record ProductCostMatrixDto(
    string Currency,
    int MinQuantity,
    int MaxQuantity,
    List<CostMatrixVariantRowDto> Variants);
