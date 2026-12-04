import { useEffect, useState } from 'react'
import FinalVersionList from './FinalVersionList'
import ProjectDocuments from './ProjectDocuments'
import { FINAL_REPORT_STATUS, finalReportService, type FinalReportView } from '../../services/finalReportService'
import { getErrorMessage } from '../../utils/getErrorMessage'
import { panel } from '../../pages/groupResearch/shared'

/**
 * Báo cáo cuối kỳ và tài liệu dự án của một đề tài, để xem ở trang chi tiết đề tài (nhóm, GVHD, GVPB sau khi GVHD duyệt, Khoa, Admin).
 * Người không có quyền sẽ thấy thông báo từ máy chủ thay vì dữ liệu.
 */
export default function FinalReportSection({ topicId }: { topicId: number }) {
  const [view, setView] = useState<FinalReportView | null>(null)
  const [error, setError] = useState('')
  useEffect(() => {
    let alive = true
    finalReportService.view(topicId)
      .then(next => { if (alive) { setView(next); setError('') } })
      .catch(e => { if (alive) setError(getErrorMessage(e)) })
    return () => { alive = false }
  }, [topicId])

  if (error) return <p role="status" className="rounded-xl border border-slate-300 bg-slate-50 p-4 text-base text-slate-700">{error}</p>
  if (view === null) return <div className="h-24 animate-pulse rounded-2xl bg-slate-200/70" aria-busy="true" />
  const status = FINAL_REPORT_STATUS[view.trangThai]
  return (
    <div className="space-y-5">
      <section className={panel}>
        <div className="flex flex-wrap items-center gap-2 text-sm">
          <span className={`rounded-full px-3 py-1 font-semibold ${status.chip}`}>Báo cáo cuối kỳ: {status.label}</span>
          <span className="text-slate-600">Đã nộp {view.soLanDaNop}/{view.soLanToiDa} lần</span>
        </div>
        <div className="mt-4">
          {view.phienBans.length === 0
            ? <p className="text-base text-slate-500">Nhóm chưa nộp báo cáo cuối kỳ.</p>
            : <FinalVersionList versions={view.phienBans} />}
        </div>
      </section>
      <div>
        <h3 className="mb-3 text-lg font-semibold">Tài liệu dự án</h3>
        <ProjectDocuments topicId={topicId} />
      </div>
    </div>
  )
}
