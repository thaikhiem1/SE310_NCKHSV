import { buildOutlineSteps, buildStages, nextAction, statusInfo, TONE_CLASS, type Stage } from '../../utils/topicDisplay'
import TopicStatusBadge from './TopicStatusBadge'

type Props = {
  status: string
  supervisorName?: string
  passedSupervisor: boolean
  locked: boolean
  /** Ai đã trả đề cương về (khi đề tài ở trạng thái cần sửa đề cương); chưa có thì bỏ trống. */
  outlineReturnedBy?: 'GVHD' | 'GVPB' | null
}

const DOT: Record<Stage['state'], string> = {
  done: 'border-emerald-600 bg-emerald-600 text-white',
  current: 'border-primary bg-primary text-white ring-4 ring-primary/20',
  upcoming: 'border-slate-300 bg-white text-slate-400',
  failed: 'border-rose-600 bg-rose-600 text-white ring-4 ring-rose-200',
}

const LINE: Record<Stage['state'], string> = {
  done: 'bg-emerald-500',
  current: 'bg-slate-200',
  upcoming: 'bg-slate-200',
  failed: 'bg-slate-200',
}

const MARK: Record<Stage['state'], string> = { done: '✓', current: '●', upcoming: '', failed: '✕' }

/** Tiến trình tổng quan của đề tài: các giai đoạn, giai đoạn hiện tại và bước tiếp theo. */
export default function TopicProgress({ status, supervisorName, passedSupervisor, locked, outlineReturnedBy }: Props) {
  const stages = buildStages(status, { passedSupervisor, locked })
  const outlineSteps = buildOutlineSteps(status, outlineReturnedBy)
  const info = statusInfo(status)
  const finished = stages.filter(s => s.state === 'done').length
  const percent = Math.round((finished / stages.length) * 100)

  return (
    <section className="rounded-xl border border-slate-200 bg-white p-6 shadow-sm" aria-label="Tiến trình đề tài">
      <div className="flex flex-wrap items-start justify-between gap-4">
        <div>
          <p className="text-sm font-medium text-slate-500">Tình trạng hiện tại</p>
          <div className="mt-1.5 flex flex-wrap items-center gap-3">
            <TopicStatusBadge status={status} size="lg" />
            <span className="text-base text-slate-700">{nextAction(status, supervisorName)}</span>
          </div>
        </div>
        <div className="text-right">
          <p className="text-sm font-medium text-slate-500">Hoàn thành</p>
          <p className="text-2xl font-bold text-slate-900">{finished}/{stages.length} giai đoạn</p>
        </div>
      </div>

      <div className="mt-3 h-2 overflow-hidden rounded-full bg-slate-100" role="progressbar"
        aria-valuenow={percent} aria-valuemin={0} aria-valuemax={100}>
        <div className={`h-full rounded-full ${info.tone === 'danger' ? 'bg-rose-500' : 'bg-emerald-500'}`}
          style={{ width: `${percent}%` }} />
      </div>

      <ol className="mt-6 grid gap-y-5 sm:grid-cols-3 lg:grid-cols-6">
        {stages.map((stage, index) => (
          <li key={stage.key} className="relative flex flex-col items-center px-2 text-center">
            {index > 0 && (
              <span aria-hidden className={`absolute left-[-50%] top-[18px] hidden h-1 w-full lg:block ${LINE[stages[index - 1].state]}`} />
            )}
            <span className={`relative z-10 flex h-9 w-9 items-center justify-center rounded-full border-2 text-base font-bold ${DOT[stage.state]}`}>
              {MARK[stage.state] || index + 1}
            </span>
            <span className={`mt-2 text-base font-semibold ${stage.state === 'upcoming' ? 'text-slate-500' : 'text-slate-900'}`}>
              {stage.label}
            </span>
            <span className="mt-0.5 text-sm text-slate-500">{stage.detail}</span>
            {stage.state === 'current' && (
              <span className={`mt-1.5 rounded-full border px-2 py-0.5 text-sm font-semibold ${TONE_CLASS.info}`}>Đang ở đây</span>
            )}
            {stage.state === 'failed' && (
              <span className={`mt-1.5 rounded-full border px-2 py-0.5 text-sm font-semibold ${TONE_CLASS.danger}`}>Dừng tại đây</span>
            )}
            {stage.state === 'upcoming' && index >= 3 && (
              <span className="mt-1.5 rounded-full border border-slate-200 bg-slate-50 px-2 py-0.5 text-sm text-slate-500">Chưa mở</span>
            )}
          </li>
        ))}
      </ol>

      {outlineSteps.length > 0 && (
        <div className="mt-6 rounded-lg bg-slate-50 p-4">
          <p className="text-sm font-semibold text-slate-700">Các bước của giai đoạn Đề cương</p>
          <ol className="mt-2 flex flex-wrap items-center gap-x-2 gap-y-2 text-sm">
            {outlineSteps.map((step, index) => (
              <li key={step.key} className="flex items-center gap-2">
                {index > 0 && <span aria-hidden className="text-slate-300">&rsaquo;</span>}
                <span className={`rounded-full border px-3 py-1 font-medium ${
                  step.state === 'done' ? 'border-emerald-200 bg-emerald-50 text-emerald-800'
                    : step.state === 'current' ? 'border-primary bg-primary text-white'
                      : step.state === 'failed' ? 'border-rose-200 bg-rose-50 text-rose-700'
                        : 'border-slate-200 bg-white text-slate-500'}`}>
                  {step.state === 'done' ? '✓ ' : step.state === 'failed' ? '✕ ' : ''}{step.label}
                </span>
              </li>
            ))}
          </ol>
        </div>
      )}
    </section>
  )
}
