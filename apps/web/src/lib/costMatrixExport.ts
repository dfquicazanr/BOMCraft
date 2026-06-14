import type { ProductCostMatrix } from './types'

function escapeCsv(value: string | number) {
  const s = String(value)
  if (s.includes(',') || s.includes('"') || s.includes('\n')) {
    return `"${s.replace(/"/g, '""')}"`
  }
  return s
}

function quantityHeaders(matrix: ProductCostMatrix) {
  const headers: string[] = []
  for (let q = matrix.minQuantity; q <= matrix.maxQuantity; q++) {
    headers.push(String(q))
  }
  return headers
}

export function matrixToTotalCostCsv(matrix: ProductCostMatrix, productName?: string) {
  const qtyHeaders = quantityHeaders(matrix)
  const lines: string[] = []
  if (productName) {
    lines.push(`Product,${escapeCsv(productName)}`)
    lines.push(`Currency,${matrix.currency}`)
    lines.push(`Metric,Batch total cost`)
    lines.push('')
  }
  lines.push(['Variant', ...qtyHeaders].map(escapeCsv).join(','))
  for (const row of matrix.variants) {
    const values = row.cells.map((c) => c.totalCost.toFixed(2))
    lines.push([row.variantName, ...values].map(escapeCsv).join(','))
  }
  return lines.join('\n')
}

export function matrixToPerUnitCsv(matrix: ProductCostMatrix, productName?: string) {
  const qtyHeaders = quantityHeaders(matrix)
  const lines: string[] = []
  if (productName) {
    lines.push(`Product,${escapeCsv(productName)}`)
    lines.push(`Currency,${matrix.currency}`)
    lines.push(`Metric,Cost per unit`)
    lines.push('')
  }
  lines.push(['Variant', ...qtyHeaders].map(escapeCsv).join(','))
  for (const row of matrix.variants) {
    const values = row.cells.map((c) => c.costPerUnit.toFixed(2))
    lines.push([row.variantName, ...values].map(escapeCsv).join(','))
  }
  return lines.join('\n')
}

export function downloadCsv(filename: string, content: string) {
  const blob = new Blob([content], { type: 'text/csv;charset=utf-8' })
  const url = URL.createObjectURL(blob)
  const link = document.createElement('a')
  link.href = url
  link.download = filename
  link.click()
  URL.revokeObjectURL(url)
}
