import { Link, Navigate } from 'react-router-dom'
import { useAuthSession } from '../hooks/useAuthSession'
import { PATHS } from '../routes/paths'
import { getHomePathByRole } from '../utils/roleRoutes'

export default function NotFoundPage() {
  const { user } = useAuthSession()
  if (!user) return <Navigate to={PATHS.login} replace />
  return (
    <main className="grid min-h-screen place-items-center bg-page p-6 text-ink">
      <div className="max-w-md rounded-2xl border border-gray-200 bg-white p-8 text-center shadow-sm">
        <h1 className="text-3xl font-bold">404</h1>
        <p className="mt-2 text-base text-pending">Không tìm thấy trang bạn yêu cầu.</p>
        <Link to={getHomePathByRole(user.role)} className="mt-4 inline-block font-medium text-primary hover:underline">
          Về trang chủ
        </Link>
      </div>
    </main>
  )
}
