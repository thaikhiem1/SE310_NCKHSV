import { useEffect, useState } from 'react'
import { Outlet, useLocation } from 'react-router-dom'
import SVSidebar from '../components/layout/SVSidebar'
import Topbar from '../components/layout/Topbar'
import { svNavItems } from '../components/layout/NavItems'

export default function SVLayout() {
  const [menuOpen, setMenuOpen] = useState(false)
  const { pathname } = useLocation()

  const current = svNavItems.find((item) =>
    pathname === item.to || pathname.startsWith(`${item.to}/`),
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
      <SVSidebar open={menuOpen} onClose={() => setMenuOpen(false)} />

      <div className="flex min-w-0 flex-1 flex-col">
        <Topbar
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
