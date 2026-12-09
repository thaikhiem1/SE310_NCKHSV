import { useState } from 'react'
import type { ReactNode } from 'react'
import type { LoginResponse } from '../types/auth'
import { clearAuthUser, getAuthUser, saveAuthUser } from '../utils/authStorage'
import { AuthContext } from '../hooks/useAuthSession'
import { logout } from '../services/authService'

export default function AuthProvider({ children }: { children: ReactNode }) {
  const [user, setUser] = useState<LoginResponse | null>(() => getAuthUser())

  const signIn = (authenticatedUser: LoginResponse) => {
    saveAuthUser(authenticatedUser)
    setUser(authenticatedUser)
  }

  const signOut = async () => {
    await logout()
    clearAuthUser()
    setUser(null)
  }

  return (
    <AuthContext.Provider value={{ user, signIn, signOut }}>
      {children}
    </AuthContext.Provider>
  )
}
