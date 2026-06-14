export interface AuthResponse {
  accessToken: string
  refreshToken: string
  userId: string
  email: string
  displayName: string
  workspaceId: string
  role: string
}

export interface Workspace {
  id: string
  name: string
  currency: string
  electricityRatePerKwh: number
  defaultLaborHourlyRate: number
}

export interface Product {
  id: string
  name: string
  description?: string
  variantCount: number
}

export interface ProductVariant {
  id: string
  productId: string
  name: string
  sku?: string
  defaultConfigurationId?: string
}

export interface Subassembly {
  id: string
  name: string
  description?: string
}

export interface PurchasedPart {
  id: string
  name: string
  description?: string
  unit: string
  sku?: string
  listingCount: number
}

export interface PurchasedPartListingPriceTier {
  id: string
  minOrderQuantity: number
  unitPrice: number
  label?: string
}

export interface PurchasedPartListing {
  id: string
  purchasedPartId: string
  supplierName: string
  url?: string
  price: number
  currency: string
  quantity: number
  shippingCost: number
  isDefault: boolean
  effectiveUnitCost: number
  priceTiers: PurchasedPartListingPriceTier[]
}

export interface ManufacturedPart {
  id: string
  name: string
  description?: string
  unit: string
}

export interface ManufacturedPartMaterialUsage {
  id: string
  manufacturedPartId: string
  materialId: string
  amount: number
  unit: string
  costPolicyOverride?: 'ProportionalUsage' | 'FullPackPerBuild'
}

export interface ManufacturedPartMachineUsage {
  id: string
  manufacturedPartId: string
  machineProfileId: string
  machineName: string
  durationMinutes: number
}

export interface Material {
  id: string
  name: string
  unit: string
  notes?: string
  listingCount: number
}

export interface MaterialListing {
  id: string
  materialId: string
  supplierName: string
  url?: string
  price: number
  shippingCost: number
  currency: string
  packCount: number
  unitsPerPack: number
  minimumOrderQuantity?: number
  priceBreakLabel?: string
  isDefault: boolean
  effectiveUnitCost: number
}

export interface BomNode {
  id: string
  parentId?: string
  lineType: string
  sourcingType: 'Purchased' | 'InHouse'
  purchasedPartId?: string
  purchasedPartName?: string
  manufacturedPartId?: string
  manufacturedPartName?: string
  subassemblyId?: string
  subassemblyName?: string
  quantity: number
  unit: string
  isOptional: boolean
  sortOrder: number
  notes?: string
  children: BomNode[]
}

export interface ProductionConfiguration {
  id: string
  productId: string
  variantId?: string
  name: string
  description?: string
  buildQuantity: number
  sortOrder: number
  lineCount: number
}

export interface CostBreakdown {
  configurationId: string
  configurationName: string
  currency: string
  buildQuantity: number
  costPerUnit: number
  totalCost: number
  materialCost: number
  laborCost: number
  printCost: number
  consumableCost: number
  wasteCost: number
  lines: { name: string; category: string; quantity: number; unit: string; unitCost: number; lineCost: number; notes?: string }[]
}

export interface CompareResult {
  variantId: string
  variantName: string
  configurations: CostBreakdown[]
}

export interface CostMatrixCell {
  buildQuantity: number
  totalCost: number
  costPerUnit: number
}

export interface CostMatrixVariantRow {
  variantId: string
  variantName: string
  configurationId: string
  configurationName: string
  cells: CostMatrixCell[]
}

export interface ProductCostMatrix {
  currency: string
  minQuantity: number
  maxQuantity: number
  variants: CostMatrixVariantRow[]
}

export interface MachineProfile {
  id: string
  name: string
  powerWatts: number
  costPerHour?: number
  notes?: string
}

export interface LaborStep {
  id: string
  name: string
  minutes: number
  hourlyRateOverride?: number
  sortOrder: number
}
