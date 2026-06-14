import { useQuery } from '@tanstack/react-query'
import { Link } from 'react-router-dom'
import { api } from '../lib/api'
import type { Material, ManufacturedPart, Product, PurchasedPart } from '../lib/types'

export function DashboardPage() {
  const { data: products } = useQuery({
    queryKey: ['products'],
    queryFn: () => api.get<Product[]>('/products').then((r) => r.data),
  })
  const { data: purchasedParts } = useQuery({
    queryKey: ['purchased-parts'],
    queryFn: () => api.get<PurchasedPart[]>('/purchased-parts').then((r) => r.data),
  })
  const { data: manufacturedParts } = useQuery({
    queryKey: ['manufactured-parts'],
    queryFn: () => api.get<ManufacturedPart[]>('/manufactured-parts').then((r) => r.data),
  })
  const { data: materials } = useQuery({
    queryKey: ['materials'],
    queryFn: () => api.get<Material[]>('/materials').then((r) => r.data),
  })

  return (
    <div>
      <h1 className="text-2xl font-bold mb-2">Dashboard</h1>
      <p className="text-slate-400 mb-8">Manufacturing cost management for makers.</p>
      <div className="grid grid-cols-2 gap-4 max-w-3xl">
        <StatCard label="Purchased parts" value={purchasedParts?.length ?? 0} to="/purchased-parts" />
        <StatCard label="Manufactured parts" value={manufacturedParts?.length ?? 0} to="/manufactured-parts" />
        <StatCard label="Materials" value={materials?.length ?? 0} to="/materials" />
        <StatCard label="Products" value={products?.length ?? 0} to="/products" />
      </div>
    </div>
  )
}

function StatCard({ label, value, to }: { label: string; value: number; to: string }) {
  return (
    <Link to={to} className="block p-6 bg-slate-900 border border-slate-800 rounded-xl hover:border-amber-500/50">
      <p className="text-slate-400 text-sm">{label}</p>
      <p className="text-3xl font-bold text-amber-400">{value}</p>
    </Link>
  )
}
