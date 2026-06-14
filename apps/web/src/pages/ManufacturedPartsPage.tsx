import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { useState } from 'react'
import { Link } from 'react-router-dom'
import { FormDialog } from '../components/FormDialog'
import { api } from '../lib/api'
import type {
  MachineProfile,
  ManufacturedPart,
  ManufacturedPartMachineUsage,
  ManufacturedPartMaterialUsage,
  Material,
} from '../lib/types'

interface UsageFormState {
  materialId: string
  amount: string
  unit: string
  costPolicyOverride: '' | 'ProportionalUsage' | 'FullPackPerBuild'
}

interface MachineUsageFormState {
  machineProfileId: string
  durationMinutes: string
}

const emptyUsageForm: UsageFormState = {
  materialId: '',
  amount: '',
  unit: 'g',
  costPolicyOverride: '',
}

const emptyMachineUsageForm: MachineUsageFormState = {
  machineProfileId: '',
  durationMinutes: '',
}

const policyLabel = (value: string | undefined | null) => {
  if (value === 'ProportionalUsage') return 'Proportional (per gram used)'
  if (value === 'FullPackPerBuild') return 'Full pack per build'
  return 'Default policy'
}

const usageToForm = (u: ManufacturedPartMaterialUsage): UsageFormState => ({
  materialId: u.materialId,
  amount: String(u.amount),
  unit: u.unit,
  costPolicyOverride: u.costPolicyOverride ?? '',
})

const machineUsageToForm = (u: ManufacturedPartMachineUsage): MachineUsageFormState => ({
  machineProfileId: u.machineProfileId,
  durationMinutes: String(u.durationMinutes),
})

export function ManufacturedPartsPage() {
  const qc = useQueryClient()
  const [form, setForm] = useState({ name: '', unit: 'unit', description: '' })
  const [expandedId, setExpandedId] = useState<string | null>(null)
  const [usageForm, setUsageForm] = useState<UsageFormState>(emptyUsageForm)
  const [machineUsageForm, setMachineUsageForm] = useState<MachineUsageFormState>(emptyMachineUsageForm)

  const { data: parts } = useQuery({
    queryKey: ['manufactured-parts'],
    queryFn: () => api.get<ManufacturedPart[]>('/manufactured-parts').then((r) => r.data),
  })
  const { data: materials } = useQuery({
    queryKey: ['materials'],
    queryFn: () => api.get<Material[]>('/materials').then((r) => r.data),
  })
  const { data: machines } = useQuery({
    queryKey: ['machines'],
    queryFn: () => api.get<MachineProfile[]>('/manufacturing/machines').then((r) => r.data),
  })

  const create = useMutation({
    mutationFn: () =>
      api.post('/manufactured-parts', {
        name: form.name,
        unit: form.unit,
        description: form.description || null,
      }),
    onSuccess: () => {
      setForm({ name: '', unit: 'unit', description: '' })
      qc.invalidateQueries({ queryKey: ['manufactured-parts'] })
    },
  })
  const remove = useMutation({
    mutationFn: (id: string) => api.delete(`/manufactured-parts/${id}`),
    onSuccess: () => qc.invalidateQueries({ queryKey: ['manufactured-parts'] }),
  })
  const addMaterialUsage = useMutation({
    mutationFn: (partId: string) =>
      api.post(`/manufactured-parts/${partId}/materials`, {
        materialId: usageForm.materialId,
        amount: Number(usageForm.amount),
        unit: usageForm.unit,
        costPolicyOverride: usageForm.costPolicyOverride || null,
      }),
    onSuccess: () => {
      if (expandedId) qc.invalidateQueries({ queryKey: ['manufactured-part-materials', expandedId] })
      setUsageForm(emptyUsageForm)
    },
  })
  const addMachineUsage = useMutation({
    mutationFn: (partId: string) =>
      api.post(`/manufactured-parts/${partId}/machines`, {
        machineProfileId: machineUsageForm.machineProfileId,
        durationMinutes: Number(machineUsageForm.durationMinutes),
      }),
    onSuccess: () => {
      if (expandedId) qc.invalidateQueries({ queryKey: ['manufactured-part-machines', expandedId] })
      setMachineUsageForm(emptyMachineUsageForm)
    },
  })

  return (
    <div className="space-y-6">
      <div>
        <h1 className="text-2xl font-bold">Manufactured parts</h1>
        <p className="text-sm text-slate-400 mt-1">
          Parts you build in-house (e.g. 3D-printed violin body). Add a material recipe and machine run
          time so quotes include material cost plus electricity and machine hourly rates from{' '}
          <Link to="/machines" className="text-amber-400 hover:underline">
            machine profiles
          </Link>
          .
        </p>
      </div>

      <form
        className="grid grid-cols-1 md:grid-cols-4 gap-3 p-4 bg-slate-900 border border-slate-800 rounded-xl"
        onSubmit={(e) => {
          e.preventDefault()
          create.mutate()
        }}
      >
        <LabeledField label="Part name" className="md:col-span-2">
          <input
            value={form.name}
            onChange={(e) => setForm({ ...form, name: e.target.value })}
            placeholder="e.g. Violin body (3D printed)"
            className="w-full px-3 py-2 bg-slate-800 border border-slate-700 rounded-lg"
            required
          />
        </LabeledField>
        <LabeledField label="Output unit">
          <select
            value={form.unit}
            onChange={(e) => setForm({ ...form, unit: e.target.value })}
            className="w-full px-3 py-2 bg-slate-800 border border-slate-700 rounded-lg"
          >
            <option value="unit">unit</option>
            <option value="set">set</option>
          </select>
        </LabeledField>
        <LabeledField label=" " className="self-end">
          <button
            type="submit"
            className="w-full px-4 py-2 bg-amber-500 text-slate-900 rounded-lg font-semibold"
          >
            Add part
          </button>
        </LabeledField>
        <LabeledField label="Description (optional)" className="md:col-span-4">
          <input
            value={form.description}
            onChange={(e) => setForm({ ...form, description: e.target.value })}
            placeholder="notes or short description"
            className="w-full px-3 py-2 bg-slate-800 border border-slate-700 rounded-lg"
          />
        </LabeledField>
      </form>

      <ul className="space-y-3">
        {parts?.map((p) => (
          <ManufacturedPartCard
            key={p.id}
            part={p}
            expanded={expandedId === p.id}
            onToggle={() => setExpandedId((prev) => (prev === p.id ? null : p.id))}
            onDelete={() => remove.mutate(p.id)}
            materials={materials ?? []}
            machines={machines ?? []}
            usageForm={usageForm}
            setUsageForm={setUsageForm}
            machineUsageForm={machineUsageForm}
            setMachineUsageForm={setMachineUsageForm}
            onAddUsage={() => addMaterialUsage.mutate(p.id)}
            onAddMachineUsage={() => addMachineUsage.mutate(p.id)}
          />
        ))}
        {parts?.length === 0 && (
          <p className="text-sm text-slate-500">No manufactured parts yet.</p>
        )}
      </ul>
    </div>
  )
}

function ManufacturedPartCard({
  part,
  expanded,
  onToggle,
  onDelete,
  materials,
  machines,
  usageForm,
  setUsageForm,
  machineUsageForm,
  setMachineUsageForm,
  onAddUsage,
  onAddMachineUsage,
}: {
  part: ManufacturedPart
  expanded: boolean
  onToggle: () => void
  onDelete: () => void
  materials: Material[]
  machines: MachineProfile[]
  usageForm: UsageFormState
  setUsageForm: (next: UsageFormState) => void
  machineUsageForm: MachineUsageFormState
  setMachineUsageForm: (next: MachineUsageFormState) => void
  onAddUsage: () => void
  onAddMachineUsage: () => void
}) {
  const qc = useQueryClient()
  const { data: usages } = useQuery({
    queryKey: ['manufactured-part-materials', part.id],
    queryFn: () =>
      api
        .get<ManufacturedPartMaterialUsage[]>(`/manufactured-parts/${part.id}/materials`)
        .then((r) => r.data),
    enabled: expanded,
  })

  const removeUsage = useMutation({
    mutationFn: (usageId: string) => api.delete(`/manufactured-parts/materials/${usageId}`),
    onSuccess: () =>
      qc.invalidateQueries({ queryKey: ['manufactured-part-materials', part.id] }),
  })

  const { data: machineUsages } = useQuery({
    queryKey: ['manufactured-part-machines', part.id],
    queryFn: () =>
      api
        .get<ManufacturedPartMachineUsage[]>(`/manufactured-parts/${part.id}/machines`)
        .then((r) => r.data),
    enabled: expanded,
  })

  const removeMachineUsage = useMutation({
    mutationFn: (usageId: string) => api.delete(`/manufactured-parts/machines/${usageId}`),
    onSuccess: () =>
      qc.invalidateQueries({ queryKey: ['manufactured-part-machines', part.id] }),
  })

  const [editingMaterial, setEditingMaterial] = useState<ManufacturedPartMaterialUsage | null>(null)
  const [editMaterialForm, setEditMaterialForm] = useState<UsageFormState>(emptyUsageForm)
  const [editingMachine, setEditingMachine] = useState<ManufacturedPartMachineUsage | null>(null)
  const [editMachineForm, setEditMachineForm] = useState<MachineUsageFormState>(emptyMachineUsageForm)

  const updateMaterialUsage = useMutation({
    mutationFn: () =>
      api.put(`/manufactured-parts/materials/${editingMaterial!.id}`, {
        materialId: editMaterialForm.materialId,
        amount: Number(editMaterialForm.amount),
        unit: editMaterialForm.unit,
        costPolicyOverride: editMaterialForm.costPolicyOverride || null,
      }),
    onSuccess: () => {
      qc.invalidateQueries({ queryKey: ['manufactured-part-materials', part.id] })
      setEditingMaterial(null)
    },
  })

  const updateMachineUsage = useMutation({
    mutationFn: () =>
      api.put(`/manufactured-parts/machines/${editingMachine!.id}`, {
        machineProfileId: editMachineForm.machineProfileId,
        durationMinutes: Number(editMachineForm.durationMinutes),
      }),
    onSuccess: () => {
      qc.invalidateQueries({ queryKey: ['manufactured-part-machines', part.id] })
      setEditingMachine(null)
    },
  })

  return (
    <li className="p-4 bg-slate-900 border border-slate-800 rounded-xl">
      <div className="flex items-center justify-between gap-2">
        <button type="button" onClick={onToggle} className="text-left font-medium">
          {part.name}{' '}
          <span className="text-slate-500 text-sm font-normal">({part.unit})</span>{' '}
          {expanded ? '▼' : '▶'}
        </button>
        <button
          type="button"
          onClick={onDelete}
          className="rounded-md border border-red-500/40 bg-red-500/10 px-2.5 py-1 text-xs font-medium text-red-300 hover:bg-red-500/20"
        >
          Delete part
        </button>
      </div>

      {expanded && (
        <div className="mt-4 space-y-4">
          <div>
            <h3 className="text-sm font-semibold text-slate-200 mb-2">Material recipe</h3>
            {usages?.length ? (
              <ul className="space-y-2">
                {usages.map((u) => {
                  const materialName =
                    materials.find((m) => m.id === u.materialId)?.name ?? u.materialId
                  return (
                    <li
                      key={u.id}
                      className="p-3 bg-slate-800 border border-slate-700 rounded-lg text-sm flex justify-between gap-3"
                    >
                      <div>
                        <p className="font-medium">
                          {materialName}: {u.amount} {u.unit}
                        </p>
                        <p className="text-xs text-slate-400 mt-1">
                          Costing: {policyLabel(u.costPolicyOverride)}
                        </p>
                      </div>
                      <div className="flex gap-2 self-start shrink-0">
                        <button
                          type="button"
                          onClick={() => {
                            setEditingMaterial(u)
                            setEditMaterialForm(usageToForm(u))
                          }}
                          className="rounded-md border border-amber-500/40 bg-amber-500/10 px-2.5 py-1 text-xs font-medium text-amber-300 hover:bg-amber-500/20"
                        >
                          Edit
                        </button>
                        <button
                          type="button"
                          onClick={() => removeUsage.mutate(u.id)}
                          className="rounded-md border border-red-500/40 bg-red-500/10 px-2.5 py-1 text-xs font-medium text-red-300 hover:bg-red-500/20"
                        >
                          Delete
                        </button>
                      </div>
                    </li>
                  )
                })}
              </ul>
            ) : (
              <p className="text-xs text-slate-500">
                No materials yet. Add what this part consumes from raw stock.
              </p>
            )}
          </div>

          <div className="border-t border-slate-800 pt-4">
            <h3 className="text-sm font-semibold text-slate-200 mb-2">Machine time</h3>
            <p className="text-xs text-slate-500 mb-3">
              Run time per manufactured unit (one violin body, one neck, etc.). Scales with BOM quantity
              and build batch size in quotes. Cost = electricity (kWh × workspace rate) + machine $/hour.
            </p>
            {machineUsages?.length ? (
              <ul className="space-y-2 mb-4">
                {machineUsages.map((u) => (
                  <li
                    key={u.id}
                    className="p-3 bg-slate-800 border border-slate-700 rounded-lg text-sm flex justify-between gap-3"
                  >
                    <div>
                      <p className="font-medium">
                        {u.machineName}: {u.durationMinutes} min per unit
                      </p>
                      <p className="text-xs text-slate-400 mt-1">Counted under Print in cost quotes</p>
                    </div>
                    <div className="flex gap-2 self-start shrink-0">
                      <button
                        type="button"
                        onClick={() => {
                          setEditingMachine(u)
                          setEditMachineForm(machineUsageToForm(u))
                        }}
                        className="rounded-md border border-amber-500/40 bg-amber-500/10 px-2.5 py-1 text-xs font-medium text-amber-300 hover:bg-amber-500/20"
                      >
                        Edit
                      </button>
                      <button
                        type="button"
                        onClick={() => removeMachineUsage.mutate(u.id)}
                        className="rounded-md border border-red-500/40 bg-red-500/10 px-2.5 py-1 text-xs font-medium text-red-300 hover:bg-red-500/20"
                      >
                        Delete
                      </button>
                    </div>
                  </li>
                ))}
              </ul>
            ) : (
              <p className="text-xs text-slate-500 mb-4">
                No machine time yet. Add a 3D printer or other equipment used to make this part.
              </p>
            )}
            {machines.length === 0 ? (
              <p className="text-xs text-amber-300/90 mb-4">
                <Link to="/machines" className="underline hover:text-amber-200">
                  Create a machine profile
                </Link>{' '}
                first (name, power in watts, optional cost per hour).
              </p>
            ) : (
              <div className="grid grid-cols-1 md:grid-cols-3 gap-3 mb-6">
                <LabeledField label="Machine" className="md:col-span-2">
                  <select
                    value={machineUsageForm.machineProfileId}
                    onChange={(e) =>
                      setMachineUsageForm({ ...machineUsageForm, machineProfileId: e.target.value })
                    }
                    className="w-full px-3 py-2 bg-slate-800 border border-slate-700 rounded-lg"
                  >
                    <option value="">Select machine…</option>
                    {machines.map((m) => (
                      <option key={m.id} value={m.id}>
                        {m.name}
                        {m.costPerHour != null ? ` ($${m.costPerHour}/hr)` : ''}
                      </option>
                    ))}
                  </select>
                </LabeledField>
                <LabeledField label="Duration (minutes)" hint="Per unit built">
                  <input
                    type="number"
                    min="1"
                    step="1"
                    value={machineUsageForm.durationMinutes}
                    onChange={(e) =>
                      setMachineUsageForm({ ...machineUsageForm, durationMinutes: e.target.value })
                    }
                    placeholder="e.g. 180"
                    className="w-full px-3 py-2 bg-slate-800 border border-slate-700 rounded-lg"
                  />
                </LabeledField>
                <button
                  type="button"
                  onClick={onAddMachineUsage}
                  disabled={!machineUsageForm.machineProfileId || !machineUsageForm.durationMinutes}
                  className="md:col-span-3 px-3 py-2 bg-amber-500 text-slate-900 font-semibold rounded-lg disabled:opacity-50"
                >
                  Add machine usage
                </button>
              </div>
            )}
          </div>

          <div className="border-t border-slate-800 pt-4">
            <h3 className="text-sm font-semibold text-slate-200 mb-3">Add material to recipe</h3>
            <div className="grid grid-cols-1 md:grid-cols-4 gap-3">
              <LabeledField label="Material" className="md:col-span-2">
                <select
                  value={usageForm.materialId}
                  onChange={(e) => setUsageForm({ ...usageForm, materialId: e.target.value })}
                  className="w-full px-3 py-2 bg-slate-800 border border-slate-700 rounded-lg"
                >
                  <option value="">Select material…</option>
                  {materials.map((m) => (
                    <option key={m.id} value={m.id}>
                      {m.name} ({m.unit})
                    </option>
                  ))}
                </select>
              </LabeledField>
              <LabeledField label="Amount per build" hint="How much is consumed for one build">
                <input
                  type="number"
                  step="0.01"
                  value={usageForm.amount}
                  onChange={(e) => setUsageForm({ ...usageForm, amount: e.target.value })}
                  placeholder="e.g. 500"
                  className="w-full px-3 py-2 bg-slate-800 border border-slate-700 rounded-lg"
                />
              </LabeledField>
              <LabeledField label="Amount unit">
                <select
                  value={usageForm.unit}
                  onChange={(e) => setUsageForm({ ...usageForm, unit: e.target.value })}
                  className="w-full px-3 py-2 bg-slate-800 border border-slate-700 rounded-lg"
                >
                  <option value="g">grams (g)</option>
                  <option value="kg">kilograms (kg)</option>
                  <option value="ml">milliliters (ml)</option>
                  <option value="l">liters (l)</option>
                  <option value="unit">unit</option>
                </select>
              </LabeledField>
              <LabeledField
                label="Cost policy override"
                hint="Defaults to the material's policy if left as Default"
                className="md:col-span-4"
              >
                <select
                  value={usageForm.costPolicyOverride}
                  onChange={(e) =>
                    setUsageForm({
                      ...usageForm,
                      costPolicyOverride: e.target.value as UsageFormState['costPolicyOverride'],
                    })
                  }
                  className="w-full px-3 py-2 bg-slate-800 border border-slate-700 rounded-lg"
                >
                  <option value="">Default policy (use material's default)</option>
                  <option value="ProportionalUsage">Proportional — charge per gram used</option>
                  <option value="FullPackPerBuild">Full pack per build — allocate a whole pack</option>
                </select>
              </LabeledField>
              <button
                type="button"
                onClick={onAddUsage}
                disabled={!usageForm.materialId || !usageForm.amount}
                className="md:col-span-4 px-3 py-2 bg-amber-500 text-slate-900 font-semibold rounded-lg disabled:opacity-50"
              >
                Add material usage
              </button>
            </div>
          </div>
        </div>
      )}

      <FormDialog
        open={!!editingMaterial}
        title="Edit material usage"
        onCancel={() => setEditingMaterial(null)}
        onSubmit={(e) => {
          e.preventDefault()
          if (!editingMaterial || !editMaterialForm.materialId || !editMaterialForm.amount) return
          updateMaterialUsage.mutate()
        }}
      >
        <LabeledField label="Material">
          <select
            value={editMaterialForm.materialId}
            onChange={(e) => setEditMaterialForm({ ...editMaterialForm, materialId: e.target.value })}
            className="w-full px-3 py-2 bg-slate-800 border border-slate-700 rounded-lg"
            required
          >
            {materials.map((m) => (
              <option key={m.id} value={m.id}>
                {m.name} ({m.unit})
              </option>
            ))}
          </select>
        </LabeledField>
        <LabeledField label="Amount per build">
          <input
            type="number"
            step="0.01"
            value={editMaterialForm.amount}
            onChange={(e) => setEditMaterialForm({ ...editMaterialForm, amount: e.target.value })}
            className="w-full px-3 py-2 bg-slate-800 border border-slate-700 rounded-lg"
            required
          />
        </LabeledField>
        <LabeledField label="Amount unit">
          <select
            value={editMaterialForm.unit}
            onChange={(e) => setEditMaterialForm({ ...editMaterialForm, unit: e.target.value })}
            className="w-full px-3 py-2 bg-slate-800 border border-slate-700 rounded-lg"
          >
            <option value="g">grams (g)</option>
            <option value="kg">kilograms (kg)</option>
            <option value="ml">milliliters (ml)</option>
            <option value="l">liters (l)</option>
            <option value="unit">unit</option>
          </select>
        </LabeledField>
        <LabeledField label="Cost policy override">
          <select
            value={editMaterialForm.costPolicyOverride}
            onChange={(e) =>
              setEditMaterialForm({
                ...editMaterialForm,
                costPolicyOverride: e.target.value as UsageFormState['costPolicyOverride'],
              })
            }
            className="w-full px-3 py-2 bg-slate-800 border border-slate-700 rounded-lg"
          >
            <option value="">Default policy</option>
            <option value="ProportionalUsage">Proportional — per gram used</option>
            <option value="FullPackPerBuild">Full pack per build</option>
          </select>
        </LabeledField>
      </FormDialog>

      <FormDialog
        open={!!editingMachine}
        title="Edit machine usage"
        onCancel={() => setEditingMachine(null)}
        onSubmit={(e) => {
          e.preventDefault()
          if (!editingMachine || !editMachineForm.machineProfileId || !editMachineForm.durationMinutes)
            return
          updateMachineUsage.mutate()
        }}
      >
        <LabeledField label="Machine">
          <select
            value={editMachineForm.machineProfileId}
            onChange={(e) =>
              setEditMachineForm({ ...editMachineForm, machineProfileId: e.target.value })
            }
            className="w-full px-3 py-2 bg-slate-800 border border-slate-700 rounded-lg"
            required
          >
            {machines.map((m) => (
              <option key={m.id} value={m.id}>
                {m.name}
              </option>
            ))}
          </select>
        </LabeledField>
        <LabeledField label="Duration (minutes per unit)">
          <input
            type="number"
            min="1"
            step="1"
            value={editMachineForm.durationMinutes}
            onChange={(e) =>
              setEditMachineForm({ ...editMachineForm, durationMinutes: e.target.value })
            }
            className="w-full px-3 py-2 bg-slate-800 border border-slate-700 rounded-lg"
            required
          />
        </LabeledField>
      </FormDialog>
    </li>
  )
}

function LabeledField({
  label,
  hint,
  className,
  children,
}: {
  label: string
  hint?: string
  className?: string
  children: React.ReactNode
}) {
  return (
    <label className={`flex flex-col gap-1 text-sm ${className ?? ''}`}>
      <span className="text-slate-300">{label}</span>
      {children}
      {hint && <span className="text-xs text-slate-500">{hint}</span>}
    </label>
  )
}
