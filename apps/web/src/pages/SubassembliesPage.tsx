import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { useState } from 'react'
import { BomTree } from '../components/BomTree'
import { ConfirmDialog } from '../components/ConfirmDialog'
import { FormDialog } from '../components/FormDialog'
import { api } from '../lib/api'
import type { Subassembly } from '../lib/types'

export function SubassembliesPage() {
  const qc = useQueryClient()
  const [name, setName] = useState('')
  const [editing, setEditing] = useState<Subassembly | null>(null)
  const [editName, setEditName] = useState('')
  const [expanded, setExpanded] = useState<string | null>(null)
  const [pendingDelete, setPendingDelete] = useState<Subassembly | null>(null)

  const { data: subassemblies } = useQuery({
    queryKey: ['subassemblies'],
    queryFn: () => api.get<Subassembly[]>('/subassemblies').then((r) => r.data),
  })

  const create = useMutation({
    mutationFn: () => api.post('/subassemblies', { name }),
    onSuccess: () => {
      qc.invalidateQueries({ queryKey: ['subassemblies'] })
      setName('')
    },
  })
  const update = useMutation({
    mutationFn: ({ id, name }: { id: string; name: string }) => api.put(`/subassemblies/${id}`, { name }),
    onSuccess: () => qc.invalidateQueries({ queryKey: ['subassemblies'] }),
  })
  const remove = useMutation({
    mutationFn: (id: string) => api.delete(`/subassemblies/${id}`),
    onSuccess: () => qc.invalidateQueries({ queryKey: ['subassemblies'] }),
  })

  return (
    <div>
      <h1 className="text-2xl font-bold mb-6">Subassemblies</h1>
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
          placeholder="Subassembly name"
          className="flex-1 px-3 py-2 bg-slate-900 border border-slate-700 rounded-lg"
          required
        />
        <button type="submit" className="px-4 py-2 bg-amber-500 text-slate-900 font-semibold rounded-lg">
          Add
        </button>
      </form>
      <ul className="space-y-4">
        {subassemblies?.map((s) => (
          <li key={s.id} className="p-4 bg-slate-900 border border-slate-800 rounded-xl">
            <button
              onClick={() => setExpanded(expanded === s.id ? null : s.id)}
              className="font-medium text-left w-full"
            >
              {s.name} {expanded === s.id ? '▼' : '▶'}
            </button>
            <div className="mt-2 flex gap-2">
              <button
                type="button"
                className="rounded-md border border-amber-500/40 bg-amber-500/10 px-2.5 py-1 text-xs font-medium text-amber-300 hover:bg-amber-500/20"
                onClick={() => {
                  setEditing(s)
                  setEditName(s.name)
                }}
              >
                Edit
              </button>
              <button
                type="button"
                className="rounded-md border border-red-500/40 bg-red-500/10 px-2.5 py-1 text-xs font-medium text-red-300 hover:bg-red-500/20"
                onClick={() => setPendingDelete(s)}
              >
                Delete
              </button>
            </div>
            {expanded === s.id && <BomTree ownerType="Subassembly" ownerId={s.id} />}
          </li>
        ))}
      </ul>
      <ConfirmDialog
        open={!!pendingDelete}
        title="Delete subassembly"
        message={`Delete "${pendingDelete?.name}"? Any BOM references will be impacted.`}
        onCancel={() => setPendingDelete(null)}
        onConfirm={() => {
          if (pendingDelete) remove.mutate(pendingDelete.id)
          setPendingDelete(null)
        }}
      />
      <FormDialog
        open={!!editing}
        title="Edit subassembly"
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
          placeholder="Subassembly name"
          required
        />
      </FormDialog>
    </div>
  )
}
