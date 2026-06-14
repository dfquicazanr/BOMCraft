import axios, { type AxiosError } from 'axios'
import type { AuthResponse } from './types'

const STORAGE_KEY = 'bomcraft_auth'

export function getStoredAuth(): AuthResponse | null {
  const raw = localStorage.getItem(STORAGE_KEY)
  if (!raw) return null
  try {
    return JSON.parse(raw) as AuthResponse
  } catch {
    return null
  }
}

export function setStoredAuth(auth: AuthResponse | null) {
  if (auth) localStorage.setItem(STORAGE_KEY, JSON.stringify(auth))
  else localStorage.removeItem(STORAGE_KEY)
}

export function clearStoredAuth() {
  setStoredAuth(null)
  window.dispatchEvent(new Event('bomcraft:auth-cleared'))
}

function isAuthRoute(url?: string) {
  if (!url) return false
  return (
    url.includes('/auth/login') ||
    url.includes('/auth/register') ||
    url.includes('/auth/refresh') ||
    url.includes('/auth/logout')
  )
}

export const api = axios.create({
  baseURL: '/api',
  headers: { 'Content-Type': 'application/json' },
})

api.interceptors.request.use((config) => {
  if (!isAuthRoute(config.url)) {
    const auth = getStoredAuth()
    if (auth?.accessToken) {
      config.headers.Authorization = `Bearer ${auth.accessToken}`
    }
  }
  return config
})

let refreshing: Promise<AuthResponse | null> | null = null

api.interceptors.response.use(
  (r) => r,
  async (error: AxiosError) => {
    const original = error.config
    if (error.response?.status !== 401 || !original || (original as { _retry?: boolean })._retry) {
      return Promise.reject(error)
    }

    if (isAuthRoute(original.url)) {
      clearStoredAuth()
      window.location.replace('/login')
      return Promise.reject(error)
    }

    const auth = getStoredAuth()
    if (!auth?.refreshToken) {
      clearStoredAuth()
      window.location.replace('/login')
      return Promise.reject(error)
    }

    if (!refreshing) {
      refreshing = api
        .post<AuthResponse>('/auth/refresh', { refreshToken: auth.refreshToken })
        .then((res) => {
          const updated = { ...auth, ...res.data, refreshToken: res.data.refreshToken || auth.refreshToken }
          setStoredAuth(updated)
          return updated
        })
        .catch(() => {
          clearStoredAuth()
          window.location.replace('/login')
          return null
        })
        .finally(() => {
          refreshing = null
        })
    }

    const updated = await refreshing
    if (!updated) return Promise.reject(error)
    ;(original as { _retry?: boolean })._retry = true
    original.headers.Authorization = `Bearer ${updated.accessToken}`
    return api(original)
  },
)
