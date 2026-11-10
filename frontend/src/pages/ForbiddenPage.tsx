import { Link } from 'react-router-dom'
import { useAuthSession } from '../hooks/useAuthSession'
import { getHomePathByRole } from '../utils/roleRoutes'

export default function ForbiddenPage() {
  const { user } = useAuthSession()
  return (
    <div className="rounded-2xl border border-gray-200 bg-white p-6 shadow-sm sm:p-8" role="alert">
      <h2 className="text-2xl font-bold">Không có quyền truy cập</h2>
      <p className="mt-2 text-base text-pending">Tài khoản của bạn không được phép xem trang này.</p>
      {user && (
        <Link to={getHomePathByRole(user.role)} className="mt-4 inline-block font-medium text-primary hover:underline">
          Về trang chủ
        </Link>
      )}
    </div>
  )
}
