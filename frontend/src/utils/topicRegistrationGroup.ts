import type { StudentLeaderGroup } from '../types/studentTopic'
import type { TopicPeriodOption } from '../types/topic'

export type ActiveLeaderGroupResult =
  | { kind: 'found'; group: StudentLeaderGroup }
  | { kind: 'missing' }
  | { kind: 'ambiguous' }

export function resolveActiveLeaderGroup(
  groups: StudentLeaderGroup[], periods: TopicPeriodOption[],
): ActiveLeaderGroupResult {
  const activePeriodIds = new Set(periods.filter(period => period.dangKichHoat).map(period => period.maDot))
  const matches = groups.filter(group => activePeriodIds.has(group.maDot))
  if (matches.length === 0) return { kind: 'missing' }
  if (matches.length > 1 || activePeriodIds.size > 1) return { kind: 'ambiguous' }
  return { kind: 'found', group: matches[0] }
}

export type RegistrationGroupResult =
  | { kind: 'ready'; group: StudentLeaderGroup }
  | { kind: 'missing' }
  | { kind: 'ambiguous' }
  | { kind: 'ineligible'; reasons: string[] }

export function resolveRegistrationGroup(groups: StudentLeaderGroup[], periodId: number): RegistrationGroupResult {
  const matches = groups.filter(group => group.maDot === periodId)
  if (matches.length === 0) return { kind: 'missing' }
  if (matches.length > 1) return { kind: 'ambiguous' }
  const group = matches[0]
  if (!group.duDieuKien) return { kind: 'ineligible', reasons: group.lyDoChuaDuDieuKien }
  return { kind: 'ready', group }
}
