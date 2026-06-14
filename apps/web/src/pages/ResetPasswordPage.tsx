import { useState } from 'react'
import { Link, useSearchParams } from 'react-router-dom'
import { api } from '../lib/api'

export function ResetPasswordPage() {
  const [params] = useSearchParams()
  const token = params.get('token') ?? ''
  const [password, setPassword] = useState('')
  const [showPassword, setShowPassword] = useState(false)
  const [done, setDone] = useState(false)
  const [error, setError] = useState('')

  const submit = async (e: React.FormEvent) => {
    e.preventDefault()
    try {
      await api.post('/auth/reset-password', { token, newPassword: password })
      setDone(true)
    } catch {
      setError('Invalid or expired token')
    }
  }

  return (
    <div className="min-h-screen flex items-center justify-center p-4">
      <form onSubmit={submit} className="w-full max-w-md bg-slate-900 border border-slate-800 rounded-xl p-8 space-y-4">
        <h1 className="text-xl font-bold">Set new password</h1>
        {done ? (
          <Link to="/login" className="text-amber-400 hover:underline">Sign in</Link>
        ) : (
          <>
            {error && <p className="text-red-400 text-sm">{error}</p>}
            <div className="relative">
              <input
                type={showPassword ? 'text' : 'password'}
                placeholder="New password"
                value={password}
                onChange={(e) => setPassword(e.target.value)}
                className="w-full px-3 py-2 pr-20 bg-slate-800 border border-slate-700 rounded-lg"
                required
                minLength={8}
              />
              <button
                type="button"
                onClick={() => setShowPassword((v) => !v)}
                className="absolute right-3 top-1/2 -translate-y-1/2 text-xs text-slate-300 hover:text-white"
              >
                {showPassword ? 'Hide' : 'Show'}
              </button>
            </div>
            <button type="submit" className="w-full py-2 bg-amber-500 text-slate-900 font-semibold rounded-lg">
              Update password
            </button>
          </>
        )}
      </form>
    </div>
  )
}
