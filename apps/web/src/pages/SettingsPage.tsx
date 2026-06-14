import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { useEffect, useState } from 'react'
import { api } from '../lib/api'
import type { Workspace } from '../lib/types'

export function SettingsPage() {
  const qc = useQueryClient()
  const { data: workspace } = useQuery({
    queryKey: ['workspace'],
    queryFn: () => api.get<Workspace>('/workspaces/current').then((r) => r.data),
  })

  const [form, setForm] = useState({
    electricityRatePerKwh: 0.15,
    currency: 'USD' as 'USD' | 'COP',
    defaultLaborHourlyRate: 25,
  })

  useEffect(() => {
    if (workspace) {
      setForm({
        electricityRatePerKwh: workspace.electricityRatePerKwh,
        currency: (workspace.currency === 'COP' ? 'COP' : 'USD') as 'USD' | 'COP',
        defaultLaborHourlyRate: workspace.defaultLaborHourlyRate,
      })
    }
  }, [workspace])

  const save = useMutation({
    mutationFn: () => api.put('/workspaces/settings', form),
    onSuccess: () => qc.invalidateQueries({ queryKey: ['workspace'] }),
  })

  return (
    <div>
      <h1 className="text-2xl font-bold mb-2">Workspace settings</h1>
      <p className="text-slate-400 mb-6">{workspace?.name}</p>
      <form
        className="max-w-md space-y-4 p-6 bg-slate-900 border border-slate-800 rounded-xl"
        onSubmit={(e) => {
          e.preventDefault()
          save.mutate()
        }}
      >
        <div className="space-y-1">
          <p className="text-sm">Electricity ({form.currency}/kWh)</p>
          <div className="grid grid-cols-3 gap-2">
            <input
              type="number"
              step="0.001"
              value={form.electricityRatePerKwh}
              onChange={(e) => setForm({ ...form, electricityRatePerKwh: +e.target.value })}
              className="col-span-2 w-full px-3 py-2 bg-slate-800 border border-slate-700 rounded-lg"
            />
            <select
              value={form.currency}
              onChange={(e) => setForm({ ...form, currency: e.target.value as 'USD' | 'COP' })}
              className="w-full px-3 py-2 bg-slate-800 border border-slate-700 rounded-lg"
              aria-label="Electricity currency"
            >
              <option value="USD">USD</option>
              <option value="COP">COP</option>
            </select>
          </div>
        </div>
        <div className="space-y-1">
          <p className="text-sm">Default labor rate ({form.currency}/hr)</p>
          <div className="grid grid-cols-3 gap-2">
            <input
              type="number"
              step="0.01"
              value={form.defaultLaborHourlyRate}
              onChange={(e) => setForm({ ...form, defaultLaborHourlyRate: +e.target.value })}
              className="col-span-2 w-full px-3 py-2 bg-slate-800 border border-slate-700 rounded-lg"
            />
            <select
              value={form.currency}
              onChange={(e) => setForm({ ...form, currency: e.target.value as 'USD' | 'COP' })}
              className="w-full px-3 py-2 bg-slate-800 border border-slate-700 rounded-lg"
              aria-label="Labor currency"
            >
              <option value="USD">USD</option>
              <option value="COP">COP</option>
            </select>
          </div>
        </div>
        <p className="text-xs text-slate-500">
          The selected currency is your workspace base currency and is used for labor, electricity, and quote output defaults.
        </p>
        <button type="submit" className="w-full py-2 bg-amber-500 text-slate-900 font-semibold rounded-lg">
          Save
        </button>
        {save.isSuccess && <p className="text-green-400 text-sm">Saved.</p>}
      </form>
    </div>
  )
}
