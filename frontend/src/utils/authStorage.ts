import type { LoginResponse } from '../types/auth'

const AUTH_STORAGE_KEY = 'nckh.auth.user'

export function saveAuthUser(user: LoginResponse): void {
  sessionStorage.setItem(AUTH_STORAGE_KEY, JSON.stringify(user))
}

export function getAuthUser(): LoginResponse | null {
  const raw = sessionStorage.getItem(AUTH_STORAGE_KEY)
  if (!raw) return null

  try {
    const user = JSON.parse(raw) as LoginResponse
    if (Date.parse(user.expiresAt) <= Date.now()) {
      sessionStorage.removeItem(AUTH_STORAGE_KEY)
      return null
    }
    return user
  } catch {
    sessionStorage.removeItem(AUTH_STORAGE_KEY)
    return null
  }
}

export function clearAuthUser(): void {
  sessionStorage.removeItem(AUTH_STORAGE_KEY)
}
