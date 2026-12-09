import { useEffect, useState } from 'react'
import KanbanBoard from '../../components/kanban/KanbanBoard'
import KanbanSummaryPanel from '../../components/kanban/KanbanSummaryPanel'
import { kanbanService, type KanbanTopic } from '../../services/kanbanService'
import { getErrorMessage } from '../../utils/getErrorMessage'
import { toast } from '../../utils/toast'
import { topicStatusShort } from '../../utils/topicDisplay'
import { panel } from '../groupResearch/shared'

/**
 * GV05: GVHD theo dõi tiến độ các nhóm hướng dẫn, quản lý milestone, duyệt hoặc trả về task khi cần.
 * Nhóm đã qua giai đoạn thực hiện vẫn hiện ở chế độ chỉ xem để làm căn cứ chấm điểm quá trình.
 */
export default function TeamProgressPage() {
  const [topics, setTopics] = useState<KanbanTopic[] | null>(null)
  const [selected, setSelected] = useState<number | null>(null)
  const [version, setVersion] = useState(0)

  const load = () => kanbanService.topics().then(setTopics).catch(e => { toast.error(getErrorMessage(e)); setTopics([]) })
  useEffect(() => { void load() }, [version])
  useEffect(() => { if (topics && topics.length > 0 && selected === null) setSelected(topics[0].maDeTai) }, [topics, selected])

  if (topics === null) return <div className="h-32 animate-pulse rounded-xl bg-slate-200/70" aria-busy="true" />
  if (topics.length === 0) return <div className={`${panel} text-center text-base text-slate-500`}>Chưa có đề tài hướng dẫn nào bắt đầu thực hiện.</div>

  return (
    <div className="grid gap-5 xl:grid-cols-[18rem_1fr]">
      <section aria-label="Nhóm đang hướng dẫn" className="space-y-3">
        <h2 className="text-lg font-semibold">Nhóm hướng dẫn ({topics.length})</h2>
        {topics.map(t => (
          <button key={t.maDeTai} type="button" aria-pressed={selected === t.maDeTai} onClick={() => setSelected(t.maDeTai)}
            className={`block w-full rounded-xl border p-4 text-left transition-colors ${selected === t.maDeTai ? 'border-primary bg-primary-soft/50' : 'border-slate-200 bg-white hover:bg-slate-50'}`}>
            <p className="font-semibold leading-snug">{t.tenDeTai}</p>
            {!t.bangMo && <p className="mt-1 inline-block rounded-full bg-slate-200 px-2 py-0.5 text-xs font-medium text-slate-700">Chỉ xem · {topicStatusShort(t.trangThaiDeTai)}</p>}
            <p className="mt-1 text-sm text-slate-600">Chủ nhiệm: {t.truongNhom}</p>
            <div className="mt-2 h-2 overflow-hidden rounded-full bg-slate-200"><div className="h-full rounded-full bg-emerald-500" style={{ width: `${t.tienDo}%` }} /></div>
            <p className="mt-1 flex flex-wrap items-center gap-2 text-sm text-slate-500">
              <span>{t.taskXong}/{t.tongTask} task · {t.tienDo}%</span>
              {t.choDuyet > 0 && <span className="rounded-full bg-amber-100 px-2 py-0.5 font-medium text-amber-800">{t.choDuyet} chờ duyệt</span>}
            </p>
          </button>
        ))}
      </section>
      <section aria-label="Bảng Kanban của nhóm" className="min-w-0 space-y-4">
        {selected !== null && <KanbanSummaryPanel topicId={selected} version={version} />}
        {selected !== null && <KanbanBoard key={selected} topicId={selected} onChanged={() => setVersion(v => v + 1)} />}
      </section>
    </div>
  )
}
