import { NavLink } from 'react-router-dom'
import { PATHS } from '../../routes/paths'
import type { NavItem } from './NavItems'

type SidebarProps = {
  open: boolean
  onClose: () => void
  navItems: NavItem[]
  roleLabel: string
}

export default function Sidebar({ open, onClose, navItems, roleLabel }: SidebarProps) {
  return (
    <>
      {/* Lớp phủ trên mobile/tablet khi mở menu */}
      <div
        className={`fixed inset-0 z-30 bg-black/40 transition-opacity lg:hidden ${
          open ? 'opacity-100' : 'pointer-events-none opacity-0'
        }`}
        onClick={onClose}
        aria-hidden="true"
      />

      <aside
        className={`fixed inset-y-0 left-0 z-40 flex w-64 flex-col bg-primary-dark text-white transition-transform lg:static lg:z-auto lg:w-64 lg:shrink-0 lg:translate-x-0 xl:w-72 ${
          open ? 'translate-x-0' : '-translate-x-full'
        }`}
      >
        <div className="px-6 pb-4 pt-6">
          <h1 className="text-2xl font-bold uppercase leading-tight">
            Quản lý đề tài nghiên cứu khoa học sinh viên
          </h1>
          <p className="mt-2 text-base text-white/70">Hệ thống học thuật</p>
        </div>

        <nav
          aria-label="Menu chức năng"
          className="flex-1 overflow-y-auto px-4 py-2"
        >
          <ul className="space-y-1">
            {navItems.map((item) => (
              <li key={item.to}>
                <NavLink
                  to={item.to}
                  end={item.end}
                  onClick={onClose}
                  className={({ isActive }) =>
                    `flex items-center gap-3 rounded-lg px-3 py-3 text-base transition-colors ${
                      isActive
                        ? 'bg-white/15 font-medium'
                        : 'text-white/90 hover:bg-white/10'
                    }`
                  }
                >
                  <span
                    className="size-2.5 shrink-0 rounded-full bg-white"
                    aria-hidden="true"
                  />
                  <span>{item.label}</span>
                </NavLink>
              </li>
            ))}
          </ul>
          <NavLink
            to={PATHS.notifications}
            onClick={onClose}
            className={({ isActive }) =>
              `mt-3 flex items-center gap-3 rounded-lg px-3 py-3 text-base transition-colors ${
                isActive ? 'bg-white/15 font-medium' : 'text-white/90 hover:bg-white/10'
              }`
            }
          >
            <span className="size-2.5 shrink-0 rounded-full bg-white" aria-hidden="true" />
            Thông báo cá nhân
          </NavLink>
        </nav>

        <div className="mx-6 border-t border-white/20 py-5">
          <p className="text-sm text-white/70">Vai trò</p>
          <p className="text-base font-bold uppercase">{roleLabel}</p>
        </div>
      </aside>
    </>
  )
}
