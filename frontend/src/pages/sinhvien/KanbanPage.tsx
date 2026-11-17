import { useEffect, useState } from 'react'
import KanbanBoard from '../../components/kanban/KanbanBoard'
import { kanbanService, type KanbanTopic } from '../../services/kanbanService'
import { getErrorMessage } from '../../utils/getErrorMessage'
import { toast } from '../../utils/toast'
import { panel } from '../groupResearch/shared'

/** Kanban của sinh viên: bảng của đề tài đang thực hiện của nhóm. */
export default function KanbanPage() {
  const [topics, setTopics] = useState<KanbanTopic[] | null>(null)
  useEffect(() => {
    kanbanService.topics().then(setTopics).catch(e => { toast.error(getErrorMessage(e)); setTopics([]) })
  }, [])

  if (topics === null) return <div className="h-32 animate-pulse rounded-xl bg-slate-200/70" aria-busy="true" />
  if (topics.length === 0) {
    return <div className={`${panel} text-center text-base text-slate-600`}>Bảng Kanban mở khi đề tài của nhóm bắt đầu thực hiện (sau khi chủ nhiệm và GVHD đã xác nhận).</div>
  }
  const topic = topics[0]
  return (
    <div className="space-y-4">
      <div className={panel}>
        <p className="text-sm font-medium uppercase tracking-wide text-slate-500">Đề tài</p>
        <h2 className="mt-1 text-xl font-semibold leading-snug">{topic.tenDeTai}</h2>
      </div>
      <KanbanBoard topicId={topic.maDeTai} />
    </div>
  )
}
