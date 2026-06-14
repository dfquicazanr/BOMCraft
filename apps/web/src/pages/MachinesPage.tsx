import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { useState } from 'react'
import { ConfirmDialog } from '../components/ConfirmDialog'
import { FormDialog } from '../components/FormDialog'
import { api } from '../lib/api'
import type { MachineProfile } from '../lib/types'

export function MachinesPage() {
  const qc = useQueryClient()
  const [form, setForm] = useState({ name: '', powerWatts: '', costPerHour: '' })
  const [editing, setEditing] = useState<MachineProfile | null>(null)
  const [editForm, setEditForm] = useState({ name: '', powerWatts: '', costPerHour: '' })
  const [formError, setFormError] = useState('')
  const [pendingDelete, setPendingDelete] = useState<MachineProfile | null>(null)

  const { data: machines } = useQuery({
    queryKey: ['machines'],
    queryFn: () => api.get<MachineProfile[]>('/manufacturing/machines').then((r) => r.data),
  })

  const create = useMutation({
    mutationFn: () =>
      api.post('/manufacturing/machines', {
        name: form.name.trim(),
        powerWatts: Number(form.powerWatts),
        costPerHour: form.costPerHour ? Number(form.costPerHour) : null,
      }),
    onSuccess: () => {
      qc.invalidateQueries({ queryKey: ['machines'] })
      setForm({ name: '', powerWatts: '', costPerHour: '' })
      setFormError('')
    },
  })
  const remove = useMutation({
    mutationFn: (id: string) => api.delete(`/manufacturing/machines/${id}`),
    onSuccess: () => qc.invalidateQueries({ queryKey: ['machines'] }),
  })
  const update = useMutation({
    mutationFn: (payload: MachineProfile) =>
      api.put(`/manufacturing/machines/${payload.id}`, {
        name: payload.name,
        powerWatts: payload.powerWatts,
        costPerHour: payload.costPerHour ?? null,
      }),
    onSuccess: () => qc.invalidateQueries({ queryKey: ['machines'] }),
  })

  return (
    <div>
      <h1 className="text-2xl font-bold mb-6">Machine profiles</h1>
      <div className="mb-6 p-4 bg-slate-900 border border-slate-800 rounded-xl text-sm text-slate-300 space-y-2">
        <p className="font-medium text-slate-100">What is this for?</p>
        <p>
          Machine profiles are used in manufacturing cost calculations. When a BOM line has a print job, BOMCraft uses
          this profile to estimate electricity and machine operating cost.
        </p>
        <ul className="list-disc pl-5 text-slate-400 space-y-1">
          <li><span className="text-slate-300">Power (W)</span> {'->'} electricity cost based on workspace $/kWh</li>
          <li><span className="text-slate-300">Cost/hr</span> {'->'} optional machine amortization/maintenance rate</li>
        </ul>
      </div>
      <form
        className="grid grid-cols-4 gap-2 mb-6 max-w-3xl"
        onSubmit={(e) => {
          e.preventDefault()
          const watts = Number(form.powerWatts)
          if (!form.name.trim()) {
            setFormError('Machine name is required.')
            return
          }
          if (!Number.isFinite(watts) || watts <= 0) {
            setFormError('Power must be a number greater than 0 watts.')
            return
          }
          setFormError('')
          create.mutate()
        }}
      >
        <input
          placeholder="Machine name (e.g. Bambu X1C)"
          value={form.name}
          onChange={(e) => setForm({ ...form, name: e.target.value })}
          className="px-3 py-2 bg-slate-900 border border-slate-700 rounded-lg"
          required
        />
        <input
          type="number"
          step="1"
          min="1"
          placeholder="Power draw in watts (e.g. 200)"
          value={form.powerWatts}
          onChange={(e) => setForm({ ...form, powerWatts: e.target.value })}
          className="px-3 py-2 bg-slate-900 border border-slate-700 rounded-lg"
          required
        />
        <input
          type="number"
          step="0.01"
          min="0"
          placeholder="Cost/hr (optional)"
          value={form.costPerHour}
          onChange={(e) => setForm({ ...form, costPerHour: e.target.value })}
          className="px-3 py-2 bg-slate-900 border border-slate-700 rounded-lg"
        />
        <button type="submit" className="px-4 py-2 bg-amber-500 text-slate-900 font-semibold rounded-lg">
          Add machine
        </button>
        {formError && <p className="col-span-4 text-sm text-red-400">{formError}</p>}
      </form>
      <ul className="space-y-2">
        {machines?.map((m) => (
          <li key={m.id} className="p-4 bg-slate-900 border border-slate-800 rounded-lg">
            {m.name} — {m.powerWatts}W
            {m.costPerHour ? ` · $${m.costPerHour}/hr` : ''}
            <div className="mt-2 flex gap-2">
              <button
                type="button"
                className="rounded-md border border-amber-500/40 bg-amber-500/10 px-2.5 py-1 text-xs font-medium text-amber-300 hover:bg-amber-500/20"
                onClick={() => {
                  setEditing(m)
                  setEditForm({
                    name: m.name,
                    powerWatts: `${m.powerWatts}`,
                    costPerHour: m.costPerHour?.toString() ?? '',
                  })
                }}
              >
                Edit
              </button>
              <button
                type="button"
                className="rounded-md border border-red-500/40 bg-red-500/10 px-2.5 py-1 text-xs font-medium text-red-300 hover:bg-red-500/20"
                onClick={() => setPendingDelete(m)}
              >
                Delete
              </button>
            </div>
          </li>
        ))}
      </ul>
      <ConfirmDialog
        open={!!pendingDelete}
        title="Delete machine profile"
        message={`Delete "${pendingDelete?.name}"? Print job mappings may break.`}
        onCancel={() => setPendingDelete(null)}
        onConfirm={() => {
          if (pendingDelete) remove.mutate(pendingDelete.id)
          setPendingDelete(null)
        }}
      />
      <FormDialog
        open={!!editing}
        title="Edit machine profile"
        submitLabel="Save changes"
        onCancel={() => setEditing(null)}
        onSubmit={(e) => {
          e.preventDefault()
          if (!editing) return
          const nextName = editForm.name.trim()
          const nextPower = Number(editForm.powerWatts)
          if (!nextName || !Number.isFinite(nextPower) || nextPower <= 0) return
          update.mutate({
            ...editing,
            name: nextName,
            powerWatts: nextPower,
            costPerHour: editForm.costPerHour ? Number(editForm.costPerHour) : undefined,
          })
          setEditing(null)
        }}
      >
        <input
          value={editForm.name}
          onChange={(e) => setEditForm({ ...editForm, name: e.target.value })}
          className="w-full rounded-lg border border-slate-700 bg-slate-800 px-3 py-2"
          placeholder="Machine name"
          required
        />
        <input
          type="number"
          min="1"
          step="1"
          value={editForm.powerWatts}
          onChange={(e) => setEditForm({ ...editForm, powerWatts: e.target.value })}
          className="w-full rounded-lg border border-slate-700 bg-slate-800 px-3 py-2"
          placeholder="Power (W)"
          required
        />
        <input
          type="number"
          min="0"
          step="0.01"
          value={editForm.costPerHour}
          onChange={(e) => setEditForm({ ...editForm, costPerHour: e.target.value })}
          className="w-full rounded-lg border border-slate-700 bg-slate-800 px-3 py-2"
          placeholder="Cost/hr (optional)"
        />
      </FormDialog>
    </div>
  )
}
