import type { ReactNode } from 'react'
import { Navigate, Route } from 'react-router-dom'
import TabbedLayout from '../components/layout/TabbedLayout'
import type { NavItem } from '../components/layout/NavItems'
import AdminPlaceholderPage from '../pages/admin/AdminPlaceholderPage'

/**
 * Sinh route con từ menu của vai trò. `base` là tiền tố của nhóm vai trò (ví dụ /khoa).
 * `pages` ghép trang thật theo đường dẫn đầy đủ; `null` nghĩa là route này khai báo ở nơi khác;
 * không có trong `pages` thì hiện trang "đang phát triển".
 */
export function menuRoutes(base: string, items: NavItem[], pages: Record<string, ReactNode | null> = {}) {
  const rel = (full: string) => full.slice(base.length + 1)
  const page = (full: string) =>
    pages[full] === undefined ? <AdminPlaceholderPage /> : pages[full]

  return items.flatMap((item) => {
    if (item.tabs) {
      return (
        <Route
          key={item.to}
          path={rel(item.to)}
          element={<TabbedLayout base={item.to} tabs={item.tabs} />}
        >
          <Route index element={<Navigate to={item.tabs[0].path} replace />} />
          {item.tabs.map((tab) => (
            <Route key={tab.path} path={tab.path} element={page(`${item.to}/${tab.path}`)} />
          ))}
        </Route>
      )
    }
    if (pages[item.to] === null) return []
    return <Route key={item.to} path={rel(item.to)} element={page(item.to)} />
  })
}
