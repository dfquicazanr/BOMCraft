import { Link, Outlet, useNavigate } from 'react-router-dom'
import { useAuth } from '../context/AuthContext'

const nav = [
  { to: '/', label: 'Dashboard' },
  { to: '/purchased-parts', label: 'Purchased Parts' },
  { to: '/manufactured-parts', label: 'Manufactured Parts' },
  { to: '/materials', label: 'Materials' },
  { to: '/products', label: 'Products' },
  { to: '/subassemblies', label: 'Subassemblies' },
  { to: '/machines', label: 'Machines' },
  { to: '/settings', label: 'Settings' },
]

export function Layout() {
  const { user, logout } = useAuth()
  const navigate = useNavigate()

  const handleLogout = async () => {
    await logout()
    navigate('/login')
  }

  return (
    <div className="min-h-screen flex">
      <aside className="w-56 bg-slate-900 border-r border-slate-800 p-4 flex flex-col">
        <h1 className="text-lg font-bold text-amber-400 mb-6">BOMCraft</h1>
        <nav className="flex flex-col gap-1 flex-1">
          {nav.map((item) => (
            <Link
              key={item.to}
              to={item.to}
              className="px-3 py-2 rounded-lg text-sm text-slate-300 hover:bg-slate-800 hover:text-white"
            >
              {item.label}
            </Link>
          ))}
        </nav>
        <div className="text-xs text-slate-500 border-t border-slate-800 pt-4">
          <p className="text-slate-300 truncate">{user?.displayName}</p>
          <p className="truncate">{user?.role}</p>
          <button onClick={handleLogout} className="mt-2 text-amber-400 hover:underline">
            Log out
          </button>
        </div>
      </aside>
      <main className="flex-1 p-8 overflow-auto">
        <Outlet />
      </main>
    </div>
  )
}
