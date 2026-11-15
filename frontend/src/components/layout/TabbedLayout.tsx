import { useEffect, useState } from 'react'
import { NavLink, Outlet, useLocation } from 'react-router-dom'
import { studentGroupService } from '../../services/studentGroupService'
import { topicApiError } from '../../services/topicService'
import type { MenuTab } from './NavItems'

/** Khung cho một mục sidebar có nhiều chức năng: thanh tab ở trên, nội dung tab bên dưới. */
export default function TabbedLayout({ base, tabs }: { base: string; tabs: MenuTab[] }) {
  const { pathname } = useLocation()
  const [retry, setRetry] = useState(0)
  const [leaderResult, setLeaderResult] = useState<{ key: string; isLeader: boolean; error: string | null } | null>(null)
  const checkLeader = base === '/sinhvien/group-topic'
  const key = `${pathname}|${retry}`

  useEffect(() => {
    if (!checkLeader) return
    let cancelled = false
    studentGroupService.getLeaderGroups()
      .then(groups => {
        if (!cancelled) setLeaderResult({ key, isLeader: groups.length > 0, error: null })
      })
      .catch(error => {
        if (!cancelled) setLeaderResult({ key, isLeader: false, error: topicApiError(error).message })
      })
    return () => { cancelled = true }
  }, [checkLeader, key])

  const leaderStatus = leaderResult?.key === key ? leaderResult : null
  const visibleTabs = checkLeader
    ? tabs.filter(tab => tab.path !== 'proposals' || leaderStatus?.isLeader)
    : tabs

  return (
    <div className="space-y-4">
      <nav aria-label="Chức năng trong mục" className="flex gap-1 overflow-x-auto border-b border-gray-200">
        {visibleTabs.map((tab) => (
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
      {checkLeader && leaderStatus?.error && (
        <div role="alert" className="flex flex-wrap items-center gap-3 text-danger">
          <span>Không thể kiểm tra quyền Chủ nhiệm: {leaderStatus.error}</span>
          <button type="button" onClick={() => setRetry(value => value + 1)}
            className="rounded-lg border border-danger px-3 py-1.5 font-semibold">Thử lại</button>
        </div>
      )}
      <Outlet />
    </div>
  )
}
