import { Link, Outlet } from 'react-router-dom'

export default function MainLayout() {
  return (
    <div className="min-h-screen bg-gray-50 text-gray-800">
      <header className="flex items-center justify-between bg-blue-900 px-8 py-4">
        <Link to="/" className="font-semibold text-white">
          NCKH Management
        </Link>
        <Link to="/notifications" className="text-sm text-white">
          Thông báo
        </Link>
      </header>
      <main className="mx-auto max-w-5xl p-8">
        <Outlet />
      </main>
    </div>
  )
}
