import { useEffect, useState } from 'react'
import { Outlet, useLocation } from 'react-router-dom'
import Sidebar from '../components/layout/Sidebar'
import Topbar from '../components/layout/Topbar'
import NotificationBadgeProvider from '../components/notifications/NotificationBadgeProvider'
import { roleLayoutConfig } from '../components/layout/roleLayoutConfig'
import type { VaiTroHeThong } from '../types/auth'
import { PATHS } from '../routes/paths'

/** Khung chung cho mọi vai trò: sidebar theo menu của vai trò, topbar, vùng nội dung. */
export default function RoleLayout({ role }: { role: VaiTroHeThong }) {
  const { navItems, roleLabel, defaultTitle } = roleLayoutConfig[role]
  const [menuOpen, setMenuOpen] = useState(false)
  const { pathname } = useLocation()

  const sharedTitles: Record<string, string> = {
    [PATHS.notifications]: 'Thông báo',
    [PATHS.profile]: 'Thông tin cá nhân',
    [PATHS.forbidden]: 'Không có quyền truy cập',
  }
  const current = navItems.find(
    (item) => pathname === item.to || pathname.startsWith(`${item.to}/`),
  )

  // Đóng menu mobile bằng phím Esc.
  useEffect(() => {
    if (!menuOpen) return
    const handleKeyDown = (event: KeyboardEvent) => {
      if (event.key === 'Escape') setMenuOpen(false)
    }
    window.addEventListener('keydown', handleKeyDown)
    return () => window.removeEventListener('keydown', handleKeyDown)
  }, [menuOpen])

  return (
    <NotificationBadgeProvider>
      <div className="flex min-h-screen bg-page text-ink">
        <Sidebar
          open={menuOpen}
          onClose={() => setMenuOpen(false)}
          navItems={navItems}
          roleLabel={roleLabel}
        />

        <div className="flex min-w-0 flex-1 flex-col">
          <Topbar
            title={current?.title ?? current?.label ?? sharedTitles[pathname] ??
              (pathname.startsWith('/topics/') ? 'Chi tiết đề tài nghiên cứu' : defaultTitle)}
            onMenuClick={() => setMenuOpen(true)}
          />
          <main className="flex-1 p-4 sm:p-6">
            <Outlet />
          </main>
        </div>
      </div>
    </NotificationBadgeProvider>
  )
}
