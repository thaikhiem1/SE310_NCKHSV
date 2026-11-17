import { useCallback, useEffect, useState } from 'react'
import { NavLink, Outlet, useLocation } from 'react-router-dom'
import type { MenuTab } from './NavItems'
import { StudentActiveRoundProvider, useStudentActiveRound } from '../../pages/groupResearch/StudentActiveRound'
import { groupResearchService } from '../../services/groupResearchService'
import { studentGroupService } from '../../services/studentGroupService'
import { topicApiError } from '../../services/topicService'

function TabNavigation({ base, tabs }: { base: string; tabs: MenuTab[] }) {
  return <div className="space-y-4">
    <nav aria-label="Chức năng trong mục" className="flex gap-1 overflow-x-auto border-b border-gray-200">
      {tabs.map(tab => <NavLink key={tab.path} to={`${base}/${tab.path}`}
        className={({ isActive }) => `-mb-px shrink-0 border-b-2 px-4 py-3 text-base transition-colors ${isActive
          ? 'border-primary font-semibold text-primary' : 'border-transparent text-pending hover:text-ink'}`}>
        {tab.label}
      </NavLink>)}
    </nav>
    <Outlet />
  </div>
}

function StudentGroupNavigation({ base, tabs }: { base: string; tabs: MenuTab[] }) {
  const { round, loading } = useStudentActiveRound()
  const { pathname } = useLocation()
  const [joined, setJoined] = useState(false)
  const [pending, setPending] = useState(0)
  const [retry, setRetry] = useState(0)
  const [leaderResult, setLeaderResult] = useState<{ key: string; isLeader: boolean; error: string | null } | null>(null)
  const leaderKey = `${pathname}|${retry}`
  const update = useCallback(async () => {
    if (!round) { setJoined(false); setPending(0); return }
    try {
      const [groups, invitations] = await Promise.all([
        groupResearchService.groups(round.maDot), groupResearchService.invitations(),
      ])
      const isMember = groups.some(group => group.maDot === round.maDot)
      setJoined(isMember)
      setPending(isMember ? 0 : invitations.filter(inv => inv.maDot === round.maDot).length)
    } catch {
      // On API failure, do not display a potentially stale invitation count.
      setPending(0)
    }
  }, [round?.maDot]) // eslint-disable-line react-hooks/exhaustive-deps

  useEffect(() => { if (!loading) void update() }, [update, loading, pathname])
  useEffect(() => {
    let cancelled = false
    studentGroupService.getLeaderGroups()
      .then(groups => {
        if (!cancelled) setLeaderResult({ key: leaderKey, isLeader: groups.length > 0, error: null })
      })
      .catch(error => {
        if (!cancelled) setLeaderResult({ key: leaderKey, isLeader: false, error: topicApiError(error).message })
      })
    return () => { cancelled = true }
  }, [leaderKey])
  useEffect(() => {
    const refresh = () => { void update() }
    window.addEventListener('focus', refresh)
    window.addEventListener('group-research-updated', refresh)
    return () => {
      window.removeEventListener('focus', refresh)
      window.removeEventListener('group-research-updated', refresh)
    }
  }, [update])

  const leaderStatus = leaderResult?.key === leaderKey ? leaderResult : null
  const visible = tabs.filter(tab =>
    (tab.path !== 'invitations' || (!joined && !!round))
    // Mọi thành viên đã vào nhóm đều xem được đề tài của nhóm; chỉ chủ nhiệm mới soạn và gửi đề xuất.
    && (tab.path !== 'proposals' || joined))
    .map(tab => {
      if (tab.path === 'invitations' && pending > 0) return { ...tab, label: `${tab.label} (${pending})` }
      if (tab.path === 'proposals' && !leaderStatus?.isLeader) return { ...tab, label: 'Đề tài của nhóm' }
      return tab
    })
  return <div className="space-y-4">
    <TabNavigation base={base} tabs={visible} />
    {leaderStatus?.error && (
      <div role="alert" className="flex flex-wrap items-center gap-3 text-danger">
        <span>Không thể kiểm tra quyền Chủ nhiệm: {leaderStatus.error}</span>
        <button type="button" onClick={() => setRetry(value => value + 1)}
          className="rounded-lg border border-danger px-3 py-1.5 font-semibold">Thử lại</button>
      </div>
    )}
  </div>
}

export default function TabbedLayout({ base, tabs }: { base: string; tabs: MenuTab[] }) {
  return base === '/sinhvien/group-topic'
    ? <StudentActiveRoundProvider><StudentGroupNavigation base={base} tabs={tabs} /></StudentActiveRoundProvider>
    : <TabNavigation base={base} tabs={tabs} />
}
