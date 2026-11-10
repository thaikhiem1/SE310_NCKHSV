import { Navigate } from 'react-router-dom'
import { useAuthSession } from '../hooks/useAuthSession'
import { PATHS } from '../routes/paths'
import RoleLayout from './RoleLayout'

/** Khung của vai trò đang đăng nhập, dùng cho các trang chung như /notifications, /profile. */
export default function CurrentRoleLayout() {
  const { user } = useAuthSession()
  if (!user) return <Navigate to={PATHS.login} replace />
  return <RoleLayout role={user.role} />
}
