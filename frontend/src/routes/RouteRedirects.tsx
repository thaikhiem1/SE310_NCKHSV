import type { ReactNode } from 'react'
import { Navigate } from 'react-router-dom'
import { useAuthSession } from '../hooks/useAuthSession'
import AlreadySignedInPage from '../pages/AlreadySignedInPage'
import WelcomePage from '../pages/WelcomePage'
import { getHomePathByRole } from '../utils/roleRoutes'

/** "/": đã đăng nhập thì về trang chủ theo vai trò, chưa thì hiện trang giới thiệu. */
export function RootRedirect() {
  const { user } = useAuthSession()
  if (!user) return <WelcomePage />
  return <Navigate to={getHomePathByRole(user.role)} replace />
}

/** Trang chỉ dành cho khách (đăng nhập): đã đăng nhập thì hỏi quay lại hoặc đăng xuất. */
export function GuestRoute({ children }: { children: ReactNode }) {
  const { user } = useAuthSession()
  if (user) return <AlreadySignedInPage />
  return children
}
