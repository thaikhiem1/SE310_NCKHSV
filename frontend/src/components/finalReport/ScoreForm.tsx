import { useEffect, useState } from 'react'
import { field, formatDate, panel, primary, secondary } from '../../pages/groupResearch/shared'
import { finalReportService, type GradingView, type ScoreView } from '../../services/finalReportService'
import { getErrorMessage } from '../../utils/getErrorMessage'
import { toast } from '../../utils/toast'

const MAX_COMMENT = 4000

function ReadOnlyScore({ label, score }: { label: string; score: ScoreView | null }) {
  return (
    <div className="rounded-xl border border-slate-200 bg-slate-50 p-3">
      <p className="text-sm font-medium text-slate-500">{label}</p>
      {score === null ? <p className="mt-1 text-base text-slate-500">Chưa chấm.</p> : (
        <>
          <p className="mt-1 text-2xl font-bold tabular-nums">{score.diemSo?.toFixed(2)}
            <span className={`ml-2 rounded-full px-2 py-0.5 align-middle text-xs font-semibold ${score.daChot ? 'bg-emerald-100 text-emerald-800' : 'bg-amber-100 text-amber-900'}`}>
              {score.daChot ? 'Đã chốt' : 'Nháp'}
            </span>
          </p>
          {score.nhanXet && <p className="mt-1 whitespace-pre-wrap text-sm text-slate-700">{score.nhanXet}</p>}
          <p className="mt-1 text-xs text-slate-500">{score.nguoiCham}{score.thoiGianChot ? ` · chốt ${formatDate(score.thoiGianChot)}` : ''}</p>
        </>
      )}
    </div>
  )
}

/**
 * Chấm điểm của GVHD (quá trình) hoặc GVPB (báo cáo): một điểm tổng 0–10 và một nhận xét, lưu nháp rồi chốt. Người chấm chỉ thấy
 * điểm của mình; Khoa thấy cả hai điểm (chỉ đọc). Điểm chỉ hiển thị cho sinh viên sau khi Khoa công bố kết quả.
 */
export default function ScoreForm({ view, title, onChanged }: {
  view: GradingView
  title: string
  onChanged: (view: GradingView, awaitingFaculty: boolean) => void
}) {
  const mine = view.diemCuaToi
  const [score, setScore] = useState(mine?.diemSo?.toString() ?? '')
  const [comment, setComment] = useState(mine?.nhanXet ?? '')
  const [busy, setBusy] = useState(false)
  useEffect(() => { setScore(view.diemCuaToi?.diemSo?.toString() ?? ''); setComment(view.diemCuaToi?.nhanXet ?? '') }, [view.maDeTai, view.diemCuaToi])

  const value = Number(score)
  const scoreError = score.trim() === '' ? 'Cần nhập điểm.' : Number.isNaN(value) || value < 0 || value > 10 ? 'Điểm phải từ 0 đến 10.' : null
  const valid = !scoreError && comment.trim().length > 0

  const save = async (lock: boolean) => {
    if (!valid) { toast.warning(scoreError ?? 'Cần nhập nhận xét.'); return }
    if (lock && !await toast.confirm(`Chốt điểm ${value.toFixed(2)}? Sau khi chốt không sửa được nữa.`, { confirmLabel: 'Chốt điểm' })) return
    setBusy(true)
    try {
      const result = await finalReportService.saveScore(view.maDeTai, value, comment.trim(), lock)
      onChanged(result.view, result.choKhoaDuyet)
      toast.success(result.choKhoaDuyet ? 'Đã chốt điểm. Đề tài đủ hai điểm, chờ Khoa duyệt cho bảo vệ.' : lock ? 'Đã chốt điểm.' : 'Đã lưu nháp.')
    } catch (e) { toast.error(getErrorMessage(e)) }
    finally { setBusy(false) }
  }

  if (view.vai === 'Khoa' || view.vai === 'Admin') {
    return (
      <section className={panel} aria-label={title}>
        <h3 className="text-lg font-semibold">{title}</h3>
        <p className="mt-1 text-sm text-slate-500">
          {view.vai === 'Khoa' ? 'Khoa xem được điểm của cả hai người chấm.' : 'Admin chỉ xem trạng thái chốt điểm.'}
        </p>
        <div className="mt-3 grid gap-3 sm:grid-cols-2">
          {view.vai === 'Khoa' ? (
            <>
              <ReadOnlyScore label={`GVHD (quá trình)${view.gvhd ? ` · ${view.gvhd}` : ''}`} score={view.diemGVHD} />
              <ReadOnlyScore label={`GVPB (báo cáo)${view.gvpb ? ` · ${view.gvpb}` : ''}`} score={view.diemGVPB} />
            </>
          ) : (
            <>
              <p className="rounded-xl bg-slate-50 p-3 text-base">GVHD: {view.gvhdDaChot ? 'đã chốt' : 'chưa chốt'}</p>
              <p className="rounded-xl bg-slate-50 p-3 text-base">GVPB: {view.gvpbDaChot ? 'đã chốt' : 'chưa chốt'}</p>
            </>
          )}
        </div>
      </section>
    )
  }

  const locked = mine?.daChot === true
  const readOnly = locked || !view.coTheCham
  return (
    <section className={panel} aria-label={title}>
      <h3 className="text-lg font-semibold">{title}</h3>
      <p className="mt-1 flex flex-wrap items-center gap-2 text-sm text-slate-600">
        {view.hanCham && <span>Hạn chấm: {formatDate(view.hanCham)}{view.daGiaHanCham ? ' (đã gia hạn)' : ''}</span>}
        <span className="rounded-full bg-slate-100 px-2 py-0.5">{view.vai === 'GVHD' ? 'GVPB' : 'GVHD'}: {(view.vai === 'GVHD' ? view.gvpbDaChot : view.gvhdDaChot) ? 'đã chốt' : 'chưa chốt'} (không hiện điểm)</span>
      </p>
      {!view.coTheCham && !locked && view.lyDoKhongCham && (
        <p role="status" className="mt-3 rounded-lg border border-slate-300 bg-slate-50 px-3 py-2 text-base text-slate-700">{view.lyDoKhongCham}</p>
      )}
      {locked && <p role="status" className="mt-3 rounded-lg border border-emerald-200 bg-emerald-50 px-3 py-2 text-base text-emerald-900">Điểm đã chốt lúc {formatDate(mine?.thoiGianChot)}. Không sửa được nữa{view.gvhdDaChot && view.gvpbDaChot ? '. Cả hai điểm đã chốt, đề tài chờ Khoa duyệt cho bảo vệ' : ''}.</p>}
      <div className="mt-4 grid gap-4 sm:grid-cols-[10rem_1fr]">
        <label className="block text-base font-medium" htmlFor="final-score">Điểm (0–10)
          <input id="final-score" className={field} type="number" inputMode="decimal" min={0} max={10} step={0.01} value={score} disabled={readOnly}
            onChange={e => setScore(e.target.value)} aria-invalid={score !== '' && !!scoreError} />
          {score !== '' && scoreError && <span role="alert" className="mt-1 block text-sm font-normal text-rose-700">{scoreError}</span>}
        </label>
        <label className="block text-base font-medium" htmlFor="final-score-comment">Nhận xét <span className="text-rose-600">(bắt buộc)</span>
          <textarea id="final-score-comment" className={field} rows={5} maxLength={MAX_COMMENT} value={comment} disabled={readOnly}
            onChange={e => setComment(e.target.value)} placeholder={view.vai === 'GVHD' ? 'Nhận xét về quá trình thực hiện, tiến độ Kanban, mức độ tham gia...' : 'Nhận xét về nội dung, chất lượng báo cáo và source code...'} />
          <span className="mt-1 block text-right text-sm font-normal text-slate-500">{comment.length}/{MAX_COMMENT}</span>
        </label>
      </div>
      {!readOnly && (
        <div className="mt-4 flex flex-wrap justify-end gap-2">
          <button className={secondary} disabled={busy || !valid} onClick={() => void save(false)}>Lưu nháp</button>
          <button className={primary} disabled={busy || !valid} onClick={() => void save(true)}>{busy ? 'Đang lưu...' : 'Chốt điểm'}</button>
        </div>
      )}
    </section>
  )
}
