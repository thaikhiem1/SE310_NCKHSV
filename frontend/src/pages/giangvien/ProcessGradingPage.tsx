import { useCallback, useEffect, useState } from 'react'
import FinalVersionList from '../../components/finalReport/FinalVersionList'
import ProjectDocuments from '../../components/finalReport/ProjectDocuments'
import ScoreForm from '../../components/finalReport/ScoreForm'
import KanbanSummaryPanel from '../../components/kanban/KanbanSummaryPanel'
import {
  FINAL_MAX_REVIEW, FINAL_REPORT_STATUS, SCORE_STATE, finalReportService, type FinalReportView, type GradingListItem, type GradingView,
} from '../../services/finalReportService'
import { getErrorMessage } from '../../utils/getErrorMessage'
import { toast } from '../../utils/toast'
import { topicStatusShort } from '../../utils/topicDisplay'
import { danger, formatDate, panel, primary } from '../groupResearch/shared'

function ReviewPanel({ view, onDone }: { view: FinalReportView; onDone: () => Promise<void> }) {
  const [result, setResult] = useState<'Duyet' | 'YeuCauSua' | null>(null)
  const [comment, setComment] = useState('')
  const [busy, setBusy] = useState(false)
  const needsComment = result === 'YeuCauSua'

  const submit = async () => {
    if (!view.maDeTai || !result) return
    if (needsComment && !comment.trim()) { toast.warning('Cần nhập nhận xét khi yêu cầu nộp lại.'); return }
    const label = result === 'Duyet' ? 'duyệt' : 'yêu cầu nộp lại'
    if (!await toast.confirm(`Gửi kết quả "${label}" báo cáo cuối kỳ cho nhóm?`, { confirmLabel: result === 'Duyet' ? 'Duyệt' : 'Yêu cầu nộp lại', danger: result === 'YeuCauSua' })) return
    setBusy(true)
    try {
      await finalReportService.review(view.maDeTai, result, comment.trim())
      toast.success(result === 'Duyet' ? 'Đã duyệt báo cáo. Đề tài chuyển sang bước chấm điểm.' : 'Đã yêu cầu nhóm nộp lại báo cáo.')
      setResult(null); setComment('')
      await onDone()
    } catch (e) { toast.error(getErrorMessage(e)) }
    finally { setBusy(false) }
  }

  return (
    <div className={panel}>
      <h3 className="text-lg font-semibold">Duyệt báo cáo cuối kỳ</h3>
      <p className="mt-1 text-sm text-slate-600">Duyệt để chuyển sang bước chấm điểm của GVHD và GVPB. Yêu cầu nộp lại thì nhóm sửa và nộp bản mới (còn {view.soLanToiDa - view.soLanDaNop} lần nộp).</p>
      <div className="mt-3 grid gap-3 sm:grid-cols-2" role="radiogroup" aria-label="Kết quả duyệt">
        <button type="button" role="radio" aria-checked={result === 'Duyet'} onClick={() => setResult('Duyet')}
          className={`rounded-xl border-2 p-4 text-left ${result === 'Duyet' ? 'border-emerald-600 bg-emerald-50' : 'border-slate-200 hover:bg-slate-50'}`}>
          <p className="font-semibold">Duyệt</p><p className="mt-1 text-sm text-slate-600">Báo cáo đạt yêu cầu, chuyển sang chấm điểm.</p>
        </button>
        <button type="button" role="radio" aria-checked={result === 'YeuCauSua'} disabled={!view.coTheYeuCauNopLai}
          onClick={() => setResult('YeuCauSua')}
          className={`rounded-xl border-2 p-4 text-left disabled:cursor-not-allowed disabled:opacity-50 ${result === 'YeuCauSua' ? 'border-rose-600 bg-rose-50' : 'border-slate-200 hover:bg-slate-50'}`}>
          <p className="font-semibold">Yêu cầu nộp lại</p>
          <p className="mt-1 text-sm text-slate-600">{view.coTheYeuCauNopLai ? 'Nhóm sửa và nộp lại.' : 'Nhóm đã dùng hết lượt nộp, chỉ có thể duyệt.'}</p>
        </button>
      </div>
      {result && (
        <div className="mt-4">
          <label className="block text-base font-medium" htmlFor="final-review-comment">
            Nhận xét {needsComment ? <span className="text-rose-600">(bắt buộc)</span> : <span className="text-slate-500">(không bắt buộc)</span>}
          </label>
          <textarea id="final-review-comment" rows={5} maxLength={FINAL_MAX_REVIEW} value={comment} onChange={e => setComment(e.target.value)}
            className="mt-1 w-full rounded-lg border border-slate-300 p-3 text-base focus:border-primary focus:outline-none focus:ring-2 focus:ring-primary/20" />
          <div className="mt-3 flex justify-end">
            <button className={result === 'Duyet' ? primary : danger} disabled={busy || (needsComment && !comment.trim())} onClick={() => void submit()}>
              {busy ? 'Đang gửi...' : 'Gửi kết quả'}
            </button>
          </div>
        </div>
      )}
    </div>
  )
}

/**
 * GV08: GVHD duyệt báo cáo cuối kỳ của nhóm rồi chấm điểm quá trình (một điểm tổng và một nhận xét, dựa trên tiến độ Kanban).
 * GVHD không thấy điểm của GVPB; sinh viên chưa thấy điểm cho đến khi Khoa công bố.
 */
export default function ProcessGradingPage() {
  const [items, setItems] = useState<GradingListItem[] | null>(null)
  const [selected, setSelected] = useState<number | null>(null)
  const [report, setReport] = useState<FinalReportView | null>(null)
  const [grading, setGrading] = useState<GradingView | null>(null)
  const [version, setVersion] = useState(0)

  const loadList = useCallback(async () => {
    try { setItems(await finalReportService.supervisorList()) }
    catch (e) { toast.error(getErrorMessage(e)); setItems(current => current ?? []) }
  }, [])
  useEffect(() => { void loadList() }, [loadList])

  const loadDetail = useCallback(async (topicId: number) => {
    try {
      const [r, g] = await Promise.all([finalReportService.view(topicId), finalReportService.grading(topicId)])
      setReport(r); setGrading(g)
    } catch (e) { toast.error(getErrorMessage(e)) }
  }, [])

  const choose = (topicId: number) => { setSelected(topicId); setReport(null); setGrading(null); void loadDetail(topicId) }
  const refreshAll = async () => {
    setVersion(v => v + 1)
    await loadList()
    if (selected !== null) await loadDetail(selected)
  }

  if (items === null) return <div className="space-y-3" aria-busy="true">{[1, 2].map(i => <div key={i} className="h-24 animate-pulse rounded-2xl bg-slate-200" />)}</div>
  const current = items.find(i => i.maDeTai === selected) ?? null

  return (
    <div className="grid gap-5 xl:grid-cols-[22rem_minmax(0,1fr)]">
      <section aria-label="Nhóm hướng dẫn" className="space-y-3">
        <div className="flex items-center justify-between">
          <h2 className="text-lg font-semibold">Nhóm hướng dẫn ({items.length})</h2>
          <button type="button" className="text-base font-medium text-primary hover:underline" onClick={() => void refreshAll()}>↻ Làm mới</button>
        </div>
        {items.length === 0 ? (
          <div className={`${panel} text-center text-base text-slate-500`}>Chưa có nhóm nào ở giai đoạn báo cáo cuối kỳ.</div>
        ) : items.map(item => {
          const report = FINAL_REPORT_STATUS[item.trangThaiBaoCao]
          const score = SCORE_STATE[item.trangThaiDiem]
          return (
            <button key={item.maDeTai} type="button" onClick={() => choose(item.maDeTai)} aria-pressed={selected === item.maDeTai}
              className={`block w-full rounded-xl border p-4 text-left transition-colors ${selected === item.maDeTai ? 'border-primary bg-primary-soft/50' : 'border-slate-300 bg-white hover:bg-slate-50'}`}>
              <p className="font-semibold leading-snug">{item.tenDeTai}</p>
              <p className="mt-1 text-sm text-slate-600">Chủ nhiệm: {item.truongNhom}</p>
              <p className="mt-2 flex flex-wrap items-center gap-1.5 text-sm">
                <span className="rounded-full bg-slate-100 px-2 py-0.5 text-slate-700">{topicStatusShort(item.trangThaiDeTai)}</span>
                <span className={`rounded-full px-2 py-0.5 font-semibold ${report.chip}`}>{report.label}</span>
                <span className={`rounded-full px-2 py-0.5 font-semibold ${score.chip}`}>Điểm: {score.label}</span>
              </p>
              {item.hanCham && <p className="mt-1 text-xs text-slate-500">Hạn duyệt và chấm: {formatDate(item.hanCham)}{item.daGiaHan ? ' (đã gia hạn)' : ''}</p>}
            </button>
          )
        })}
      </section>

      <section aria-label="Chi tiết" className="min-w-0 space-y-5">
        {!current ? (
          <div className={`${panel} text-center text-base text-slate-500`}>Chọn một nhóm ở danh sách bên trái để duyệt báo cáo và chấm điểm.</div>
        ) : (
          <>
            <div className={panel}>
              <h2 className="text-xl font-semibold leading-snug">{current.tenDeTai}</h2>
              <p className="mt-1 text-sm text-slate-600">Chủ nhiệm: {current.truongNhom}</p>
            </div>

            <KanbanSummaryPanel topicId={current.maDeTai} version={version} />

            <div className={panel}>
              <h3 className="mb-3 text-lg font-semibold">Báo cáo cuối kỳ</h3>
              {report === null ? <div className="h-16 animate-pulse rounded-xl bg-slate-200" />
                : report.phienBans.length === 0 ? <p className="text-base text-slate-500">Nhóm chưa nộp báo cáo cuối kỳ.</p>
                  : <FinalVersionList versions={report.phienBans} />}
            </div>

            {report?.coTheDuyet && <ReviewPanel view={report} onDone={refreshAll} />}

            {grading && (
              <ScoreForm view={grading} title="Chấm điểm quá trình (GVHD)" onChanged={async () => { await refreshAll() }} />
            )}

            <div>
              <h3 className="mb-3 text-lg font-semibold">Tài liệu dự án</h3>
              <ProjectDocuments topicId={current.maDeTai} />
            </div>
          </>
        )}
      </section>
    </div>
  )
}
