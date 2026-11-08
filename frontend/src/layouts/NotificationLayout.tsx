import { useEffect, useState } from 'react'
import { Link, NavLink, Outlet } from 'react-router-dom'
import Topbar from '../components/layout/Topbar'
import { useNotificationSession } from '../hooks/useNotificationSession'

// Hộp thư dùng cho mọi vai trò, cùng màu và kích thước bố cục với AdminLayout.
export default function NotificationLayout() {
  const { user, unread } = useNotificationSession()
  const [menuOpen, setMenuOpen] = useState(false)
  useEffect(() => {
    if (!menuOpen) return
    const handleKeyDown = (event: KeyboardEvent) => {
      if (event.key === 'Escape') setMenuOpen(false)
    }
    window.addEventListener('keydown', handleKeyDown)
    return () => window.removeEventListener('keydown', handleKeyDown)
  }, [menuOpen])
  return (
    <div className="flex min-h-screen bg-page text-ink">
      <button
        type="button"
        aria-label="Đóng menu"
        onClick={() => setMenuOpen(false)}
        className={`fixed inset-0 z-30 bg-black/40 lg:hidden ${menuOpen ? '' : 'pointer-events-none opacity-0'}`}
      />
      <aside
        className={`fixed inset-y-0 left-0 z-40 flex w-64 flex-col bg-primary-dark text-white transition-transform lg:static lg:z-auto lg:shrink-0 lg:translate-x-0 xl:w-72 ${menuOpen ? 'translate-x-0' : '-translate-x-full'}`}
      >
        <div className="px-6 pb-4 pt-6">
          <Link to="/" className="text-2xl font-bold uppercase leading-tight">
            Quản lý đề tài nghiên cứu khoa học sinh viên
          </Link>
          <p className="mt-2 text-base text-white/70">Hệ thống học thuật</p>
        </div>
        <nav
          aria-label="Menu thông báo"
          className="flex-1 space-y-1 overflow-y-auto px-4 py-2"
        >
          <Link
            to="/"
            onClick={() => setMenuOpen(false)}
            className="flex items-center gap-3 rounded-lg px-3 py-3 text-base text-white/90 hover:bg-white/10"
          >
            <span
              className="size-2.5 rounded-full bg-white"
              aria-hidden="true"
            />
            Trang chủ
          </Link>
          <NavLink
            to="/notifications"
            onClick={() => setMenuOpen(false)}
            className={({ isActive }) =>
              `flex items-center gap-3 rounded-lg px-3 py-3 text-base font-medium ${
                isActive ? 'bg-white/15' : 'text-white/90 hover:bg-white/10'
              }`
            }
          >
            <span
              className="size-2.5 rounded-full bg-white"
              aria-hidden="true"
            />
            Thông báo <span className="ml-auto text-sm">{unread}</span>
          </NavLink>
          <NavLink
            to="/profile"
            onClick={() => setMenuOpen(false)}
            className={({ isActive }) =>
              `flex items-center gap-3 rounded-lg px-3 py-3 text-base font-medium ${
                isActive ? 'bg-white/15' : 'text-white/90 hover:bg-white/10'
              }`
            }
          >
            <span
              className="size-2.5 rounded-full bg-white"
              aria-hidden="true"
            />
            Thông tin cá nhân
          </NavLink>
          {user.vaiTro === 'Admin' && (
            <Link
              to="/admin/notification-config"
              onClick={() => setMenuOpen(false)}
              className="flex items-center gap-3 rounded-lg px-3 py-3 text-base text-white/90 hover:bg-white/10"
            >
              <span
                className="size-2.5 rounded-full bg-white"
                aria-hidden="true"
              />
              Mẫu thông báo
            </Link>
          )}
        </nav>
        <div className="mx-6 border-t border-white/20 py-5">
          <p className="text-sm text-white/70">Vai trò</p>
          <p className="text-base font-bold uppercase">{user.vaiTro}</p>
        </div>
      </aside>
      <div className="flex min-w-0 flex-1 flex-col">
        <Topbar title="Thông báo" onMenuClick={() => setMenuOpen(true)} />
        <main className="flex-1 p-4 sm:p-6">
          <Outlet />
        </main>
      </div>
    </div>
  )
}
