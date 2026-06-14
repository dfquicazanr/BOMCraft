import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { useEffect, useState } from 'react'
import { Link, useParams } from 'react-router-dom'
import { BomTree } from '../components/BomTree'
import { ConfirmDialog } from '../components/ConfirmDialog'
import { CostMatrixExport } from '../components/CostMatrixExport'
import { FormDialog } from '../components/FormDialog'
import { api } from '../lib/api'
import { formatCurrency } from '../lib/currency'
import type { CompareResult, CostBreakdown, Product, ProductCostMatrix, ProductVariant, ProductionConfiguration, Workspace } from '../lib/types'

export function ProductDetailPage() {
  const { id } = useParams<{ id: string }>()
  const qc = useQueryClient()
  const [variantName, setVariantName] = useState('')
  const [compareIds, setCompareIds] = useState<string[]>([])
  const [selectedVariant, setSelectedVariant] = useState<string>('')
  const [quoteCurrency, setQuoteCurrency] = useState<'USD' | 'COP'>('USD')
  const [buildQuantity, setBuildQuantity] = useState(1)
  const [configBuildQuantity, setConfigBuildQuantity] = useState('1')
  const [expandedVariantId, setExpandedVariantId] = useState('')
  const [configNameByVariant, setConfigNameByVariant] = useState<Record<string, string>>({})
  const [editingVariant, setEditingVariant] = useState<ProductVariant | null>(null)
  const [editVariantName, setEditVariantName] = useState('')
  const [pendingDeleteVariant, setPendingDeleteVariant] = useState<ProductVariant | null>(null)
  const [variantSearch, setVariantSearch] = useState('')

  const { data: workspace } = useQuery({
    queryKey: ['workspace'],
    queryFn: () => api.get<Workspace>('/workspaces/current').then((r) => r.data),
  })

  useEffect(() => {
    if (workspace?.currency === 'COP' || workspace?.currency === 'USD') {
      setQuoteCurrency(workspace.currency)
    }
  }, [workspace?.currency])

  const { data: product } = useQuery({
    queryKey: ['product', id],
    queryFn: () => api.get<Product>(`/products/${id}`).then((r) => r.data),
  })

  const { data: variants } = useQuery({
    queryKey: ['variants', id],
    queryFn: () => api.get<ProductVariant[]>(`/products/${id}/variants`).then((r) => r.data),
    enabled: !!id,
  })

  const activeVariant = selectedVariant || variants?.[0]?.id || ''

  const filteredVariants =
    variants?.filter((v) => v.name.toLowerCase().includes(variantSearch.trim().toLowerCase())) ?? []

  useEffect(() => {
    if (!variants?.length) return
    if (!selectedVariant) setSelectedVariant(variants[0].id)
    if (!expandedVariantId) setExpandedVariantId(variants[0].id)
  }, [variants, selectedVariant, expandedVariantId])

  const openVariant = (variantId: string) => {
    setSelectedVariant(variantId)
    setExpandedVariantId(variantId)
  }

  const toggleVariant = (variantId: string) => {
    if (expandedVariantId === variantId) {
      setExpandedVariantId('')
      return
    }
    openVariant(variantId)
  }

  const variantLabel = (variantId?: string) =>
    variants?.find((v) => v.id === variantId)?.name ?? 'Unknown variant'

  const { data: allConfigs } = useQuery({
    queryKey: ['configs', id],
    queryFn: () =>
      api
        .get<ProductionConfiguration[]>('/configurations', {
          params: { productId: id },
        })
        .then((r) => r.data),
    enabled: !!id,
  })

  useEffect(() => {
    const forVariant = allConfigs?.filter((c) => c.variantId === activeVariant) ?? []
    setCompareIds((ids) => ids.filter((cid) => forVariant.some((c) => c.id === cid)))
  }, [activeVariant, allConfigs])

  const { data: compare } = useQuery({
    queryKey: ['compare', activeVariant, compareIds, quoteCurrency],
    queryFn: () =>
      api
        .post<CompareResult>('/configurations/compare', {
          variantId: activeVariant,
          configurationIds: compareIds,
          targetCurrency: quoteCurrency,
        })
        .then((r) => r.data),
    enabled: compareIds.length >= 2,
  })

  const {
    data: breakdown,
    isLoading: breakdownLoading,
    isError: breakdownError,
  } = useQuery({
    queryKey: ['cost-retail', activeVariant, quoteCurrency, buildQuantity],
    queryFn: () =>
      api
        .get<CostBreakdown>(`/cost/variants/${activeVariant}`, {
          params: { currency: quoteCurrency, buildQuantity },
        })
        .then((r) => r.data),
    enabled: !!activeVariant && buildQuantity > 0,
  })

  const {
    data: retailOverview,
    isLoading: overviewLoading,
    isError: overviewError,
  } = useQuery({
    queryKey: ['cost-retail-overview', id, quoteCurrency, buildQuantity],
    queryFn: () =>
      api
        .get<ProductCostMatrix>(`/cost/products/${id}/matrix`, {
          params: {
            currency: quoteCurrency,
            minQuantity: buildQuantity,
            maxQuantity: buildQuantity,
          },
        })
        .then((r) => r.data),
    enabled: !!id && buildQuantity > 0 && (variants?.length ?? 0) > 0,
  })

  const createVariant = useMutation({
    mutationFn: () => api.post(`/products/${id}/variants`, { name: variantName }),
    onSuccess: () => {
      qc.invalidateQueries({ queryKey: ['variants', id] })
      setVariantName('')
    },
  })
  const updateVariant = useMutation({
    mutationFn: ({ variantId, name }: { variantId: string; name: string }) =>
      api.put(`/products/variants/${variantId}`, { name }),
    onSuccess: () => qc.invalidateQueries({ queryKey: ['variants', id] }),
  })
  const deleteVariant = useMutation({
    mutationFn: (variantId: string) => api.delete(`/products/variants/${variantId}`),
    onSuccess: (_data, variantId) => {
      qc.invalidateQueries({ queryKey: ['variants', id] })
      if (selectedVariant === variantId) setSelectedVariant('')
      if (expandedVariantId === variantId) setExpandedVariantId('')
    },
  })

  const createConfig = useMutation({
    mutationFn: ({
      variantId,
      name,
      buildQuantity: qty,
    }: {
      variantId: string
      name: string
      buildQuantity: number
    }) =>
      api.post('/configurations', {
        productId: id,
        variantId,
        name,
        buildQuantity: qty,
      }),
    onSuccess: (_data, { variantId }) => {
      qc.invalidateQueries({ queryKey: ['configs', id] })
      setConfigNameByVariant((prev) => ({ ...prev, [variantId]: '' }))
      openVariant(variantId)
    },
  })

  const moveConfig = useMutation({
    mutationFn: ({ configId, direction }: { configId: string; direction: 'up' | 'down' }) =>
      api.post(`/configurations/${configId}/move`, null, { params: { direction } }),
    onSuccess: () => qc.invalidateQueries({ queryKey: ['configs', id] }),
  })

  return (
    <div className="space-y-10">
      <div>
        <h1 className="text-2xl font-bold">{product?.name}</h1>
        <p className="text-slate-400">{product?.description}</p>
      </div>

      <section>
        <h2 className="text-lg font-semibold mb-1">Product BOM</h2>
        <p className="text-sm text-slate-400 mb-3">
          Parts shared by every variant (e.g. printed body, neck, common hardware). All variants include
          these lines automatically when costing.
        </p>
        {id && <BomTree ownerType="Product" ownerId={id} />}
      </section>

      {variants && variants.length > 0 && (
        <section className="p-5 bg-slate-900/50 border border-amber-500/20 rounded-xl">
          <h2 className="text-lg font-semibold mb-1">Retail cost</h2>
          <p className="text-sm text-slate-400 mb-4">
            Default unit economics for every variant. Change build quantity to model batches or unlock volume
            tiers on purchased parts.
          </p>

          <div className="mb-5 flex flex-wrap items-end gap-4">
            <div>
              <label className="block text-xs text-slate-500 mb-1">Build quantity</label>
              <input
                type="number"
                min="1"
                step="1"
                value={buildQuantity}
                onChange={(e) => setBuildQuantity(Math.max(1, Number(e.target.value) || 1))}
                className="w-28 px-3 py-2 bg-slate-900 border border-slate-700 rounded-lg text-sm"
              />
            </div>
            <div>
              <label className="block text-xs text-slate-500 mb-1">Quote currency</label>
              <select
                value={quoteCurrency}
                onChange={(e) => setQuoteCurrency(e.target.value as 'USD' | 'COP')}
                className="px-3 py-2 bg-slate-900 border border-slate-700 rounded-lg text-sm"
              >
                <option value="USD">USD</option>
                <option value="COP">COP</option>
              </select>
            </div>
          </div>

          {overviewLoading ? (
            <p className="text-sm text-slate-500 py-6 text-center">Calculating all variants…</p>
          ) : overviewError ? (
            <p className="text-sm text-red-300 py-6 text-center">
              Could not load retail costs. Check BOM and supplier listings.
            </p>
          ) : retailOverview && retailOverview.variants.length > 0 ? (
            <div className="overflow-x-auto rounded-lg border border-slate-800 mb-6">
              <table className="w-full text-sm">
                <thead>
                  <tr className="bg-slate-900 text-slate-400 text-left">
                    <th className="px-4 py-2.5 font-medium">Variant</th>
                    <th className="px-4 py-2.5 font-medium text-right">Cost per unit</th>
                    {buildQuantity > 1 && (
                      <th className="px-4 py-2.5 font-medium text-right">
                        Batch total (qty {buildQuantity})
                      </th>
                    )}
                  </tr>
                </thead>
                <tbody>
                  {retailOverview.variants.map((row) => {
                    const cell = row.cells[0]
                    const selected = row.variantId === activeVariant
                    return (
                      <tr
                        key={row.variantId}
                        onClick={() => openVariant(row.variantId)}
                        className={`border-t border-slate-800 cursor-pointer transition-colors ${
                          selected
                            ? 'bg-amber-500/10 hover:bg-amber-500/15'
                            : 'hover:bg-slate-900/80'
                        }`}
                      >
                        <td className="px-4 py-2.5 font-medium text-slate-200">
                          {row.variantName}
                          {selected && (
                            <span className="ml-2 text-xs font-normal text-amber-400/90">selected</span>
                          )}
                        </td>
                        <td className="px-4 py-2.5 text-right text-amber-300 font-semibold tabular-nums">
                          {cell ? formatCurrency(cell.costPerUnit, retailOverview.currency) : '—'}
                        </td>
                        {buildQuantity > 1 && (
                          <td className="px-4 py-2.5 text-right text-slate-300 tabular-nums">
                            {cell ? formatCurrency(cell.totalCost, retailOverview.currency) : '—'}
                          </td>
                        )}
                      </tr>
                    )
                  })}
                </tbody>
              </table>
            </div>
          ) : null}

          {activeVariant && (
            <>
              <h3 className="text-sm font-medium text-slate-300 mb-3">
                Breakdown — {variantLabel(activeVariant)}
              </h3>
              {breakdownLoading ? (
                <p className="text-sm text-slate-500 py-6 text-center">Calculating…</p>
              ) : breakdownError ? (
                <p className="text-sm text-red-300 py-6 text-center">
                  Could not load breakdown for this variant.
                </p>
              ) : breakdown ? (
                <CostBreakdownView
                  breakdown={breakdown}
                  prominent
                  title={variantLabel(activeVariant)}
                />
              ) : null}
            </>
          )}
        </section>
      )}

      <section>
        <h2 className="text-lg font-semibold mb-1">Variants</h2>
        <p className="text-sm text-slate-400 mb-3">
          Each variant inherits the Product BOM above. Expand a variant to edit its BOM, manufacturing
          settings, and optional batch or wholesale scenarios.
        </p>
        <form
          className="flex flex-wrap gap-2 mb-4"
          onSubmit={(e) => {
            e.preventDefault()
            createVariant.mutate()
          }}
        >
          <input
            value={variantName}
            onChange={(e) => setVariantName(e.target.value)}
            placeholder="Variant name (e.g. Essential Bare)"
            className="flex-1 min-w-[200px] px-3 py-2 bg-slate-900 border border-slate-700 rounded-lg"
            required
          />
          <button type="submit" className="px-4 py-2 bg-amber-500 text-slate-900 font-semibold rounded-lg">
            Add variant
          </button>
        </form>

        {variants && variants.length > 0 && (
          <div className="space-y-3">
            {(variants.length >= 4 || variantSearch) && (
              <label className="flex flex-col gap-1 text-sm max-w-md">
                <span className="text-slate-300">Filter variants</span>
                <input
                  value={variantSearch}
                  onChange={(e) => setVariantSearch(e.target.value)}
                  placeholder="Search variants…"
                  className="px-3 py-2 bg-slate-900 border border-slate-700 rounded-lg"
                />
              </label>
            )}

            {filteredVariants.length === 0 ? (
              <p className="p-4 text-sm text-slate-500 text-center border border-dashed border-slate-700 rounded-xl">
                No variants match your search.
              </p>
            ) : (
              filteredVariants.map((v) => {
                const expanded = expandedVariantId === v.id
                const variantConfigs =
                  allConfigs
                    ?.filter((c) => c.variantId === v.id)
                    .sort((a, b) => a.sortOrder - b.sortOrder || a.name.localeCompare(b.name)) ?? []
                const draftName = configNameByVariant[v.id] ?? ''

                return (
                  <div key={v.id} className="rounded-xl border border-slate-800 overflow-hidden">
                    <div
                      className={`flex items-center gap-3 px-3 py-2.5 text-sm ${
                        expanded ? 'bg-amber-500/10' : 'bg-slate-900/50 hover:bg-slate-800/80'
                      }`}
                    >
                      <button
                        type="button"
                        onClick={() => toggleVariant(v.id)}
                        className="flex flex-1 min-w-0 items-center gap-2 text-left"
                      >
                        <span
                          className={`text-slate-500 text-xs transition-transform ${
                            expanded ? 'rotate-90' : ''
                          }`}
                          aria-hidden
                        >
                          ▶
                        </span>
                        <span className={expanded ? 'text-amber-300 font-medium' : 'text-slate-200'}>
                          {v.name}
                        </span>
                        <span className="text-slate-500 text-xs">
                          {variantConfigs.length} scenario{variantConfigs.length === 1 ? '' : 's'}
                        </span>
                      </button>
                      <button
                        type="button"
                        className="rounded-md border border-amber-500/40 bg-amber-500/10 px-2 py-1 text-xs font-medium text-amber-300 hover:bg-amber-500/20 shrink-0"
                        onClick={() => {
                          setEditingVariant(v)
                          setEditVariantName(v.name)
                        }}
                      >
                        Edit
                      </button>
                      <button
                        type="button"
                        className="rounded-md border border-red-500/40 bg-red-500/10 px-2 py-1 text-xs font-medium text-red-300 hover:bg-red-500/20 shrink-0"
                        onClick={() => setPendingDeleteVariant(v)}
                      >
                        Delete
                      </button>
                    </div>

                    {expanded && (
                      <div className="border-t border-slate-800 p-4 space-y-6 bg-slate-950/40">
                        <div>
                          <h3 className="text-sm font-medium text-slate-300 mb-1">Variant BOM</h3>
                          <p className="text-sm text-slate-500 mb-2">
                            Only lines added here—product BOM lines are inherited but not shown. An empty
                            variant BOM is normal if this version matches the base product exactly.
                          </p>
                          <BomTree ownerType="Variant" ownerId={v.id} />
                          <div className="mt-4">
                            <Link
                              to={`/variants/${v.id}/manufacturing?productId=${id}`}
                              className="text-amber-400 hover:underline text-sm"
                            >
                              Manufacturing settings →
                            </Link>
                          </div>
                        </div>

                        <div>
                          <h3 className="text-sm font-medium text-slate-300 mb-1">
                            Batch &amp; wholesale scenarios
                          </h3>
                          <p className="text-sm text-slate-500 mb-3">
                            Optional saved scenarios when retail defaults aren&apos;t enough—e.g. AliExpress
                            wholesale (qty 50), workshop batch, or BOM line overrides.
                          </p>

                          <form
                            className="flex flex-wrap gap-2 mb-3"
                            onSubmit={(e) => {
                              e.preventDefault()
                              const name = draftName.trim()
                              if (!name) return
                              createConfig.mutate({
                                variantId: v.id,
                                name,
                                buildQuantity: Number(configBuildQuantity) || 1,
                              })
                            }}
                          >
                            <div className="flex-1 min-w-[200px]">
                              <label className="block text-xs text-slate-500 mb-1">Scenario name</label>
                              <input
                                value={draftName}
                                onChange={(e) =>
                                  setConfigNameByVariant((prev) => ({
                                    ...prev,
                                    [v.id]: e.target.value,
                                  }))
                                }
                                placeholder="e.g. AliExpress wholesale"
                                className="w-full px-3 py-2 bg-slate-900 border border-slate-700 rounded-lg text-sm"
                                required
                              />
                            </div>
                            <div className="w-28">
                              <label className="block text-xs text-slate-500 mb-1">Default build qty</label>
                              <input
                                type="number"
                                min="1"
                                step="1"
                                value={configBuildQuantity}
                                onChange={(e) => setConfigBuildQuantity(e.target.value)}
                                className="w-full px-3 py-2 bg-slate-900 border border-slate-700 rounded-lg text-sm"
                              />
                            </div>
                            <div className="flex items-end">
                              <button
                                type="submit"
                                disabled={createConfig.isPending}
                                className="px-4 py-2 bg-amber-500 text-slate-900 text-sm font-semibold rounded-lg disabled:opacity-50"
                              >
                                Add scenario
                              </button>
                            </div>
                          </form>

                          {variantConfigs.length === 0 ? (
                            <p className="text-sm text-slate-500">
                              No scenarios yet. Retail cost above covers everyday pricing.
                            </p>
                          ) : (
                            <ul className="space-y-1">
                              {variantConfigs.map((c, configIndex) => (
                                <li
                                  key={c.id}
                                  className="flex items-center gap-2 py-1.5 px-2.5 bg-slate-900/80 border border-slate-800 rounded-md"
                                >
                                  <div className="flex shrink-0 rounded border border-slate-700/70 overflow-hidden">
                                    <button
                                      type="button"
                                      title="Move up"
                                      disabled={configIndex === 0 || moveConfig.isPending}
                                      onClick={() =>
                                        moveConfig.mutate({ configId: c.id, direction: 'up' })
                                      }
                                      className="px-1.5 py-1 text-[11px] leading-none text-slate-400 hover:bg-slate-800 hover:text-amber-300 disabled:opacity-30 disabled:hover:bg-transparent disabled:hover:text-slate-400"
                                    >
                                      ↑
                                    </button>
                                    <button
                                      type="button"
                                      title="Move down"
                                      disabled={
                                        configIndex === variantConfigs.length - 1 || moveConfig.isPending
                                      }
                                      onClick={() =>
                                        moveConfig.mutate({ configId: c.id, direction: 'down' })
                                      }
                                      className="px-1.5 py-1 text-[11px] leading-none border-l border-slate-700/70 text-slate-400 hover:bg-slate-800 hover:text-amber-300 disabled:opacity-30 disabled:hover:bg-transparent disabled:hover:text-slate-400"
                                    >
                                      ↓
                                    </button>
                                  </div>
                                  <input
                                    type="checkbox"
                                    title="Include in side-by-side compare"
                                    checked={compareIds.includes(c.id)}
                                    onChange={(e) =>
                                      setCompareIds((ids) =>
                                        e.target.checked
                                          ? [...ids, c.id]
                                          : ids.filter((x) => x !== c.id),
                                      )
                                    }
                                    className="size-3.5 shrink-0 rounded border-slate-600"
                                  />
                                  <span className="flex-1 min-w-0 text-sm leading-tight">
                                    {c.name}
                                    <span className="text-slate-500 text-xs ml-1.5">
                                      · build {c.buildQuantity}
                                    </span>
                                  </span>
                                  <Link
                                    to={`/configurations/${c.id}?productId=${id}`}
                                    className="text-amber-400/90 text-xs hover:text-amber-300 hover:underline shrink-0"
                                  >
                                    Edit overrides
                                  </Link>
                                </li>
                              ))}
                            </ul>
                          )}

                          {activeVariant === v.id && compareIds.length === 1 && (
                            <p className="text-xs text-slate-500 mt-3">
                              Check a second scenario to compare costs side by side.
                            </p>
                          )}
                          {activeVariant === v.id && compareIds.length >= 2 && compare && (
                            <div className="mt-4">
                              <h4 className="text-sm font-medium text-slate-300 mb-2">Scenario comparison</h4>
                              <CompareView result={compare} />
                            </div>
                          )}
                        </div>
                      </div>
                    )}
                  </div>
                )
              })
            )}
          </div>
        )}
      </section>

      {variants && variants.length > 0 && (
        <>
          <CostMatrixExport
            productId={id!}
            productName={product?.name}
            currency={quoteCurrency}
          />
        </>
      )}
      <ConfirmDialog
        open={!!pendingDeleteVariant}
        title="Delete variant"
        message={`Delete "${pendingDeleteVariant?.name}"?`}
        onCancel={() => setPendingDeleteVariant(null)}
        onConfirm={() => {
          if (pendingDeleteVariant) deleteVariant.mutate(pendingDeleteVariant.id)
          setPendingDeleteVariant(null)
        }}
      />
      <FormDialog
        open={!!editingVariant}
        title="Edit variant"
        submitLabel="Save changes"
        onCancel={() => setEditingVariant(null)}
        onSubmit={(e) => {
          e.preventDefault()
          if (!editingVariant) return
          const next = editVariantName.trim()
          if (next && next !== editingVariant.name) {
            updateVariant.mutate({ variantId: editingVariant.id, name: next })
          }
          setEditingVariant(null)
        }}
      >
        <input
          value={editVariantName}
          onChange={(e) => setEditVariantName(e.target.value)}
          className="w-full rounded-lg border border-slate-700 bg-slate-800 px-3 py-2"
          placeholder="Variant name"
          required
        />
      </FormDialog>
    </div>
  )
}

function CompareView({ result }: { result: CompareResult }) {
  return (
    <div className="grid md:grid-cols-2 gap-4">
      {result.configurations.map((c) => (
        <CostBreakdownView key={c.configurationId} breakdown={c} />
      ))}
    </div>
  )
}

function CostBreakdownView({
  breakdown,
  prominent,
  title,
}: {
  breakdown: CostBreakdown
  prominent?: boolean
  title?: string
}) {
  return (
    <div
      className={`p-4 bg-slate-900 border rounded-xl ${
        prominent ? 'border-amber-500/30' : 'border-slate-800'
      }`}
    >
      <h3 className="font-semibold text-amber-400 mb-2">{title ?? breakdown.configurationName}</h3>
      <p className={`font-bold mb-1 ${prominent ? 'text-3xl' : 'text-2xl'}`}>
        {formatCurrency(breakdown.totalCost, breakdown.currency)}
        {breakdown.buildQuantity > 1 && (
          <span className="text-base font-normal text-slate-400 ml-2">
            for {breakdown.buildQuantity} units
          </span>
        )}
      </p>
      {breakdown.buildQuantity > 1 && (
        <p className="text-sm text-amber-300/90 mb-4">
          {formatCurrency(breakdown.costPerUnit, breakdown.currency)} per unit
        </p>
      )}
      {breakdown.buildQuantity <= 1 && <div className="mb-4" />}

      <div className="grid md:grid-cols-2 gap-6 md:gap-8">
        <div>
          <h4 className="text-xs font-medium uppercase tracking-wide text-slate-500 mb-2">Summary</h4>
          <dl className="text-sm space-y-1.5 text-slate-400">
            <div className="flex justify-between gap-4">
              <dt>Material</dt>
              <dd className="tabular-nums">{formatCurrency(breakdown.materialCost, breakdown.currency)}</dd>
            </div>
            <div className="flex justify-between gap-4">
              <dt>Labor</dt>
              <dd className="tabular-nums">{formatCurrency(breakdown.laborCost, breakdown.currency)}</dd>
            </div>
            <div className="flex justify-between gap-4">
              <dt>Print</dt>
              <dd className="tabular-nums">{formatCurrency(breakdown.printCost, breakdown.currency)}</dd>
            </div>
            <div className="flex justify-between gap-4">
              <dt>Consumables</dt>
              <dd className="tabular-nums">{formatCurrency(breakdown.consumableCost, breakdown.currency)}</dd>
            </div>
            <div className="flex justify-between gap-4">
              <dt>Waste</dt>
              <dd className="tabular-nums">{formatCurrency(breakdown.wasteCost, breakdown.currency)}</dd>
            </div>
          </dl>
        </div>

        <div className="min-w-0">
          <h4 className="text-xs font-medium uppercase tracking-wide text-slate-500 mb-2">Line items</h4>
          <ul className="text-xs space-y-1.5 max-h-64 overflow-auto pr-1">
            {breakdown.lines.map((l, i) => (
              <li key={i} className="flex justify-between gap-3 text-slate-500">
                <span className="min-w-0">{l.category}: {l.name}</span>
                <span className="shrink-0 tabular-nums">{formatCurrency(l.lineCost, breakdown.currency)}</span>
              </li>
            ))}
          </ul>
        </div>
      </div>
    </div>
  )
}
