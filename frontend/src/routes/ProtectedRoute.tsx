import type { ReactNode } from 'react'
import { Navigate } from 'react-router-dom'
import { useAuthSession } from '../hooks/useAuthSession'
import type { VaiTroHeThong } from '../types/auth'
import { getHomePathByRole } from '../utils/roleRoutes'

type ProtectedRouteProps = {
  role: VaiTroHeThong
  children: ReactNode
}

export default function ProtectedRoute({ role, children }: ProtectedRouteProps) {
  const { user } = useAuthSession()

  if (!user) {
    return <Navigate to="/login" replace />
  }

  if (user.role !== role) {
    return <Navigate to={getHomePathByRole(user.role)} replace />
  }

  return children
}
