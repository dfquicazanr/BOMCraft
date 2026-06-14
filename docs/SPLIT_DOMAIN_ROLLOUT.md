# Split Domain Rollout Checklist

## Phase 1: Additive migration
- [x] Add `PurchasedPart`, `ManufacturedPart`, `Material`, and listing tables.
- [x] Add nullable `BomNode.PurchasedPartId` and `BomNode.ManufacturedPartId`.
- [x] Keep existing `Component` references for compatibility.
- [x] Backfill new tables and BOM references from existing component data.

## Phase 2: Dual read/write
- [x] API exposes new CRUD endpoints for purchased/manufactured/material entities.
- [x] BOM API accepts new typed references while still carrying `ComponentId`.
- [x] Cost engine supports old `Component` path and new typed line paths.
- [ ] Add UI listing editors for purchased part and material pages.
- [ ] Add manufactured-part process editors for print/labor/consumable defaults.

## Phase 3: Cutover
- [ ] Migrate all active BOM lines to new typed references.
- [ ] Stop writing new `Component`-based BOM lines.
- [ ] Mark old component sourcing flags as deprecated in API responses.
- [ ] Add migration to remove old BOM `ComponentId` path after data validation.

## Validation gates
- [x] API builds and tests pass.
- [x] Web app builds.
- [ ] Manual QA on mixed old/new BOM scenarios in staging.
