import { useState } from 'react'
import { Link } from 'react-router-dom'
import { api } from '../lib/api'

export function ForgotPasswordPage() {
  const [email, setEmail] = useState('')
  const [sent, setSent] = useState(false)

  const submit = async (e: React.FormEvent) => {
    e.preventDefault()
    await api.post('/auth/forgot-password', { email })
    setSent(true)
  }

  return (
    <div className="min-h-screen flex items-center justify-center p-4">
      <form onSubmit={submit} className="w-full max-w-md bg-slate-900 border border-slate-800 rounded-xl p-8 space-y-4">
        <h1 className="text-xl font-bold">Reset password</h1>
        {sent ? (
          <p className="text-slate-300">If the email exists, check the API logs for the reset link (dev mode).</p>
        ) : (
          <>
            <input
              type="email"
              placeholder="Email"
              value={email}
              onChange={(e) => setEmail(e.target.value)}
              className="w-full px-3 py-2 bg-slate-800 border border-slate-700 rounded-lg"
              required
            />
            <button type="submit" className="w-full py-2 bg-amber-500 text-slate-900 font-semibold rounded-lg">
              Send reset link
            </button>
          </>
        )}
        <Link to="/login" className="text-sm text-amber-400 hover:underline">Back to login</Link>
      </form>
    </div>
  )
}
