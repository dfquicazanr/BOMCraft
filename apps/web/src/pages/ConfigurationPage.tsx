import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { useState } from 'react'
import { Link, useNavigate, useParams, useSearchParams } from 'react-router-dom'
import { ConfirmDialog } from '../components/ConfirmDialog'
import { api } from '../lib/api'
import type { ProductionConfiguration } from '../lib/types'

interface ConfigLine {
  id: string
  bomNodeId: string
  include?: boolean
  supplierListingId?: string
  quantityOverride?: number
}

export function ConfigurationPage() {
  const { id } = useParams<{ id: string }>()
  const [searchParams] = useSearchParams()
  const productIdFromQuery = searchParams.get('productId')
  const navigate = useNavigate()
  const qc = useQueryClient()
  const [confirmDeleteConfig, setConfirmDeleteConfig] = useState(false)

  const { data: config } = useQuery({
    queryKey: ['configuration', id],
    queryFn: () => api.get<ProductionConfiguration>(`/configurations/${id}`).then((r) => r.data),
    enabled: !!id,
  })

  const productId = productIdFromQuery ?? config?.productId

  const { data: lines } = useQuery({
    queryKey: ['config-lines', id],
    queryFn: () => api.get<ConfigLine[]>(`/configurations/${id}/lines`).then((r) => r.data),
    enabled: !!id,
  })

  const upsert = useMutation({
    mutationFn: (body: { bomNodeId: string; include?: boolean; quantityOverride?: number }) =>
      api.put(`/configurations/${id}/lines`, body),
    onSuccess: () => qc.invalidateQueries({ queryKey: ['config-lines', id] }),
  })
  const remove = useMutation({
    mutationFn: (lineId: string) => api.delete(`/configurations/lines/${lineId}`),
    onSuccess: () => qc.invalidateQueries({ queryKey: ['config-lines', id] }),
  })
  const deleteConfig = useMutation({
    mutationFn: () => api.delete(`/configurations/${id}`),
    onSuccess: () => {
      if (productId) navigate(`/products/${productId}`)
      else navigate(-1)
    },
  })

  return (
    <div>
      <div className="mb-4">
        {productId ? (
          <Link
            to={`/products/${productId}`}
            className="inline-flex items-center gap-1 text-sm text-amber-400 hover:underline"
          >
            ← Back to product
          </Link>
        ) : (
          <button
            type="button"
            onClick={() => navigate(-1)}
            className="inline-flex items-center gap-1 text-sm text-amber-400 hover:underline"
          >
            ← Back
          </button>
        )}
      </div>
      <h1 className="text-2xl font-bold mb-2">
        Configuration overrides
        {config?.name ? <span className="text-slate-400 font-normal"> — {config.name}</span> : null}
      </h1>
      <p className="text-slate-400 mb-6">Set include/exclude and quantity overrides per BOM line.</p>

      <form
        className="p-4 bg-slate-900 border border-slate-800 rounded-xl space-y-3 max-w-lg"
        onSubmit={(e) => {
          e.preventDefault()
          const fd = new FormData(e.currentTarget)
          upsert.mutate({
            bomNodeId: fd.get('bomNodeId') as string,
            include: fd.get('include') === 'true',
            quantityOverride: fd.get('quantityOverride') ? Number(fd.get('quantityOverride')) : undefined,
          })
          e.currentTarget.reset()
        }}
      >
        <input
          name="bomNodeId"
          placeholder="BOM node ID"
          className="w-full px-3 py-2 bg-slate-800 border border-slate-700 rounded-lg"
          required
        />
        <select name="include" className="w-full px-3 py-2 bg-slate-800 border border-slate-700 rounded-lg">
          <option value="true">Include</option>
          <option value="false">Exclude</option>
        </select>
        <input
          name="quantityOverride"
          type="number"
          step="0.01"
          placeholder="Quantity override (optional)"
          className="w-full px-3 py-2 bg-slate-800 border border-slate-700 rounded-lg"
        />
        <button type="submit" className="w-full py-2 bg-amber-500 text-slate-900 font-semibold rounded-lg">
          Save override
        </button>
      </form>

      <ul className="mt-6 space-y-2">
        {lines?.map((l) => (
          <li key={l.id} className="p-3 bg-slate-900 border border-slate-800 rounded-lg text-sm font-mono">
            Node {l.bomNodeId.slice(0, 8)}… · include={String(l.include)} · qty={l.quantityOverride ?? '—'}
            <button
              type="button"
              onClick={() => remove.mutate(l.id)}
              className="ml-3 rounded-md border border-red-500/40 bg-red-500/10 px-2.5 py-1 text-xs font-medium text-red-300 hover:bg-red-500/20"
            >
              Delete
            </button>
          </li>
        ))}
      </ul>
      <button
        onClick={() => setConfirmDeleteConfig(true)}
        className="mt-6 px-4 py-2 bg-red-900/50 text-red-300 rounded-lg text-sm"
      >
        Delete configuration
      </button>
      <ConfirmDialog
        open={confirmDeleteConfig}
        title="Delete configuration"
        message="Delete this configuration and all its overrides?"
        onCancel={() => setConfirmDeleteConfig(false)}
        onConfirm={() => {
          deleteConfig.mutate()
          setConfirmDeleteConfig(false)
        }}
      />
    </div>
  )
}
