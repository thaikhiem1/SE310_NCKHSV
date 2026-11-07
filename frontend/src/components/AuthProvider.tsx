import { useState } from 'react'
import type { ReactNode } from 'react'
import type { LoginResponse } from '../types/auth'
import { getAuthUser, saveAuthUser } from '../utils/authStorage'
import { AuthContext } from '../hooks/useAuthSession'

export default function AuthProvider({ children }: { children: ReactNode }) {
  const [user, setUser] = useState<LoginResponse | null>(() => getAuthUser())

  const signIn = (authenticatedUser: LoginResponse) => {
    saveAuthUser(authenticatedUser)
    setUser(authenticatedUser)
  }

  return (
    <AuthContext.Provider value={{ user, signIn }}>
      {children}
    </AuthContext.Provider>
  )
}
