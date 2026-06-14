import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { useState } from 'react'
import { FormDialog } from '../components/FormDialog'
import { api } from '../lib/api'
import { formatCurrency, formatUnitCost } from '../lib/currency'
import type { Material, MaterialListing } from '../lib/types'

interface ListingFormState {
  supplierName: string
  currency: 'USD' | 'COP'
  url: string
  price: string
  shippingCost: string
  packCount: string
  unitsPerPack: string
  minimumOrderQuantity: string
  priceBreakLabel: string
  isDefault: boolean
}

function listingToForm(l: MaterialListing): ListingFormState {
  return {
    supplierName: l.supplierName,
    currency: l.currency === 'COP' ? 'COP' : 'USD',
    url: l.url ?? '',
    price: `${l.price}`,
    shippingCost: `${l.shippingCost}`,
    packCount: `${l.packCount}`,
    unitsPerPack: `${l.unitsPerPack}`,
    minimumOrderQuantity: l.minimumOrderQuantity != null ? `${l.minimumOrderQuantity}` : '',
    priceBreakLabel: l.priceBreakLabel ?? '',
    isDefault: l.isDefault,
  }
}

const emptyListingForm: ListingFormState = {
  supplierName: '',
  currency: 'USD',
  url: '',
  price: '',
  shippingCost: '0',
  packCount: '1',
  unitsPerPack: '1000',
  minimumOrderQuantity: '',
  priceBreakLabel: '',
  isDefault: true,
}

export function MaterialsPage() {
  const qc = useQueryClient()
  const [form, setForm] = useState({ name: '', unit: 'g', notes: '' })
  const [expandedId, setExpandedId] = useState<string | null>(null)
  const [listingForm, setListingForm] = useState<ListingFormState>(emptyListingForm)

  const { data: materials } = useQuery({
    queryKey: ['materials'],
    queryFn: () => api.get<Material[]>('/materials').then((r) => r.data),
  })

  const create = useMutation({
    mutationFn: () =>
      api.post('/materials', {
        name: form.name,
        unit: form.unit,
        notes: form.notes || null,
      }),
    onSuccess: () => {
      setForm({ name: '', unit: 'g', notes: '' })
      qc.invalidateQueries({ queryKey: ['materials'] })
    },
  })
  const remove = useMutation({
    mutationFn: (id: string) => api.delete(`/materials/${id}`),
    onSuccess: () => qc.invalidateQueries({ queryKey: ['materials'] }),
  })
  const addListing = useMutation({
    mutationFn: (materialId: string) =>
      api.post(`/materials/${materialId}/listings`, {
        supplierName: listingForm.supplierName,
        url: listingForm.url || null,
        currency: listingForm.currency,
        price: Number(listingForm.price),
        shippingCost: Number(listingForm.shippingCost || 0),
        currency: 'USD',
        packCount: Number(listingForm.packCount || 1),
        unitsPerPack: Number(listingForm.unitsPerPack || 1),
        minimumOrderQuantity: listingForm.minimumOrderQuantity
          ? Number(listingForm.minimumOrderQuantity)
          : null,
        priceBreakLabel: listingForm.priceBreakLabel || null,
        isDefault: listingForm.isDefault,
      }),
    onSuccess: () => {
      if (expandedId) {
        qc.invalidateQueries({ queryKey: ['material-listings', expandedId] })
        qc.invalidateQueries({ queryKey: ['materials'] })
      }
      setListingForm(emptyListingForm)
    },
  })

  return (
    <div className="space-y-6">
      <div>
        <h1 className="text-2xl font-bold">Materials</h1>
        <p className="text-sm text-slate-400 mt-1">
          Raw stock used by manufactured parts. Each material can have one or more supplier listings,
          including bundle pricing (e.g. 4 × 1kg PLA rolls).
        </p>
      </div>

      <form
        className="grid grid-cols-1 md:grid-cols-4 gap-3 p-4 bg-slate-900 border border-slate-800 rounded-xl"
        onSubmit={(e) => {
          e.preventDefault()
          create.mutate()
        }}
      >
        <LabeledField label="Material name" className="md:col-span-2">
          <input
            value={form.name}
            onChange={(e) => setForm({ ...form, name: e.target.value })}
            placeholder="e.g. PLA Matte Black"
            className="w-full px-3 py-2 bg-slate-800 border border-slate-700 rounded-lg"
            required
          />
        </LabeledField>
        <LabeledField label="Stock unit">
          <select
            value={form.unit}
            onChange={(e) => setForm({ ...form, unit: e.target.value })}
            className="w-full px-3 py-2 bg-slate-800 border border-slate-700 rounded-lg"
          >
            <option value="g">grams (g)</option>
            <option value="kg">kilograms (kg)</option>
            <option value="ml">milliliters (ml)</option>
            <option value="l">liters (l)</option>
            <option value="unit">unit</option>
          </select>
        </LabeledField>
        <LabeledField label=" " className="self-end">
          <button
            type="submit"
            className="w-full px-4 py-2 bg-amber-500 text-slate-900 rounded-lg font-semibold"
          >
            Add material
          </button>
        </LabeledField>
        <LabeledField label="Notes (optional)" className="md:col-span-4">
          <input
            value={form.notes}
            onChange={(e) => setForm({ ...form, notes: e.target.value })}
            placeholder="e.g. matte finish, 1.75mm filament"
            className="w-full px-3 py-2 bg-slate-800 border border-slate-700 rounded-lg"
          />
        </LabeledField>
      </form>

      <ul className="space-y-3">
        {materials?.map((m) => (
          <MaterialCard
            key={m.id}
            material={m}
            expanded={expandedId === m.id}
            onToggle={() => setExpandedId((prev) => (prev === m.id ? null : m.id))}
            onDelete={() => remove.mutate(m.id)}
            listingForm={listingForm}
            setListingForm={setListingForm}
            onAddListing={() => addListing.mutate(m.id)}
          />
        ))}
        {materials?.length === 0 && (
          <p className="text-sm text-slate-500">No materials yet. Add PLA, PETG, resin, etc. above.</p>
        )}
      </ul>
    </div>
  )
}

function MaterialCard({
  material,
  expanded,
  onToggle,
  onDelete,
  listingForm,
  setListingForm,
  onAddListing,
}: {
  material: Material
  expanded: boolean
  onToggle: () => void
  onDelete: () => void
  listingForm: ListingFormState
  setListingForm: (next: ListingFormState) => void
  onAddListing: () => void
}) {
  const qc = useQueryClient()
  const [editingListing, setEditingListing] = useState<MaterialListing | null>(null)
  const [editForm, setEditForm] = useState<ListingFormState>(emptyListingForm)
  const { data: listings } = useQuery({
    queryKey: ['material-listings', material.id],
    queryFn: () =>
      api.get<MaterialListing[]>(`/materials/${material.id}/listings`).then((r) => r.data),
    enabled: expanded,
  })

  const removeListing = useMutation({
    mutationFn: (listingId: string) => api.delete(`/materials/listings/${listingId}`),
    onSuccess: () => {
      qc.invalidateQueries({ queryKey: ['material-listings', material.id] })
      qc.invalidateQueries({ queryKey: ['materials'] })
    },
  })
  const updateListing = useMutation({
    mutationFn: ({ listingId, form }: { listingId: string; form: ListingFormState }) =>
      api.put(`/materials/listings/${listingId}`, {
        supplierName: form.supplierName,
        url: form.url || null,
        price: Number(form.price),
        shippingCost: Number(form.shippingCost || 0),
        currency: form.currency,
        packCount: Number(form.packCount || 1),
        unitsPerPack: Number(form.unitsPerPack || 1),
        minimumOrderQuantity: form.minimumOrderQuantity ? Number(form.minimumOrderQuantity) : null,
        priceBreakLabel: form.priceBreakLabel || null,
        isDefault: form.isDefault,
      }),
    onSuccess: () => {
      qc.invalidateQueries({ queryKey: ['material-listings', material.id] })
      qc.invalidateQueries({ queryKey: ['materials'] })
      setEditingListing(null)
    },
  })

  return (
    <li className="p-4 bg-slate-900 border border-slate-800 rounded-xl">
      <div className="flex items-center justify-between gap-2">
        <button type="button" onClick={onToggle} className="text-left font-medium">
          {material.name}{' '}
          <span className="text-slate-500 text-sm font-normal">
            ({material.unit}) · {material.listingCount} listing{material.listingCount !== 1 ? 's' : ''}
          </span>{' '}
          {expanded ? '▼' : '▶'}
        </button>
        <button
          type="button"
          onClick={onDelete}
          className="rounded-md border border-red-500/40 bg-red-500/10 px-2.5 py-1 text-xs font-medium text-red-300 hover:bg-red-500/20"
        >
          Delete material
        </button>
      </div>

      {expanded && (
        <div className="mt-4 space-y-4">
          <div>
            <h3 className="text-sm font-semibold text-slate-200 mb-2">Supplier listings</h3>
            {listings?.length ? (
              <ul className="space-y-2">
                {listings.map((l) => {
                  const totalUnits = Math.max(1, l.packCount) * Math.max(1, l.unitsPerPack)
                  return (
                    <li
                      key={l.id}
                      className="p-3 bg-slate-800 border border-slate-700 rounded-lg text-sm flex justify-between gap-3"
                    >
                      <div>
                        <p className="font-medium">
                          {l.supplierName}
                          {l.isDefault && (
                            <span className="ml-2 text-xs text-amber-300">default</span>
                          )}
                          {l.priceBreakLabel && (
                            <span className="ml-2 text-xs text-slate-400">· {l.priceBreakLabel}</span>
                          )}
                        </p>
                        <p className="text-slate-400 text-xs mt-1">
                          {formatCurrency(l.price, l.currency)} + {formatCurrency(l.shippingCost, l.currency)} shipping
                          {' · '}{l.packCount} pack × {l.unitsPerPack} {material.unit} = {totalUnits} {material.unit} total
                        </p>
                        <p className="text-amber-300 text-xs mt-1">
                          {formatUnitCost(l.effectiveUnitCost, l.currency, material.unit)}
                        </p>
                      </div>
                      <div className="flex flex-col gap-2 self-start">
                        <button
                          type="button"
                          onClick={() => {
                            setEditingListing(l)
                            setEditForm(listingToForm(l))
                          }}
                          className="rounded-md border border-amber-500/40 bg-amber-500/10 px-2.5 py-1 text-xs font-medium text-amber-300 hover:bg-amber-500/20"
                        >
                          Edit
                        </button>
                        <button
                          type="button"
                          onClick={() => removeListing.mutate(l.id)}
                          className="rounded-md border border-red-500/40 bg-red-500/10 px-2.5 py-1 text-xs font-medium text-red-300 hover:bg-red-500/20"
                        >
                          Delete
                        </button>
                      </div>
                    </li>
                  )
                })}
              </ul>
            ) : (
              <p className="text-xs text-slate-500">No listings yet. Add a supplier offer below.</p>
            )}
          </div>

          <div className="border-t border-slate-800 pt-4">
            <h3 className="text-sm font-semibold text-slate-200 mb-3">Add supplier listing</h3>
            <div className="grid grid-cols-1 md:grid-cols-4 gap-3">
              <LabeledField label="Supplier name" className="md:col-span-2">
                <input
                  value={listingForm.supplierName}
                  onChange={(e) => setListingForm({ ...listingForm, supplierName: e.target.value })}
                  placeholder="e.g. Amazon"
                  className="w-full px-3 py-2 bg-slate-800 border border-slate-700 rounded-lg"
                />
              </LabeledField>
              <LabeledField label="Listing URL (optional)" className="md:col-span-2">
                <input
                  value={listingForm.url}
                  onChange={(e) => setListingForm({ ...listingForm, url: e.target.value })}
                  placeholder="https://..."
                  className="w-full px-3 py-2 bg-slate-800 border border-slate-700 rounded-lg"
                />
              </LabeledField>
              <LabeledField label="Listing currency">
                <select
                  value={listingForm.currency}
                  onChange={(e) =>
                    setListingForm({ ...listingForm, currency: e.target.value as 'USD' | 'COP' })
                  }
                  className="w-full px-3 py-2 bg-slate-800 border border-slate-700 rounded-lg"
                >
                  <option value="USD">USD - US Dollar</option>
                  <option value="COP">COP - Colombian Peso</option>
                </select>
              </LabeledField>
              <LabeledField label={`Price (${listingForm.currency})`}>
                <input
                  type="number"
                  step="0.01"
                  value={listingForm.price}
                  onChange={(e) => setListingForm({ ...listingForm, price: e.target.value })}
                  placeholder="e.g. 89.99"
                  className="w-full px-3 py-2 bg-slate-800 border border-slate-700 rounded-lg"
                />
              </LabeledField>
              <LabeledField label="Shipping cost">
                <input
                  type="number"
                  step="0.01"
                  value={listingForm.shippingCost}
                  onChange={(e) => setListingForm({ ...listingForm, shippingCost: e.target.value })}
                  placeholder="e.g. 0"
                  className="w-full px-3 py-2 bg-slate-800 border border-slate-700 rounded-lg"
                />
              </LabeledField>
              <LabeledField label="Pack count" hint="How many packs/rolls per order">
                <input
                  type="number"
                  step="1"
                  min="1"
                  value={listingForm.packCount}
                  onChange={(e) => setListingForm({ ...listingForm, packCount: e.target.value })}
                  placeholder="e.g. 4"
                  className="w-full px-3 py-2 bg-slate-800 border border-slate-700 rounded-lg"
                />
              </LabeledField>
              <LabeledField label={`Units per pack (${material.unit})`} hint="e.g. 1000 g per roll">
                <input
                  type="number"
                  step="0.01"
                  value={listingForm.unitsPerPack}
                  onChange={(e) => setListingForm({ ...listingForm, unitsPerPack: e.target.value })}
                  placeholder="e.g. 1000"
                  className="w-full px-3 py-2 bg-slate-800 border border-slate-700 rounded-lg"
                />
              </LabeledField>
              <LabeledField label="Minimum order qty (optional)">
                <input
                  type="number"
                  step="1"
                  min="1"
                  value={listingForm.minimumOrderQuantity}
                  onChange={(e) =>
                    setListingForm({ ...listingForm, minimumOrderQuantity: e.target.value })
                  }
                  placeholder="leave blank if none"
                  className="w-full px-3 py-2 bg-slate-800 border border-slate-700 rounded-lg"
                />
              </LabeledField>
              <LabeledField label="Bundle label (optional)" className="md:col-span-2">
                <input
                  value={listingForm.priceBreakLabel}
                  onChange={(e) => setListingForm({ ...listingForm, priceBreakLabel: e.target.value })}
                  placeholder="e.g. 4-roll bundle"
                  className="w-full px-3 py-2 bg-slate-800 border border-slate-700 rounded-lg"
                />
              </LabeledField>
              <label className="md:col-span-2 text-sm flex items-center gap-2 self-end">
                <input
                  type="checkbox"
                  checked={listingForm.isDefault}
                  onChange={(e) => setListingForm({ ...listingForm, isDefault: e.target.checked })}
                />
                Use as default listing
              </label>
              <button
                type="button"
                onClick={onAddListing}
                disabled={!listingForm.supplierName || !listingForm.price}
                className="md:col-span-4 px-3 py-2 bg-amber-500 text-slate-900 font-semibold rounded-lg disabled:opacity-50"
              >
                Add listing
              </button>
            </div>
          </div>
        </div>
      )}
      <FormDialog
        open={!!editingListing}
        title="Edit supplier listing"
        submitLabel="Save changes"
        onCancel={() => setEditingListing(null)}
        onSubmit={(e) => {
          e.preventDefault()
          if (!editingListing || !editForm.supplierName.trim() || !editForm.price) return
          updateListing.mutate({ listingId: editingListing.id, form: editForm })
        }}
      >
        <LabeledField label="Supplier name">
          <input
            value={editForm.supplierName}
            onChange={(e) => setEditForm({ ...editForm, supplierName: e.target.value })}
            className="w-full px-3 py-2 bg-slate-800 border border-slate-700 rounded-lg"
            required
          />
        </LabeledField>
        <LabeledField label="Listing URL (optional)">
          <input
            value={editForm.url}
            onChange={(e) => setEditForm({ ...editForm, url: e.target.value })}
            className="w-full px-3 py-2 bg-slate-800 border border-slate-700 rounded-lg"
          />
        </LabeledField>
        <LabeledField label="Currency">
          <select
            value={editForm.currency}
            onChange={(e) => setEditForm({ ...editForm, currency: e.target.value as 'USD' | 'COP' })}
            className="w-full px-3 py-2 bg-slate-800 border border-slate-700 rounded-lg"
          >
            <option value="USD">USD</option>
            <option value="COP">COP</option>
          </select>
        </LabeledField>
        <div className="grid grid-cols-2 gap-2">
          <LabeledField label={`Price (${editForm.currency})`}>
            <input
              type="number"
              step="0.01"
              value={editForm.price}
              onChange={(e) => setEditForm({ ...editForm, price: e.target.value })}
              className="w-full px-3 py-2 bg-slate-800 border border-slate-700 rounded-lg"
              required
            />
          </LabeledField>
          <LabeledField label="Shipping cost">
            <input
              type="number"
              step="0.01"
              value={editForm.shippingCost}
              onChange={(e) => setEditForm({ ...editForm, shippingCost: e.target.value })}
              className="w-full px-3 py-2 bg-slate-800 border border-slate-700 rounded-lg"
            />
          </LabeledField>
        </div>
        <div className="grid grid-cols-2 gap-2">
          <LabeledField label="Pack count">
            <input
              type="number"
              min="1"
              value={editForm.packCount}
              onChange={(e) => setEditForm({ ...editForm, packCount: e.target.value })}
              className="w-full px-3 py-2 bg-slate-800 border border-slate-700 rounded-lg"
            />
          </LabeledField>
          <LabeledField label={`Units per pack (${material.unit})`}>
            <input
              type="number"
              step="0.01"
              value={editForm.unitsPerPack}
              onChange={(e) => setEditForm({ ...editForm, unitsPerPack: e.target.value })}
              className="w-full px-3 py-2 bg-slate-800 border border-slate-700 rounded-lg"
            />
          </LabeledField>
        </div>
        <LabeledField label="Minimum order qty (optional)">
          <input
            type="number"
            value={editForm.minimumOrderQuantity}
            onChange={(e) => setEditForm({ ...editForm, minimumOrderQuantity: e.target.value })}
            className="w-full px-3 py-2 bg-slate-800 border border-slate-700 rounded-lg"
          />
        </LabeledField>
        <LabeledField label="Bundle label (optional)">
          <input
            value={editForm.priceBreakLabel}
            onChange={(e) => setEditForm({ ...editForm, priceBreakLabel: e.target.value })}
            className="w-full px-3 py-2 bg-slate-800 border border-slate-700 rounded-lg"
          />
        </LabeledField>
        <label className="text-sm flex items-center gap-2">
          <input
            type="checkbox"
            checked={editForm.isDefault}
            onChange={(e) => setEditForm({ ...editForm, isDefault: e.target.checked })}
          />
          Use as default listing
        </label>
      </FormDialog>
    </li>
  )
}

function LabeledField({
  label,
  hint,
  className,
  children,
}: {
  label: string
  hint?: string
  className?: string
  children: React.ReactNode
}) {
  return (
    <label className={`flex flex-col gap-1 text-sm ${className ?? ''}`}>
      <span className="text-slate-300">{label}</span>
      {children}
      {hint && <span className="text-xs text-slate-500">{hint}</span>}
    </label>
  )
}
