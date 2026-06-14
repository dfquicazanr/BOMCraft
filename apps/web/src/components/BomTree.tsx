import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'

import { useState } from 'react'

import { api } from '../lib/api'

import type { BomNode, ManufacturedPart, PurchasedPart, Subassembly } from '../lib/types'



interface Props {

  ownerType: 'Product' | 'Variant' | 'Subassembly'

  ownerId: string

}



export function BomTree({ ownerType, ownerId }: Props) {

  const qc = useQueryClient()

  const [addForm, setAddForm] = useState({

    lineType: 'PurchasedPart' as 'PurchasedPart' | 'ManufacturedPart' | 'Subassembly',

    purchasedPartId: '',

    manufacturedPartId: '',

    subassemblyId: '',

    quantity: 1,

    unit: 'unit',

  })



  const { data: nodes } = useQuery({

    queryKey: ['bom', ownerType, ownerId],

    queryFn: () => api.get<BomNode[]>(`/bom/${ownerType}/${ownerId}`).then((r) => r.data),

  })



  const { data: subassemblies } = useQuery({

    queryKey: ['subassemblies'],

    queryFn: () => api.get<Subassembly[]>('/subassemblies').then((r) => r.data),

  })

  const { data: purchasedParts } = useQuery({

    queryKey: ['purchased-parts'],

    queryFn: () => api.get<PurchasedPart[]>('/purchased-parts').then((r) => r.data),

  })

  const { data: manufacturedParts } = useQuery({

    queryKey: ['manufactured-parts'],

    queryFn: () => api.get<ManufacturedPart[]>('/manufactured-parts').then((r) => r.data),

  })



  const addNode = useMutation({

    mutationFn: () =>

      api.post('/bom', {

        ownerType,

        ownerId,

        lineType: addForm.lineType,

        purchasedPartId: addForm.lineType === 'PurchasedPart' ? addForm.purchasedPartId : null,

        manufacturedPartId: addForm.lineType === 'ManufacturedPart' ? addForm.manufacturedPartId : null,

        subassemblyId: addForm.lineType === 'Subassembly' ? addForm.subassemblyId : null,

        quantity: addForm.quantity,

        unit: addForm.unit,

        isOptional: false,

        sortOrder: (nodes?.length ?? 0) + 1,

      }),

    onSuccess: () => qc.invalidateQueries({ queryKey: ['bom', ownerType, ownerId] }),

  })



  const deleteNode = useMutation({

    mutationFn: (id: string) => api.delete(`/bom/${id}`),

    onSuccess: () => qc.invalidateQueries({ queryKey: ['bom', ownerType, ownerId] }),

  })



  return (

    <div>

      <ul className="space-y-1 mb-4">

        {nodes?.map((n) => (

          <BomNodeRow key={n.id} node={n} depth={0} onDelete={() => deleteNode.mutate(n.id)} />

        ))}

        {!nodes?.length && <p className="text-slate-500 text-sm">No BOM lines yet.</p>}

      </ul>



      <form

        className="flex flex-wrap gap-2 p-4 bg-slate-900 border border-slate-800 rounded-xl"

        onSubmit={(e) => {

          e.preventDefault()

          addNode.mutate()

        }}

      >

        <select

          value={addForm.lineType}

          onChange={(e) =>

            setAddForm({

              ...addForm,

              lineType: e.target.value as typeof addForm.lineType,

            })

          }

          className="px-3 py-2 bg-slate-800 border border-slate-700 rounded-lg"

        >

          <option value="PurchasedPart">Purchased part</option>

          <option value="ManufacturedPart">Manufactured part</option>

          <option value="Subassembly">Subassembly</option>

        </select>

        {addForm.lineType === 'PurchasedPart' ? (

          <select

            value={addForm.purchasedPartId}

            onChange={(e) => setAddForm({ ...addForm, purchasedPartId: e.target.value })}

            className="flex-1 min-w-[200px] px-3 py-2 bg-slate-800 border border-slate-700 rounded-lg"

            required

          >

            <option value="">Select purchased part…</option>

            {purchasedParts?.map((p) => (

              <option key={p.id} value={p.id}>

                {p.name}

              </option>

            ))}

          </select>

        ) : addForm.lineType === 'ManufacturedPart' ? (

          <select

            value={addForm.manufacturedPartId}

            onChange={(e) => setAddForm({ ...addForm, manufacturedPartId: e.target.value })}

            className="flex-1 min-w-[200px] px-3 py-2 bg-slate-800 border border-slate-700 rounded-lg"

            required

          >

            <option value="">Select manufactured part…</option>

            {manufacturedParts?.map((p) => (

              <option key={p.id} value={p.id}>

                {p.name}

              </option>

            ))}

          </select>

        ) : (

          <select

            value={addForm.subassemblyId}

            onChange={(e) => setAddForm({ ...addForm, subassemblyId: e.target.value })}

            className="flex-1 min-w-[200px] px-3 py-2 bg-slate-800 border border-slate-700 rounded-lg"

            required

          >

            <option value="">Select subassembly…</option>

            {subassemblies?.map((s) => (

              <option key={s.id} value={s.id}>

                {s.name}

              </option>

            ))}

          </select>

        )}

        <input

          type="number"

          step="0.01"

          min="0.01"

          value={addForm.quantity}

          onChange={(e) => setAddForm({ ...addForm, quantity: +e.target.value })}

          className="w-20 px-3 py-2 bg-slate-800 border border-slate-700 rounded-lg"

        />

        <button type="submit" className="px-4 py-2 bg-amber-500 text-slate-900 font-semibold rounded-lg text-sm">

          Add line

        </button>

      </form>

    </div>

  )

}



function BomNodeRow({

  node,

  onDelete,

  depth,

}: {

  node: BomNode

  onDelete: () => void

  depth: number

}) {

  const label =

    node.purchasedPartName ?? node.manufacturedPartName ?? node.subassemblyName ?? 'Unknown'

  const typeLabel =

    node.lineType === 'PurchasedPart'

      ? 'Purchased'

      : node.lineType === 'ManufacturedPart'

        ? 'Manufactured'

        : 'Subassembly'



  return (

    <>

      <li

        className="flex items-center justify-between py-2 px-3 bg-slate-900 border border-slate-800 rounded-lg text-sm"

        style={{ marginLeft: depth * 16 }}

      >

        <span>

          <span className="text-slate-500">{typeLabel}:</span> {label} × {node.quantity} {node.unit}

          {node.isOptional && <span className="text-amber-500 ml-1">(optional)</span>}

        </span>

        <button

          type="button"

          onClick={onDelete}

          className="rounded-md border border-red-500/40 bg-red-500/10 px-2.5 py-1 text-xs font-medium text-red-300 hover:bg-red-500/20"

        >

          Remove

        </button>

      </li>

      {node.children?.map((c) => (

        <BomNodeRow key={c.id} node={c} onDelete={onDelete} depth={depth + 1} />

      ))}

    </>

  )

}

