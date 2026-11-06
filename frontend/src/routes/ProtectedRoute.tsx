import type { ReactNode } from 'react'
import { Navigate } from 'react-router-dom'
import type { VaiTroHeThong } from '../types/auth'
import { getAuthUser } from '../utils/authStorage'
import { getHomePathByRole } from '../utils/roleRoutes'

type ProtectedRouteProps = {
  role: VaiTroHeThong
  children: ReactNode
}

export default function ProtectedRoute({ role, children }: ProtectedRouteProps) {
  const user = getAuthUser()

  if (!user) {
    return <Navigate to="/login" replace />
  }

  if (user.role !== role) {
    return <Navigate to={getHomePathByRole(user.role)} replace />
  }

  return children
}
