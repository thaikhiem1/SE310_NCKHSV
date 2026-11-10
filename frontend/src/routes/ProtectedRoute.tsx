import type { ReactNode } from 'react'
import { Navigate } from 'react-router-dom'
import { useAuthSession } from '../hooks/useAuthSession'
import type { VaiTroHeThong } from '../types/auth'
import { PATHS } from './paths'

type ProtectedRouteProps = {
  /** Vai trò được phép. Bỏ trống nếu chỉ cần đã đăng nhập (trang dùng chung). */
  role?: VaiTroHeThong
  children: ReactNode
}

export default function ProtectedRoute({ role, children }: ProtectedRouteProps) {
  const { user } = useAuthSession()

  if (!user) return <Navigate to={PATHS.login} replace />
  if (role !== undefined && user.role !== role) {
    return <Navigate to={PATHS.forbidden} replace />
  }
  return children
}
