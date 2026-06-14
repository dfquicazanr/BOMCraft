export function normalizeCurrency(currency: string | undefined | null): 'USD' | 'COP' {
  return currency?.toUpperCase() === 'COP' ? 'COP' : 'USD'
}

export function formatCurrency(amount: number, currency: string | undefined | null) {
  const code = normalizeCurrency(currency)
  return new Intl.NumberFormat(undefined, {
    style: 'currency',
    currency: code,
    maximumFractionDigits: code === 'COP' ? 0 : 2,
  }).format(amount)
}

/** Per-unit costs may need extra precision for small USD amounts (e.g. per gram). */
export function formatUnitCost(amount: number, currency: string | undefined | null, unit: string) {
  const code = normalizeCurrency(currency)
  const maxFractionDigits = code === 'COP' ? 0 : amount < 1 ? 4 : 2
  const formatted = new Intl.NumberFormat(undefined, {
    style: 'currency',
    currency: code,
    minimumFractionDigits: code === 'COP' ? 0 : 2,
    maximumFractionDigits: maxFractionDigits,
  }).format(amount)
  return `${formatted} / ${unit}`
}
