import { useState } from 'react'
import { Link, useNavigate } from 'react-router-dom'
import { useAuth } from '../context/AuthContext'

export function RegisterPage() {
  const { register } = useAuth()
  const navigate = useNavigate()
  const [form, setForm] = useState({ email: '', password: '', displayName: '', workspaceName: '' })
  const [showPassword, setShowPassword] = useState(false)
  const [error, setError] = useState('')

  const submit = async (e: React.FormEvent) => {
    e.preventDefault()
    setError('')
    try {
      await register(form.email, form.password, form.displayName, form.workspaceName || undefined)
      navigate('/')
    } catch (err) {
      setError(err instanceof Error ? err.message : 'Registration failed. Use 8+ chars with upper, lower, digit, and symbol.')
    }
  }

  return (
    <div className="min-h-screen flex items-center justify-center p-4">
      <form onSubmit={submit} className="w-full max-w-md bg-slate-900 border border-slate-800 rounded-xl p-8 space-y-4">
        <h1 className="text-2xl font-bold text-amber-400">Create account</h1>
        {error && <p className="text-red-400 text-sm">{error}</p>}
        {(['displayName', 'email', 'password', 'workspaceName'] as const).map((field) =>
          field === 'password' ? (
            <div className="relative" key={field}>
              <input
                type={showPassword ? 'text' : 'password'}
                placeholder="Password"
                value={form.password}
                onChange={(e) => setForm({ ...form, password: e.target.value })}
                className="w-full px-3 py-2 pr-20 bg-slate-800 border border-slate-700 rounded-lg"
                required
              />
              <button
                type="button"
                onClick={() => setShowPassword((v) => !v)}
                className="absolute right-3 top-1/2 -translate-y-1/2 text-xs text-slate-300 hover:text-white"
              >
                {showPassword ? 'Hide' : 'Show'}
              </button>
            </div>
          ) : (
            <input
              key={field}
              type={field === 'email' ? 'email' : 'text'}
              placeholder={field === 'workspaceName' ? 'Workspace name (optional)' : field.replace(/([A-Z])/g, ' $1')}
              value={form[field]}
              onChange={(e) => setForm({ ...form, [field]: e.target.value })}
              className="w-full px-3 py-2 bg-slate-800 border border-slate-700 rounded-lg capitalize-placeholder"
              required={field !== 'workspaceName'}
            />
          ),
        )}
        <button type="submit" className="w-full py-2 bg-amber-500 text-slate-900 font-semibold rounded-lg hover:bg-amber-400">
          Register
        </button>
        <Link to="/login" className="text-sm text-amber-400 hover:underline">Already have an account?</Link>
      </form>
    </div>
  )
}
