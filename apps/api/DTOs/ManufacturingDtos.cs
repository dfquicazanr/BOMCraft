namespace BOMCraft.Api.DTOs;

public record MachineProfileDto(Guid Id, string Name, decimal PowerWatts, decimal? CostPerHour, string? Notes);
public record CreateMachineProfileRequest(string Name, decimal PowerWatts, decimal? CostPerHour, string? Notes);
public record UpdateMachineProfileRequest(string Name, decimal PowerWatts, decimal? CostPerHour, string? Notes);

public record MaterialUsageDto(Guid Id, Guid BomNodeId, decimal Amount, string Unit, string? CostPolicyOverride);
public record UpsertMaterialUsageRequest(decimal Amount, string Unit, string? CostPolicyOverride);
public record ManufacturedPartMaterialUsageDto(Guid Id, Guid ManufacturedPartId, Guid MaterialId, decimal Amount, string Unit, string? CostPolicyOverride);
public record UpsertManufacturedPartMaterialUsageRequest(Guid MaterialId, decimal Amount, string Unit, string? CostPolicyOverride);

public record ManufacturedPartMachineUsageDto(
    Guid Id, Guid ManufacturedPartId, Guid MachineProfileId, string MachineName, decimal DurationMinutes);
public record UpsertManufacturedPartMachineUsageRequest(Guid MachineProfileId, decimal DurationMinutes);

public record PrintJobCostDto(Guid Id, Guid BomNodeId, Guid MachineProfileId, string MachineName, decimal DurationMinutes);
public record UpsertPrintJobRequest(Guid MachineProfileId, decimal DurationMinutes);

public record LaborStepDto(Guid Id, string Name, decimal Minutes, decimal? HourlyRateOverride, int SortOrder);
public record UpsertLaborStepRequest(string Name, decimal Minutes, decimal? HourlyRateOverride, int SortOrder);

public record ConsumableRuleDto(Guid Id, Guid ProductVariantId, Guid? BomNodeId, string Name, string RuleType, decimal Value);
public record UpsertConsumableRuleRequest(Guid? BomNodeId, string Name, string RuleType, decimal Value);

public record WasteMarginDto(Guid Id, string Scope, Guid? BomNodeId, decimal Percent);
public record UpsertWasteMarginRequest(string Scope, Guid? BomNodeId, decimal Percent);

public record WorkspaceSettingsDto(decimal ElectricityRatePerKwh, string Currency, decimal DefaultLaborHourlyRate);
public record UpdateWorkspaceSettingsRequest(decimal ElectricityRatePerKwh, string Currency, decimal DefaultLaborHourlyRate);
