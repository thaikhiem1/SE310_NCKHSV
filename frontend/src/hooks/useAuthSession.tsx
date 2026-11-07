import { createContext, useContext } from 'react'
import type { LoginResponse } from '../types/auth'

type AuthSessionValue = {
  user: LoginResponse | null
  signIn: (user: LoginResponse) => void
  signOut: () => Promise<void>
}

export const AuthContext = createContext<AuthSessionValue | null>(null)

export function useAuthSession() {
  const value = useContext(AuthContext)
  if (!value) throw new Error('AuthProvider is required')
  return value
}
