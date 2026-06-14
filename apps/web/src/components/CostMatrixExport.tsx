import { useQuery } from '@tanstack/react-query'
import { api } from '../lib/api'
import { downloadCsv, matrixToPerUnitCsv, matrixToTotalCostCsv } from '../lib/costMatrixExport'
import { formatCurrency } from '../lib/currency'
import type { ProductCostMatrix } from '../lib/types'

interface Props {
  productId: string
  productName?: string
  currency: 'USD' | 'COP'
  minQuantity?: number
  maxQuantity?: number
}

export function CostMatrixExport({
  productId,
  productName,
  currency,
  minQuantity = 1,
  maxQuantity = 50,
}: Props) {
  const { data: matrix, isLoading, isError } = useQuery({
    queryKey: ['cost-matrix', productId, currency, minQuantity, maxQuantity],
    queryFn: () =>
      api
        .get<ProductCostMatrix>(`/cost/products/${productId}/matrix`, {
          params: { currency, minQuantity, maxQuantity },
        })
        .then((r) => r.data),
    enabled: !!productId,
    staleTime: 60_000,
  })

  const quantities =
    matrix && matrix.maxQuantity >= matrix.minQuantity
      ? Array.from(
          { length: matrix.maxQuantity - matrix.minQuantity + 1 },
          (_, i) => matrix.minQuantity + i,
        )
      : []

  const slug = (productName ?? 'product').replace(/\s+/g, '-').toLowerCase()

  return (
    <section className="p-5 bg-slate-900/50 border border-slate-700 rounded-xl">
      <div className="flex flex-wrap items-start justify-between gap-3 mb-2">
        <div>
          <h2 className="text-lg font-semibold">Cost summary export</h2>
          <p className="text-sm text-slate-400 mt-1 max-w-2xl">
            Retail batch total and per-unit cost for each variant from build qty {minQuantity} to{' '}
            {maxQuantity}. Volume tiers apply per column.
          </p>
        </div>
        {matrix && matrix.variants.length > 0 && (
          <div className="flex flex-wrap gap-2">
            <button
              type="button"
              onClick={() =>
                downloadCsv(
                  `${slug}-batch-totals-${minQuantity}-${maxQuantity}.csv`,
                  matrixToTotalCostCsv(matrix, productName),
                )
              }
              className="px-3 py-2 bg-amber-500 text-slate-900 text-sm font-semibold rounded-lg"
            >
              Download batch totals (CSV)
            </button>
            <button
              type="button"
              onClick={() =>
                downloadCsv(
                  `${slug}-per-unit-${minQuantity}-${maxQuantity}.csv`,
                  matrixToPerUnitCsv(matrix, productName),
                )
              }
              className="px-3 py-2 border border-slate-600 text-slate-200 text-sm font-medium rounded-lg hover:bg-slate-800"
            >
              Download per unit (CSV)
            </button>
          </div>
        )}
      </div>

      {isLoading && (
        <p className="text-sm text-slate-500 py-6 text-center">Building cost matrix…</p>
      )}
      {isError && (
        <p className="text-sm text-red-300 py-6 text-center">Could not load cost summary.</p>
      )}
      {matrix && matrix.variants.length === 0 && (
        <p className="text-sm text-amber-300/90 py-6 text-center border border-dashed border-slate-700 rounded-lg">
          Add at least one variant to export a retail cost summary.
        </p>
      )}
      {matrix && matrix.variants.length > 0 && (
        <div className="mt-4 space-y-6">
          <MatrixTable
            title="Batch total cost"
            matrix={matrix}
            quantities={quantities}
            value={(cell) => formatCurrency(cell.totalCost, matrix.currency)}
          />
          <MatrixTable
            title="Cost per unit"
            matrix={matrix}
            quantities={quantities}
            value={(cell) => formatCurrency(cell.costPerUnit, matrix.currency)}
          />
        </div>
      )}
    </section>
  )
}

function MatrixTable({
  title,
  matrix,
  quantities,
  value,
}: {
  title: string
  matrix: ProductCostMatrix
  quantities: number[]
  value: (cell: ProductCostMatrix['variants'][0]['cells'][0]) => string
}) {
  return (
    <div>
      <h3 className="text-sm font-medium text-slate-300 mb-2">{title}</h3>
      <div className="overflow-x-auto rounded-lg border border-slate-800">
        <table className="text-xs w-full min-w-max">
          <thead>
            <tr className="bg-slate-900 text-slate-400">
              <th className="sticky left-0 z-10 bg-slate-900 px-3 py-2 text-left font-medium border-r border-slate-800">
                Variant
              </th>
              {quantities.map((q) => (
                <th key={q} className="px-2 py-2 text-right font-medium whitespace-nowrap">
                  qty {q}
                </th>
              ))}
            </tr>
          </thead>
          <tbody>
            {matrix.variants.map((row) => (
              <tr key={row.variantId} className="border-t border-slate-800 hover:bg-slate-900/80">
                <td className="sticky left-0 z-10 bg-slate-950 px-3 py-2 font-medium text-slate-200 border-r border-slate-800">
                  {row.variantName}
                </td>
                {row.cells.map((cell) => (
                  <td key={cell.buildQuantity} className="px-2 py-2 text-right text-slate-300 whitespace-nowrap">
                    {value(cell)}
                  </td>
                ))}
              </tr>
            ))}
          </tbody>
        </table>
      </div>
    </div>
  )
}
