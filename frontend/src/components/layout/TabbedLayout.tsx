import { NavLink, Outlet } from 'react-router-dom'
import type { MenuTab } from './NavItems'

/** Khung cho một mục sidebar có nhiều chức năng: thanh tab ở trên, nội dung tab bên dưới. */
export default function TabbedLayout({ base, tabs }: { base: string; tabs: MenuTab[] }) {
  return (
    <div className="space-y-4">
      <nav aria-label="Chức năng trong mục" className="flex gap-1 overflow-x-auto border-b border-gray-200">
        {tabs.map((tab) => (
          <NavLink
            key={tab.path}
            to={`${base}/${tab.path}`}
            className={({ isActive }) =>
              `-mb-px shrink-0 border-b-2 px-4 py-3 text-base transition-colors ${
                isActive
                  ? 'border-primary font-semibold text-primary'
                  : 'border-transparent text-pending hover:text-ink'
              }`
            }
          >
            {tab.label}
          </NavLink>
        ))}
      </nav>
      <Outlet />
    </div>
  )
}
