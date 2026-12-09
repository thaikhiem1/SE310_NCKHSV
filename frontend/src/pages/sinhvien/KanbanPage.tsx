import { useCallback, useEffect, useState } from 'react'
import KanbanBoard from '../../components/kanban/KanbanBoard'
import { kanbanService, type KanbanTopic } from '../../services/kanbanService'
import { getErrorMessage } from '../../utils/getErrorMessage'
import { toast } from '../../utils/toast'
import { topicStatusLabel } from '../../utils/topicDisplay'
import { panel, secondary } from '../groupResearch/shared'

/** Kanban của sinh viên: bảng của đề tài của nhóm; sau giai đoạn thực hiện bảng chỉ còn xem. */
export default function KanbanPage() {
  const [topics, setTopics] = useState<KanbanTopic[] | null>(null)
  const [refreshing, setRefreshing] = useState(false)
  const [version, setVersion] = useState(0)
  const load = useCallback(async () => {
    try {
      setTopics(await kanbanService.topics())
      return true
    } catch (e) {
      toast.error(getErrorMessage(e))
      setTopics(previous => previous ?? [])
      return false
    }
  }, [])
  useEffect(() => { void load() }, [load])
  const refresh = async () => {
    setRefreshing(true)
    try { if (await load()) setVersion(v => v + 1) }
    finally { setRefreshing(false) }
  }
  const topic = topics?.[0]
  return (
    <div className="space-y-4">
      <div className={`${panel} flex flex-wrap items-center justify-between gap-3`}>
        <div>
          <p className="text-sm font-medium uppercase tracking-wide text-slate-500">Đề tài</p>
          <h2 className="mt-1 text-xl font-semibold leading-snug">{topic?.tenDeTai ?? 'Kanban'}</h2>
          {topic && !topic.bangMo && <p className="mt-1 text-sm text-slate-600">{topicStatusLabel(topic.trangThaiDeTai)} · bảng Kanban chỉ còn xem</p>}
        </div>
        <button type="button" className={secondary} disabled={refreshing || topics === null} onClick={() => void refresh()}>{refreshing ? 'Đang tải…' : '↻ Làm mới'}</button>
      </div>
      {topics === null ? <div className="h-32 animate-pulse rounded-xl bg-slate-200/70" aria-busy="true" /> :
        topic ? <KanbanBoard key={`${topic.maDeTai}:${version}`} topicId={topic.maDeTai} /> :
        <div className={`${panel} text-center text-base text-slate-600`}>Bảng Kanban mở khi đề tài của nhóm bắt đầu thực hiện (sau khi chủ nhiệm và GVHD đã xác nhận).</div>}
    </div>
  )
}
