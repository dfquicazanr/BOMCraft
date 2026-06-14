import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { useState } from 'react'
import { FormDialog } from '../components/FormDialog'
import { api } from '../lib/api'
import { formatCurrency, formatUnitCost } from '../lib/currency'
import type { PurchasedPart, PurchasedPartListing } from '../lib/types'

interface PriceTierRow {
  minOrderQuantity: string
  unitPrice: string
  label: string
}

interface ListingFormState {
  supplierName: string
  currency: 'USD' | 'COP'
  price: string
  quantity: string
  shippingCost: string
  url: string
  isDefault: boolean
  priceTiers: PriceTierRow[]
}

function listingToForm(l: PurchasedPartListing): ListingFormState {
  return {
    supplierName: l.supplierName,
    currency: l.currency === 'COP' ? 'COP' : 'USD',
    price: `${l.price}`,
    quantity: `${l.quantity}`,
    shippingCost: `${l.shippingCost}`,
    url: l.url ?? '',
    isDefault: l.isDefault,
    priceTiers: (l.priceTiers ?? []).map((t) => ({
      minOrderQuantity: `${t.minOrderQuantity}`,
      unitPrice: `${t.unitPrice}`,
      label: t.label ?? '',
    })),
  }
}

function buildListingPayload(form: ListingFormState) {
  const priceTiers = form.priceTiers
    .filter((t) => t.minOrderQuantity && t.unitPrice)
    .map((t) => ({
      minOrderQuantity: Number(t.minOrderQuantity),
      unitPrice: Number(t.unitPrice),
      label: t.label || null,
    }))
  return {
    supplierName: form.supplierName,
    currency: form.currency,
    price: Number(form.price),
    quantity: Number(form.quantity || 1),
    shippingCost: Number(form.shippingCost || 0),
    url: form.url || null,
    isDefault: form.isDefault,
    priceTiers,
  }
}

const emptyListingForm: ListingFormState = {
  supplierName: '',
  currency: 'USD',
  price: '',
  quantity: '1',
  shippingCost: '0',
  url: '',
  isDefault: true,
  priceTiers: [],
}

interface PartFormState {
  name: string
  unit: string
  sku: string
  description: string
}

function partToForm(part: PurchasedPart): PartFormState {
  return {
    name: part.name,
    unit: part.unit,
    sku: part.sku ?? '',
    description: part.description ?? '',
  }
}

export function PurchasedPartsPage() {
  const qc = useQueryClient()
  const [form, setForm] = useState({ name: '', unit: 'unit', sku: '', description: '' })
  const [expandedId, setExpandedId] = useState<string | null>(null)
  const [listingForm, setListingForm] = useState<ListingFormState>(emptyListingForm)

  const { data: parts } = useQuery({
    queryKey: ['purchased-parts'],
    queryFn: () => api.get<PurchasedPart[]>('/purchased-parts').then((r) => r.data),
  })

  const create = useMutation({
    mutationFn: () =>
      api.post('/purchased-parts', {
        name: form.name,
        unit: form.unit,
        sku: form.sku || null,
        description: form.description || null,
      }),
    onSuccess: () => {
      setForm({ name: '', unit: 'unit', sku: '', description: '' })
      qc.invalidateQueries({ queryKey: ['purchased-parts'] })
    },
  })
  const remove = useMutation({
    mutationFn: (id: string) => api.delete(`/purchased-parts/${id}`),
    onSuccess: () => qc.invalidateQueries({ queryKey: ['purchased-parts'] }),
  })
  const addListing = useMutation({
    mutationFn: (partId: string) =>
      api.post(`/purchased-parts/${partId}/listings`, buildListingPayload(listingForm)),
    onSuccess: () => {
      if (expandedId) {
        qc.invalidateQueries({ queryKey: ['purchased-part-listings', expandedId] })
        qc.invalidateQueries({ queryKey: ['purchased-parts'] })
      }
      setListingForm(emptyListingForm)
    },
  })

  return (
    <div className="space-y-6">
      <div>
        <h1 className="text-2xl font-bold">Purchased parts</h1>
        <p className="text-sm text-slate-400 mt-1">
          Off-the-shelf items you buy ready to use (tuning pegs, strings, fasteners, etc.). Each part
          can have multiple supplier listings.
        </p>
      </div>

      <form
        className="grid grid-cols-1 md:grid-cols-4 gap-3 p-4 bg-slate-900 border border-slate-800 rounded-xl"
        onSubmit={(e) => {
          e.preventDefault()
          create.mutate()
        }}
      >
        <LabeledField label="Part name" className="md:col-span-2">
          <input
            value={form.name}
            onChange={(e) => setForm({ ...form, name: e.target.value })}
            placeholder="e.g. Violin tuning peg"
            className="w-full px-3 py-2 bg-slate-800 border border-slate-700 rounded-lg"
            required
          />
        </LabeledField>
        <LabeledField label="Unit">
          <select
            value={form.unit}
            onChange={(e) => setForm({ ...form, unit: e.target.value })}
            className="w-full px-3 py-2 bg-slate-800 border border-slate-700 rounded-lg"
          >
            <option value="unit">unit</option>
            <option value="set">set</option>
            <option value="m">meter</option>
            <option value="cm">centimeter</option>
          </select>
        </LabeledField>
        <LabeledField label="SKU (optional)">
          <input
            value={form.sku}
            onChange={(e) => setForm({ ...form, sku: e.target.value })}
            placeholder="internal SKU"
            className="w-full px-3 py-2 bg-slate-800 border border-slate-700 rounded-lg"
          />
        </LabeledField>
        <LabeledField label="Description (optional)" className="md:col-span-3">
          <input
            value={form.description}
            onChange={(e) => setForm({ ...form, description: e.target.value })}
            placeholder="short description"
            className="w-full px-3 py-2 bg-slate-800 border border-slate-700 rounded-lg"
          />
        </LabeledField>
        <LabeledField label=" " className="self-end">
          <button
            type="submit"
            className="w-full px-4 py-2 bg-amber-500 text-slate-900 rounded-lg font-semibold"
          >
            Add part
          </button>
        </LabeledField>
      </form>

      <ul className="space-y-3">
        {parts?.map((p) => (
          <PurchasedPartCard
            key={p.id}
            part={p}
            expanded={expandedId === p.id}
            onToggle={() => setExpandedId((prev) => (prev === p.id ? null : p.id))}
            onDelete={() => remove.mutate(p.id)}
            listingForm={listingForm}
            setListingForm={setListingForm}
            onAddListing={() => addListing.mutate(p.id)}
          />
        ))}
        {parts?.length === 0 && (
          <p className="text-sm text-slate-500">No purchased parts yet.</p>
        )}
      </ul>
    </div>
  )
}

function PurchasedPartCard({
  part,
  expanded,
  onToggle,
  onDelete,
  listingForm,
  setListingForm,
  onAddListing,
}: {
  part: PurchasedPart
  expanded: boolean
  onToggle: () => void
  onDelete: () => void
  listingForm: ListingFormState
  setListingForm: (next: ListingFormState) => void
  onAddListing: () => void
}) {
  const qc = useQueryClient()
  const [editingPart, setEditingPart] = useState(false)
  const [partForm, setPartForm] = useState<PartFormState>(() => partToForm(part))
  const [editingListing, setEditingListing] = useState<PurchasedPartListing | null>(null)
  const [editForm, setEditForm] = useState<ListingFormState>(emptyListingForm)
  const { data: listings } = useQuery({
    queryKey: ['purchased-part-listings', part.id],
    queryFn: () =>
      api.get<PurchasedPartListing[]>(`/purchased-parts/${part.id}/listings`).then((r) => r.data),
    enabled: expanded,
  })

  const removeListing = useMutation({
    mutationFn: (listingId: string) => api.delete(`/purchased-parts/listings/${listingId}`),
    onSuccess: () => {
      qc.invalidateQueries({ queryKey: ['purchased-part-listings', part.id] })
      qc.invalidateQueries({ queryKey: ['purchased-parts'] })
    },
  })
  const updatePart = useMutation({
    mutationFn: (form: PartFormState) =>
      api.put(`/purchased-parts/${part.id}`, {
        name: form.name,
        unit: form.unit,
        sku: form.sku || null,
        description: form.description || null,
      }),
    onSuccess: () => {
      qc.invalidateQueries({ queryKey: ['purchased-parts'] })
      setEditingPart(false)
    },
  })
  const updateListing = useMutation({
    mutationFn: ({ listingId, form }: { listingId: string; form: ListingFormState }) =>
      api.put(`/purchased-parts/listings/${listingId}`, buildListingPayload(form)),
    onSuccess: () => {
      qc.invalidateQueries({ queryKey: ['purchased-part-listings', part.id] })
      qc.invalidateQueries({ queryKey: ['purchased-parts'] })
      setEditingListing(null)
    },
  })

  return (
    <li className="p-4 bg-slate-900 border border-slate-800 rounded-xl">
      <div className="flex items-center justify-between gap-2">
        <button type="button" onClick={onToggle} className="text-left font-medium">
          {part.name}{' '}
          <span className="text-slate-500 text-sm font-normal">
            ({part.unit}) · {part.listingCount} listing{part.listingCount !== 1 ? 's' : ''}
          </span>{' '}
          {expanded ? '▼' : '▶'}
        </button>
        <div className="flex gap-2">
          <button
            type="button"
            onClick={() => {
              setPartForm(partToForm(part))
              setEditingPart(true)
            }}
            className="rounded-md border border-amber-500/40 bg-amber-500/10 px-2.5 py-1 text-xs font-medium text-amber-300 hover:bg-amber-500/20"
          >
            Edit part
          </button>
          <button
            type="button"
            onClick={onDelete}
            className="rounded-md border border-red-500/40 bg-red-500/10 px-2.5 py-1 text-xs font-medium text-red-300 hover:bg-red-500/20"
          >
            Delete part
          </button>
        </div>
      </div>

      {expanded && (
        <div className="mt-4 space-y-4">
          <div>
            <h3 className="text-sm font-semibold text-slate-200 mb-2">Supplier listings</h3>
            {listings?.length ? (
              <ul className="space-y-2">
                {listings.map((l) => (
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
                      </p>
                      <p className="text-slate-400 text-xs mt-1">
                        {formatCurrency(l.price, l.currency)} + {formatCurrency(l.shippingCost, l.currency)} shipping
                        {' · '}qty {l.quantity}
                      </p>
                      <p className="text-amber-300 text-xs mt-1">
                        {formatUnitCost(l.effectiveUnitCost, l.currency, part.unit)} (retail / qty 1)
                      </p>
                      {l.priceTiers?.length > 0 && (
                        <ul className="text-xs text-slate-500 mt-2 space-y-0.5">
                          {l.priceTiers.map((t) => (
                            <li key={t.id}>
                              ≥{t.minOrderQuantity}: {formatCurrency(t.unitPrice, l.currency)} / {part.unit}
                              {t.label ? ` · ${t.label}` : ''}
                            </li>
                          ))}
                        </ul>
                      )}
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
                ))}
              </ul>
            ) : (
              <p className="text-xs text-slate-500">No listings yet.</p>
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
                  className="w-full px-3 py-2 bg-slate-800 border border-slate-700 rounded-lg"
                />
              </LabeledField>
              <LabeledField label={`Quantity per order (${part.unit})`}>
                <input
                  type="number"
                  step="0.01"
                  value={listingForm.quantity}
                  onChange={(e) => setListingForm({ ...listingForm, quantity: e.target.value })}
                  className="w-full px-3 py-2 bg-slate-800 border border-slate-700 rounded-lg"
                />
              </LabeledField>
              <LabeledField label="Shipping cost">
                <input
                  type="number"
                  step="0.01"
                  value={listingForm.shippingCost}
                  onChange={(e) => setListingForm({ ...listingForm, shippingCost: e.target.value })}
                  className="w-full px-3 py-2 bg-slate-800 border border-slate-700 rounded-lg"
                />
              </LabeledField>
              <div className="md:col-span-4">
                <PriceTierEditor
                  tiers={listingForm.priceTiers}
                  currency={listingForm.currency}
                  unit={part.unit}
                  onChange={(priceTiers) => setListingForm({ ...listingForm, priceTiers })}
                />
              </div>
              <label className="text-sm flex items-center gap-2 self-end">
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
        open={editingPart}
        title="Edit purchased part"
        submitLabel="Save changes"
        onCancel={() => setEditingPart(false)}
        onSubmit={(e) => {
          e.preventDefault()
          if (!partForm.name.trim()) return
          updatePart.mutate(partForm)
        }}
      >
        <LabeledField label="Part name">
          <input
            value={partForm.name}
            onChange={(e) => setPartForm({ ...partForm, name: e.target.value })}
            className="w-full px-3 py-2 bg-slate-800 border border-slate-700 rounded-lg"
            required
          />
        </LabeledField>
        <LabeledField label="Unit">
          <select
            value={partForm.unit}
            onChange={(e) => setPartForm({ ...partForm, unit: e.target.value })}
            className="w-full px-3 py-2 bg-slate-800 border border-slate-700 rounded-lg"
          >
            <option value="unit">unit</option>
            <option value="set">set</option>
            <option value="m">meter</option>
            <option value="cm">centimeter</option>
          </select>
        </LabeledField>
        <LabeledField label="SKU (optional)">
          <input
            value={partForm.sku}
            onChange={(e) => setPartForm({ ...partForm, sku: e.target.value })}
            className="w-full px-3 py-2 bg-slate-800 border border-slate-700 rounded-lg"
          />
        </LabeledField>
        <LabeledField label="Description (optional)">
          <input
            value={partForm.description}
            onChange={(e) => setPartForm({ ...partForm, description: e.target.value })}
            className="w-full px-3 py-2 bg-slate-800 border border-slate-700 rounded-lg"
          />
        </LabeledField>
      </FormDialog>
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
          <LabeledField label={`Quantity (${part.unit})`}>
            <input
              type="number"
              step="0.01"
              value={editForm.quantity}
              onChange={(e) => setEditForm({ ...editForm, quantity: e.target.value })}
              className="w-full px-3 py-2 bg-slate-800 border border-slate-700 rounded-lg"
            />
          </LabeledField>
        </div>
        <LabeledField label="Shipping cost">
          <input
            type="number"
            step="0.01"
            value={editForm.shippingCost}
            onChange={(e) => setEditForm({ ...editForm, shippingCost: e.target.value })}
            className="w-full px-3 py-2 bg-slate-800 border border-slate-700 rounded-lg"
          />
        </LabeledField>
        <PriceTierEditor
          tiers={editForm.priceTiers}
          currency={editForm.currency}
          unit={part.unit}
          onChange={(priceTiers) => setEditForm({ ...editForm, priceTiers })}
        />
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

function PriceTierEditor({
  tiers,
  currency,
  unit,
  onChange,
}: {
  tiers: PriceTierRow[]
  currency: string
  unit: string
  onChange: (tiers: PriceTierRow[]) => void
}) {
  const updateRow = (index: number, patch: Partial<PriceTierRow>) => {
    onChange(tiers.map((row, i) => (i === index ? { ...row, ...patch } : row)))
  }

  return (
    <div className="rounded-lg border border-slate-700 bg-slate-800/50 p-3 space-y-2">
      <div className="flex items-center justify-between gap-2">
        <p className="text-sm font-medium text-slate-200">Volume price tiers (optional)</p>
        <button
          type="button"
          onClick={() =>
            onChange([...tiers, { minOrderQuantity: '', unitPrice: '', label: '' }])
          }
          className="text-xs text-amber-400 hover:underline"
        >
          + Add tier
        </button>
      </div>
      <p className="text-xs text-slate-500">
        Wholesale breaks from the supplier (e.g. AliExpress ≥3 / ≥10 / ≥50). Base price above is
        used when order quantity is below the first tier. Costing uses tiers when build quantity ×
        BOM qty reaches the threshold.
      </p>
      {tiers.length === 0 ? (
        <p className="text-xs text-slate-600">No tiers — only base price applies.</p>
      ) : (
        <ul className="space-y-2">
          {tiers.map((tier, index) => (
            <li key={index} className="grid grid-cols-12 gap-2 items-end">
              <LabeledField label="Min qty" className="col-span-3">
                <input
                  type="number"
                  min="1"
                  step="1"
                  value={tier.minOrderQuantity}
                  onChange={(e) => updateRow(index, { minOrderQuantity: e.target.value })}
                  placeholder="3"
                  className="w-full px-2 py-1.5 bg-slate-900 border border-slate-700 rounded-lg text-sm"
                />
              </LabeledField>
              <LabeledField label={`Unit price (${currency})`} className="col-span-3">
                <input
                  type="number"
                  step="0.01"
                  value={tier.unitPrice}
                  onChange={(e) => updateRow(index, { unitPrice: e.target.value })}
                  placeholder="14.15"
                  className="w-full px-2 py-1.5 bg-slate-900 border border-slate-700 rounded-lg text-sm"
                />
              </LabeledField>
              <LabeledField label="Label" className="col-span-4">
                <input
                  value={tier.label}
                  onChange={(e) => updateRow(index, { label: e.target.value })}
                  placeholder={`≥${tier.minOrderQuantity || '?'} ${unit}`}
                  className="w-full px-2 py-1.5 bg-slate-900 border border-slate-700 rounded-lg text-sm"
                />
              </LabeledField>
              <button
                type="button"
                onClick={() => onChange(tiers.filter((_, i) => i !== index))}
                className="col-span-2 text-xs text-red-300 hover:underline pb-2"
              >
                Remove
              </button>
            </li>
          ))}
        </ul>
      )}
    </div>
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
