import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { useState } from 'react'
import { Link } from 'react-router-dom'
import { ConfirmDialog } from '../components/ConfirmDialog'
import { FormDialog } from '../components/FormDialog'
import { api } from '../lib/api'
import type { Product } from '../lib/types'

export function ProductsPage() {
  const qc = useQueryClient()
  const [name, setName] = useState('')
  const [editing, setEditing] = useState<Product | null>(null)
  const [editName, setEditName] = useState('')
  const [pendingDelete, setPendingDelete] = useState<Product | null>(null)
  const { data: products } = useQuery({
    queryKey: ['products'],
    queryFn: () => api.get<Product[]>('/products').then((r) => r.data),
  })

  const create = useMutation({
    mutationFn: () => api.post('/products', { name }),
    onSuccess: () => {
      qc.invalidateQueries({ queryKey: ['products'] })
      setName('')
    },
  })
  const remove = useMutation({
    mutationFn: (id: string) => api.delete(`/products/${id}`),
    onSuccess: () => qc.invalidateQueries({ queryKey: ['products'] }),
  })
  const update = useMutation({
    mutationFn: ({ id, name }: { id: string; name: string }) => api.put(`/products/${id}`, { name }),
    onSuccess: () => qc.invalidateQueries({ queryKey: ['products'] }),
  })

  return (
    <div>
      <h1 className="text-2xl font-bold mb-6">Products</h1>
      <form
        className="flex gap-2 mb-6"
        onSubmit={(e) => {
          e.preventDefault()
          create.mutate()
        }}
      >
        <input
          value={name}
          onChange={(e) => setName(e.target.value)}
          placeholder="New product name"
          className="flex-1 px-3 py-2 bg-slate-900 border border-slate-700 rounded-lg"
          required
        />
        <button type="submit" className="px-4 py-2 bg-amber-500 text-slate-900 font-semibold rounded-lg">
          Add
        </button>
      </form>
      <ul className="space-y-2">
        {products?.map((p) => (
          <li key={p.id}>
            <Link
              to={`/products/${p.id}`}
              className="block p-4 bg-slate-900 border border-slate-800 rounded-lg hover:border-amber-500/40"
            >
              <span className="font-medium">{p.name}</span>
              <span className="text-slate-500 text-sm ml-2">{p.variantCount} variant(s)</span>
            </Link>
            <div className="mt-2 flex gap-2">
              <button
                type="button"
                className="rounded-md border border-amber-500/40 bg-amber-500/10 px-2.5 py-1 text-xs font-medium text-amber-300 hover:bg-amber-500/20"
                onClick={() => {
                  setEditing(p)
                  setEditName(p.name)
                }}
              >
                Edit
              </button>
              <button
                type="button"
                className="rounded-md border border-red-500/40 bg-red-500/10 px-2.5 py-1 text-xs font-medium text-red-300 hover:bg-red-500/20"
                onClick={() => setPendingDelete(p)}
              >
                Delete
              </button>
            </div>
          </li>
        ))}
      </ul>
      <ConfirmDialog
        open={!!pendingDelete}
        title="Delete product"
        message={`Delete "${pendingDelete?.name}" and all its variants?`}
        onCancel={() => setPendingDelete(null)}
        onConfirm={() => {
          if (pendingDelete) remove.mutate(pendingDelete.id)
          setPendingDelete(null)
        }}
      />
      <FormDialog
        open={!!editing}
        title="Edit product"
        submitLabel="Save changes"
        onCancel={() => setEditing(null)}
        onSubmit={(e) => {
          e.preventDefault()
          if (!editing) return
          const next = editName.trim()
          if (next && next !== editing.name) {
            update.mutate({ id: editing.id, name: next })
          }
          setEditing(null)
        }}
      >
        <input
          value={editName}
          onChange={(e) => setEditName(e.target.value)}
          className="w-full rounded-lg border border-slate-700 bg-slate-800 px-3 py-2"
          placeholder="Product name"
          required
        />
      </FormDialog>
    </div>
  )
}
