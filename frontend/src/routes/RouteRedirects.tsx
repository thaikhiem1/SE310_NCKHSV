import type { ReactNode } from 'react'
import { Navigate } from 'react-router-dom'
import { useAuthSession } from '../hooks/useAuthSession'
import AlreadySignedInPage from '../pages/AlreadySignedInPage'
import WelcomePage from '../pages/WelcomePage'
import { getHomePathByRole } from '../utils/roleRoutes'
import { PATHS } from './paths'

/** "/": đã đăng nhập thì về trang chủ theo vai trò (hoặc ép đổi mật khẩu nếu đang dùng mật khẩu tạm). */
export function RootRedirect() {
  const { user } = useAuthSession()
  if (!user) return <WelcomePage />
  if (user.phaiDoiMatKhau) return <Navigate to={PATHS.changePassword} replace />
  return <Navigate to={getHomePathByRole(user.role)} replace />
}

/** Trang chỉ dành cho khách (đăng nhập): đã đăng nhập thì hỏi quay lại hoặc đăng xuất. */
export function GuestRoute({ children }: { children: ReactNode }) {
  const { user } = useAuthSession()
  if (user) return <AlreadySignedInPage />
  return children
}
