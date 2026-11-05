import { useEffect, useState } from 'react'
import { Outlet, useLocation } from 'react-router-dom'
import AdminSidebar from '../components/layout/AdminSidebar'
import AdminTopbar from '../components/layout/AdminTopbar'
import { adminNavItems } from '../components/layout/adminNavItems'

export default function AdminLayout() {
  const [menuOpen, setMenuOpen] = useState(false)
  const { pathname } = useLocation()

  const current = adminNavItems.find(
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
    <div className="flex min-h-screen bg-page text-ink">
      <AdminSidebar open={menuOpen} onClose={() => setMenuOpen(false)} />

      <div className="flex min-w-0 flex-1 flex-col">
        <AdminTopbar
          title={current?.title ?? current?.label ?? 'Quản trị'}
          onMenuClick={() => setMenuOpen(true)}
        />
        <main className="flex-1 p-4 sm:p-6">
          <Outlet />
        </main>
      </div>
    </div>
  )
}
