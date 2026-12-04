import { useCallback, useEffect, useState } from 'react'
import FinalVersionList from '../../components/finalReport/FinalVersionList'
import ScoreForm from '../../components/finalReport/ScoreForm'
import { FINAL_REPORT_STATUS, SCORE_STATE, finalReportService, type FinalReportView, type GradingListItem, type GradingView } from '../../services/finalReportService'
import { getErrorMessage } from '../../utils/getErrorMessage'
import { toast } from '../../utils/toast'
import { topicStatusShort } from '../../utils/topicDisplay'
import { formatDate, panel } from '../groupResearch/shared'

/**
 * GV09: GVPB đọc báo cáo cuối kỳ (đã được GVHD duyệt) và chấm một điểm tổng kèm nhận xét. GVPB không thấy điểm của GVHD;
 * sinh viên chưa thấy điểm cho đến khi Khoa công bố.
 */
export default function FinalReviewGradingPage() {
  const [items, setItems] = useState<GradingListItem[] | null>(null)
  const [selected, setSelected] = useState<number | null>(null)
  const [report, setReport] = useState<FinalReportView | null>(null)
  const [grading, setGrading] = useState<GradingView | null>(null)

  const loadList = useCallback(async () => {
    try { setItems(await finalReportService.reviewerList()) }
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
  const refreshAll = async () => { await loadList(); if (selected !== null) await loadDetail(selected) }

  if (items === null) return <div className="space-y-3" aria-busy="true">{[1, 2].map(i => <div key={i} className="h-24 animate-pulse rounded-2xl bg-slate-200" />)}</div>
  const current = items.find(i => i.maDeTai === selected) ?? null

  return (
    <div className="grid gap-5 xl:grid-cols-[22rem_minmax(0,1fr)]">
      <section aria-label="Đề tài được phân công chấm" className="space-y-3">
        <div className="flex items-center justify-between">
          <h2 className="text-lg font-semibold">Đề tài được phân công ({items.length})</h2>
          <button type="button" className="text-base font-medium text-primary hover:underline" onClick={() => void refreshAll()}>↻ Làm mới</button>
        </div>
        {items.length === 0 ? (
          <div className={`${panel} text-center text-base text-slate-500`}>Chưa có đề tài nào sẵn sàng để bạn chấm. Báo cáo chỉ mở cho GVPB sau khi giảng viên hướng dẫn duyệt.</div>
        ) : items.map(item => {
          const status = FINAL_REPORT_STATUS[item.trangThaiBaoCao]
          const score = SCORE_STATE[item.trangThaiDiem]
          return (
            <button key={item.maDeTai} type="button" onClick={() => choose(item.maDeTai)} aria-pressed={selected === item.maDeTai}
              className={`block w-full rounded-xl border p-4 text-left transition-colors ${selected === item.maDeTai ? 'border-primary bg-primary-soft/50' : 'border-slate-300 bg-white hover:bg-slate-50'}`}>
              <p className="font-semibold leading-snug">{item.tenDeTai}</p>
              <p className="mt-1 text-sm text-slate-600">Chủ nhiệm: {item.truongNhom}</p>
              <p className="mt-2 flex flex-wrap items-center gap-1.5 text-sm">
                <span className="rounded-full bg-slate-100 px-2 py-0.5 text-slate-700">{topicStatusShort(item.trangThaiDeTai)}</span>
                <span className={`rounded-full px-2 py-0.5 font-semibold ${status.chip}`}>{status.label}</span>
                <span className={`rounded-full px-2 py-0.5 font-semibold ${score.chip}`}>Điểm: {score.label}</span>
              </p>
              {item.hanCham && <p className="mt-1 text-xs text-slate-500">Hạn chấm: {formatDate(item.hanCham)}{item.daGiaHan ? ' (đã gia hạn)' : ''}</p>}
            </button>
          )
        })}
      </section>

      <section aria-label="Chi tiết" className="min-w-0 space-y-5">
        {!current ? (
          <div className={`${panel} text-center text-base text-slate-500`}>Chọn một đề tài ở danh sách bên trái để đọc báo cáo và chấm điểm.</div>
        ) : (
          <>
            <div className={panel}>
              <h2 className="text-xl font-semibold leading-snug">{current.tenDeTai}</h2>
              <p className="mt-1 text-sm text-slate-600">Chủ nhiệm: {current.truongNhom}</p>
              <p className="mt-3 text-sm text-slate-600">Bạn chấm độc lập: không thấy điểm của giảng viên hướng dẫn, và điểm của bạn chưa hiển thị cho sinh viên.</p>
            </div>
            <div className={panel}>
              <h3 className="mb-3 text-lg font-semibold">Báo cáo cuối kỳ và source code</h3>
              {report === null ? <div className="h-16 animate-pulse rounded-xl bg-slate-200" />
                : report.phienBans.length === 0 ? <p className="text-base text-slate-500">Chưa có báo cáo.</p>
                  : <FinalVersionList versions={report.phienBans} />}
            </div>
            {grading && <ScoreForm view={grading} title="Chấm báo cáo cuối kỳ (GVPB)" onChanged={async () => { await refreshAll() }} />}
          </>
        )}
      </section>
    </div>
  )
}
