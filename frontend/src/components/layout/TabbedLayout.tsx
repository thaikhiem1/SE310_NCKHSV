import { useCallback, useEffect, useState } from 'react'
import { NavLink, Outlet, useLocation } from 'react-router-dom'
import type { MenuTab } from './NavItems'
import { StudentActiveRoundProvider, useStudentActiveRound } from '../../pages/groupResearch/StudentActiveRound'
import { groupResearchService } from '../../services/groupResearchService'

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
    const refresh = () => { void update() }
    window.addEventListener('focus', refresh)
    window.addEventListener('group-research-updated', refresh)
    return () => {
      window.removeEventListener('focus', refresh)
      window.removeEventListener('group-research-updated', refresh)
    }
  }, [update])

  const visible = tabs.filter(tab => tab.path !== 'invitations' || (!joined && !!round))
    .map(tab => tab.path === 'invitations' && pending > 0 ? { ...tab, label: `${tab.label} (${pending})` } : tab)
  return <TabNavigation base={base} tabs={visible} />
}

export default function TabbedLayout({ base, tabs }: { base: string; tabs: MenuTab[] }) {
  return base === '/sinhvien/group-topic'
    ? <StudentActiveRoundProvider><StudentGroupNavigation base={base} tabs={tabs} /></StudentActiveRoundProvider>
    : <TabNavigation base={base} tabs={tabs} />
}
