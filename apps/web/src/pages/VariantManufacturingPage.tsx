import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { useState } from 'react'
import { Link, useNavigate, useParams, useSearchParams } from 'react-router-dom'
import type { ProductVariant } from '../lib/types'
import { ConfirmDialog } from '../components/ConfirmDialog'
import { api } from '../lib/api'
import type { LaborStep, MachineProfile } from '../lib/types'

export function VariantManufacturingPage() {
  const { variantId } = useParams<{ variantId: string }>()
  const [searchParams] = useSearchParams()
  const productId = searchParams.get('productId')
  const navigate = useNavigate()
  const qc = useQueryClient()

  const { data: variants } = useQuery({
    queryKey: ['variants', productId],
    queryFn: () => api.get<ProductVariant[]>(`/products/${productId}/variants`).then((r) => r.data),
    enabled: !!productId,
  })
  const variant = variants?.find((v) => v.id === variantId)
  const [labor, setLabor] = useState({ name: '', minutes: 30, sortOrder: 0 })
  const [wastePercent, setWastePercent] = useState(5)
  const [pendingDelete, setPendingDelete] = useState<{ kind: 'labor' | 'waste' | 'consumable'; id: string; label: string } | null>(null)

  const { data: machines } = useQuery({
    queryKey: ['machines'],
    queryFn: () => api.get<MachineProfile[]>('/manufacturing/machines').then((r) => r.data),
  })

  const { data: laborSteps } = useQuery({
    queryKey: ['labor', variantId],
    queryFn: () => api.get<LaborStep[]>(`/manufacturing/variants/${variantId}/labor`).then((r) => r.data),
    enabled: !!variantId,
  })

  const addLabor = useMutation({
    mutationFn: () => api.post(`/manufacturing/variants/${variantId}/labor`, labor),
    onSuccess: () => {
      qc.invalidateQueries({ queryKey: ['labor', variantId] })
      setLabor({ name: '', minutes: 30, sortOrder: 0 })
    },
  })
  const deleteLabor = useMutation({
    mutationFn: (id: string) => api.delete(`/manufacturing/labor/${id}`),
    onSuccess: () => qc.invalidateQueries({ queryKey: ['labor', variantId] }),
  })

  const addWaste = useMutation({
    mutationFn: () =>
      api.post(`/manufacturing/variants/${variantId}/waste`, {
        scope: 'ProductVariant',
        percent: wastePercent,
      }),
    onSuccess: () => qc.invalidateQueries({ queryKey: ['waste', variantId] }),
  })
  const { data: waste } = useQuery({
    queryKey: ['waste', variantId],
    queryFn: () => api.get<{ id: string; percent: number }[]>(`/manufacturing/variants/${variantId}/waste`).then((r) => r.data),
    enabled: !!variantId,
  })
  const deleteWaste = useMutation({
    mutationFn: (id: string) => api.delete(`/manufacturing/waste/${id}`),
    onSuccess: () => qc.invalidateQueries({ queryKey: ['waste', variantId] }),
  })

  const addConsumable = useMutation({
    mutationFn: () =>
      api.post(`/manufacturing/variants/${variantId}/consumables`, {
        name: 'Glue & consumables',
        ruleType: 'PercentOfMaterial',
        value: 3,
      }),
  })
  const { data: consumables } = useQuery({
    queryKey: ['consumables', variantId],
    queryFn: () => api.get<{ id: string; name: string; ruleType: string; value: number }[]>(`/manufacturing/variants/${variantId}/consumables`).then((r) => r.data),
    enabled: !!variantId,
  })
  const deleteConsumable = useMutation({
    mutationFn: (id: string) => api.delete(`/manufacturing/consumables/${id}`),
    onSuccess: () => qc.invalidateQueries({ queryKey: ['consumables', variantId] }),
  })

  return (
    <div className="space-y-8">
      <div>
        {productId ? (
          <Link
            to={`/products/${productId}`}
            className="inline-flex items-center gap-1 text-sm text-amber-400 hover:underline mb-2"
          >
            ← Back to product
          </Link>
        ) : (
          <button
            type="button"
            onClick={() => navigate(-1)}
            className="inline-flex items-center gap-1 text-sm text-amber-400 hover:underline mb-2"
          >
            ← Back
          </button>
        )}
        <h1 className="text-2xl font-bold">Manufacturing</h1>
        {variant && <p className="text-slate-400 text-sm mt-1">Variant: {variant.name}</p>}
      </div>

      <section>
        <h2 className="text-lg font-semibold mb-3">Labor steps</h2>
        <ul className="space-y-2 mb-4">
          {laborSteps?.map((s) => (
            <li key={s.id} className="p-3 bg-slate-900 border border-slate-800 rounded-lg text-sm">
              {s.name} — {s.minutes} min
              <button
                type="button"
                onClick={() => setPendingDelete({ kind: 'labor', id: s.id, label: s.name })}
                className="ml-3 rounded-md border border-red-500/40 bg-red-500/10 px-2.5 py-1 text-xs font-medium text-red-300 hover:bg-red-500/20"
              >
                Delete
              </button>
            </li>
          ))}
        </ul>
        <form
          className="flex gap-2"
          onSubmit={(e) => {
            e.preventDefault()
            addLabor.mutate()
          }}
        >
          <input
            value={labor.name}
            onChange={(e) => setLabor({ ...labor, name: e.target.value })}
            placeholder="Step name"
            className="flex-1 px-3 py-2 bg-slate-900 border border-slate-700 rounded-lg"
            required
          />
          <input
            type="number"
            value={labor.minutes}
            onChange={(e) => setLabor({ ...labor, minutes: +e.target.value })}
            className="w-24 px-3 py-2 bg-slate-900 border border-slate-700 rounded-lg"
          />
          <button type="submit" className="px-4 py-2 bg-amber-500 text-slate-900 font-semibold rounded-lg">
            Add
          </button>
        </form>
      </section>

      <section>
        <h2 className="text-lg font-semibold mb-3">Waste margin</h2>
        <div className="flex gap-2 items-center">
          <input
            type="number"
            value={wastePercent}
            onChange={(e) => setWastePercent(+e.target.value)}
            className="w-20 px-3 py-2 bg-slate-900 border border-slate-700 rounded-lg"
          />
          <span className="text-slate-400">%</span>
          <button onClick={() => addWaste.mutate()} className="px-4 py-2 bg-slate-700 rounded-lg text-sm">
            Set product waste
          </button>
        </div>
        <ul className="mt-3 space-y-2 text-sm">
          {waste?.map((w) => (
            <li key={w.id} className="p-2 bg-slate-900 border border-slate-800 rounded-lg">
              {w.percent}%{' '}
              <button
                type="button"
                className="ml-2 rounded-md border border-red-500/40 bg-red-500/10 px-2.5 py-1 text-xs font-medium text-red-300 hover:bg-red-500/20"
                onClick={() => setPendingDelete({ kind: 'waste', id: w.id, label: `${w.percent}% waste margin` })}
              >
                Delete
              </button>
            </li>
          ))}
        </ul>
      </section>

      <section>
        <h2 className="text-lg font-semibold mb-3">Consumables</h2>
        <button
          onClick={() => addConsumable.mutate()}
          className="px-4 py-2 bg-slate-700 rounded-lg text-sm"
        >
          Add 3% of material consumables rule
        </button>
        <ul className="mt-3 space-y-2 text-sm">
          {consumables?.map((c) => (
            <li key={c.id} className="p-2 bg-slate-900 border border-slate-800 rounded-lg">
              {c.name} ({c.ruleType}: {c.value})
              <button
                type="button"
                className="ml-2 rounded-md border border-red-500/40 bg-red-500/10 px-2.5 py-1 text-xs font-medium text-red-300 hover:bg-red-500/20"
                onClick={() => setPendingDelete({ kind: 'consumable', id: c.id, label: c.name })}
              >
                Delete
              </button>
            </li>
          ))}
        </ul>
      </section>

      <section>
        <h2 className="text-lg font-semibold mb-3">Machines ({machines?.length ?? 0})</h2>
        <p className="text-slate-400 text-sm">
          Configure machine profiles under Machines. Attach print jobs to BOM lines via API.
        </p>
      </section>
      <ConfirmDialog
        open={!!pendingDelete}
        title="Delete item"
        message={`Delete "${pendingDelete?.label}"?`}
        onCancel={() => setPendingDelete(null)}
        onConfirm={() => {
          if (!pendingDelete) return
          if (pendingDelete.kind === 'labor') deleteLabor.mutate(pendingDelete.id)
          if (pendingDelete.kind === 'waste') deleteWaste.mutate(pendingDelete.id)
          if (pendingDelete.kind === 'consumable') deleteConsumable.mutate(pendingDelete.id)
          setPendingDelete(null)
        }}
      />
    </div>
  )
}
