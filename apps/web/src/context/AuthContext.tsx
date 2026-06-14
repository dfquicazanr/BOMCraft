import { createContext, useContext, useEffect, useState, type ReactNode } from 'react'
import axios from 'axios'
import { api, getStoredAuth, setStoredAuth } from '../lib/api'
import type { AuthResponse } from '../lib/types'

interface AuthContextValue {
  user: AuthResponse | null
  login: (email: string, password: string) => Promise<void>
  register: (email: string, password: string, displayName: string, workspaceName?: string) => Promise<void>
  logout: () => Promise<void>
  setAuth: (auth: AuthResponse) => void
}

const AuthContext = createContext<AuthContextValue | null>(null)

export function AuthProvider({ children }: { children: ReactNode }) {
  const [user, setUser] = useState<AuthResponse | null>(getStoredAuth())

  useEffect(() => {
    setStoredAuth(user)
  }, [user])

  useEffect(() => {
    const onCleared = () => setUser(null)
    window.addEventListener('bomcraft:auth-cleared', onCleared)
    return () => window.removeEventListener('bomcraft:auth-cleared', onCleared)
  }, [])

  const login = async (email: string, password: string) => {
    try {
      const { data } = await api.post<AuthResponse>('/auth/login', { email, passphrase: password })
      setUser(data)
    } catch (error) {
      throw new Error(getApiErrorMessage(error, 'Invalid email or password'))
    }
  }

  const register = async (email: string, password: string, displayName: string, workspaceName?: string) => {
    try {
      const { data } = await api.post<AuthResponse>('/auth/register', { email, passphrase: password, displayName, workspaceName })
      setUser(data)
    } catch (error) {
      throw new Error(getApiErrorMessage(error, 'Registration failed. Use 8+ chars with upper, lower, digit, and symbol.'))
    }
  }

  const logout = async () => {
    const auth = getStoredAuth()
    setUser(null)
    if (auth?.refreshToken) {
      try {
        await api.post('/auth/logout', { refreshToken: auth.refreshToken })
      } catch {
        /* ignore — session cleared locally */
      }
    }
  }

  return (
    <AuthContext.Provider value={{ user, login, register, logout, setAuth: setUser }}>
      {children}
    </AuthContext.Provider>
  )
}

export function useAuth() {
  const ctx = useContext(AuthContext)
  if (!ctx) throw new Error('useAuth must be used within AuthProvider')
  return ctx
}

function getApiErrorMessage(error: unknown, fallback: string): string {
  if (!axios.isAxiosError(error)) return fallback

  const data = error.response?.data as
    | { message?: string; errors?: string[] }
    | undefined

  if (data?.message) {
    if (Array.isArray(data.errors) && data.errors.length > 0) {
      return `${data.message}: ${data.errors.join(' ')}`
    }
    return data.message
  }

  return fallback
}
