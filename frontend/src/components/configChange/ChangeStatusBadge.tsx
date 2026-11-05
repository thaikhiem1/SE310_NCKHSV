import { CHANGE_STATUS_LABELS, type ChangeStatus } from '../../types/configChangeRequest'

const style: Record<ChangeStatus, { badge: string; dot: string }> = {
  ChoDuyet: { badge: 'bg-warning/15 text-warning', dot: 'bg-warning' },
  DaDuyet: { badge: 'bg-success/10 text-success', dot: 'bg-success' },
  TuChoi: { badge: 'bg-danger/10 text-danger', dot: 'bg-danger' },
}

export default function ChangeStatusBadge({ status }: { status: ChangeStatus }) {
  return (
    <span
      className={`inline-flex items-center gap-1.5 whitespace-nowrap rounded-full px-3 py-1 text-sm font-bold uppercase ${style[status].badge}`}
    >
      <span className={`size-2 rounded-full ${style[status].dot}`} aria-hidden="true" />
      {CHANGE_STATUS_LABELS[status]}
    </span>
  )
}
