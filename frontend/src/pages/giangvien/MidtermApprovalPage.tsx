import { useCallback, useEffect, useState } from 'react'
import MidtermVersionList from '../../components/midterm/MidtermVersionList'
import {
  MIDTERM_MAX_COMMENT, MIDTERM_STATUS, midtermService, type MidtermSupervisorItem, type MidtermView,
} from '../../services/midtermService'
import { getErrorMessage } from '../../utils/getErrorMessage'
import { toast } from '../../utils/toast'
import { danger, formatDate, panel, primary } from '../groupResearch/shared'

/** GV06: GVHD xem báo cáo giữa kỳ của các nhóm, duyệt hoặc yêu cầu sửa. Không tính điểm, không chặn bước nào. */
export default function MidtermApprovalPage() {
  const [items, setItems] = useState<MidtermSupervisorItem[] | null>(null)
  const [selected, setSelected] = useState<MidtermSupervisorItem | null>(null)
  const [detail, setDetail] = useState<MidtermView | null>(null)
  const [result, setResult] = useState<'Duyet' | 'YeuCauSua' | null>(null)
  const [comment, setComment] = useState('')
  const [busy, setBusy] = useState(false)

  const load = useCallback(async () => {
    try { setItems(await midtermService.supervisorTopics()) }
    catch (e) { toast.error(getErrorMessage(e)); setItems(current => current ?? []) }
  }, [])
  useEffect(() => { void load() }, [load])

  const choose = async (item: MidtermSupervisorItem) => {
    setSelected(item); setDetail(null); setResult(null); setComment('')
    try { setDetail(await midtermService.view(item.maDeTai)) }
    catch (e) { toast.error(getErrorMessage(e)) }
  }

  const needsComment = result === 'YeuCauSua'
  const submit = async () => {
    if (!selected || !result) return
    if (needsComment && !comment.trim()) { toast.warning('Cần nhập nhận xét khi yêu cầu sửa.'); return }
    const label = result === 'Duyet' ? 'duyệt' : 'yêu cầu sửa'
    if (!await toast.confirm(`Gửi kết quả "${label}" báo cáo giữa kỳ cho nhóm?`, { confirmLabel: result === 'Duyet' ? 'Duyệt' : 'Yêu cầu sửa', danger: result === 'YeuCauSua' })) return
    setBusy(true)
    try {
      await midtermService.review(selected.maDeTai, result, comment.trim())
      toast.success(result === 'Duyet' ? 'Đã duyệt báo cáo giữa kỳ.' : 'Đã yêu cầu nhóm sửa báo cáo giữa kỳ.')
      setResult(null); setComment('')
      await load()
      setDetail(await midtermService.view(selected.maDeTai))
      setSelected(current => current && { ...current })
    } catch (e) { toast.error(getErrorMessage(e)) }
    finally { setBusy(false) }
  }

  if (items === null) return <div className="space-y-3" aria-busy="true">{[1, 2].map(i => <div key={i} className="h-24 animate-pulse rounded-2xl bg-slate-200" />)}</div>
  const current = selected ? items.find(i => i.maDeTai === selected.maDeTai) ?? selected : null

  return (
    <div className="grid gap-5 lg:grid-cols-[22rem_1fr]">
      <section aria-label="Nhóm hướng dẫn" className="space-y-3">
        <h2 className="text-lg font-semibold">Báo cáo giữa kỳ ({items.length} nhóm)</h2>
        {items.length === 0 ? (
          <div className={`${panel} text-center text-base text-slate-500`}>Chưa có nhóm nào cần báo cáo giữa kỳ. Đợt phải bật báo cáo giữa kỳ và đề tài đang thực hiện.</div>
        ) : items.map(item => {
          const status = MIDTERM_STATUS[item.trangThai]
          return (
            <button key={item.maDeTai} type="button" onClick={() => void choose(item)} aria-pressed={selected?.maDeTai === item.maDeTai}
              className={`block w-full rounded-xl border p-4 text-left transition-colors ${selected?.maDeTai === item.maDeTai ? 'border-primary bg-primary-soft/50' : 'border-slate-300 bg-white hover:bg-slate-50'}`}>
              <p className="font-semibold leading-snug">{item.tenDeTai}</p>
              <p className="mt-1 text-sm text-slate-600">Chủ nhiệm: {item.truongNhom}</p>
              <p className="mt-2 flex flex-wrap items-center gap-2 text-sm">
                <span className={`rounded-full px-2.5 py-0.5 font-semibold ${status.chip}`}>{status.label}</span>
                {item.soLanNop > 0 && <span className="text-slate-500">Đã nộp {item.soLanNop} lần · {formatDate(item.ngayNopMoiNhat)}</span>}
                {item.nopMuon && <span className="rounded-full bg-amber-100 px-2 py-0.5 text-amber-800">Nộp muộn</span>}
              </p>
            </button>
          )
        })}
      </section>

      <section aria-label="Chi tiết báo cáo" className="min-w-0">
        {!current ? (
          <div className={`${panel} text-center text-base text-slate-500`}>Chọn một nhóm ở danh sách bên trái để xem báo cáo giữa kỳ.</div>
        ) : (
          <div className="space-y-5">
            <div className={panel}>
              <h2 className="text-xl font-semibold leading-snug">{current.tenDeTai}</h2>
              <p className="mt-1 text-sm text-slate-600">Chủ nhiệm: {current.truongNhom}</p>
              <p className="mt-3 text-sm text-slate-600">Báo cáo giữa kỳ không tính điểm. Nhận xét của bạn được lưu lại và dùng khi chấm điểm quá trình cuối kỳ.</p>
            </div>

            <div className={panel}>
              <h3 className="mb-3 text-lg font-semibold">Các lần nộp</h3>
              {detail === null ? <div className="h-16 animate-pulse rounded-xl bg-slate-200" />
                : detail.phienBans.length === 0 ? <p className="text-base text-slate-500">Nhóm chưa nộp báo cáo giữa kỳ.</p>
                  : <MidtermVersionList versions={detail.phienBans} />}
            </div>

            {current.trangThai === 'ChoDuyet' && (
              <div className={panel}>
                <h3 className="text-lg font-semibold">Duyệt báo cáo</h3>
                <div className="mt-3 grid gap-3 sm:grid-cols-2" role="radiogroup" aria-label="Kết quả duyệt">
                  <button type="button" role="radio" aria-checked={result === 'Duyet'} onClick={() => setResult('Duyet')}
                    className={`rounded-xl border-2 p-4 text-left ${result === 'Duyet' ? 'border-emerald-600 bg-emerald-50' : 'border-slate-200 hover:bg-slate-50'}`}>
                    <p className="font-semibold">Duyệt</p><p className="mt-1 text-sm text-slate-600">Ghi nhận báo cáo đạt yêu cầu.</p>
                  </button>
                  <button type="button" role="radio" aria-checked={result === 'YeuCauSua'} onClick={() => setResult('YeuCauSua')}
                    className={`rounded-xl border-2 p-4 text-left ${result === 'YeuCauSua' ? 'border-rose-600 bg-rose-50' : 'border-slate-200 hover:bg-slate-50'}`}>
                    <p className="font-semibold">Yêu cầu sửa</p><p className="mt-1 text-sm text-slate-600">Nhóm sửa và nộp lại nếu còn lượt.</p>
                  </button>
                </div>
                {result && (
                  <div className="mt-4">
                    <label className="block text-base font-medium" htmlFor="midterm-comment">
                      Nhận xét {needsComment ? <span className="text-rose-600">(bắt buộc)</span> : <span className="text-slate-500">(không bắt buộc)</span>}
                    </label>
                    <textarea id="midterm-comment" rows={6} maxLength={MIDTERM_MAX_COMMENT} value={comment} onChange={e => setComment(e.target.value)}
                      className="mt-1 w-full rounded-lg border border-slate-300 p-3 text-base focus:border-primary focus:outline-none focus:ring-2 focus:ring-primary/20"
                      placeholder="Nhận xét về tiến độ và chất lượng báo cáo..." />
                    <p className="mt-1 text-right text-sm text-slate-500">{comment.length}/{MIDTERM_MAX_COMMENT}</p>
                    <div className="mt-3 flex justify-end">
                      <button className={result === 'Duyet' ? primary : danger} disabled={busy || (needsComment && !comment.trim())} onClick={() => void submit()}>
                        {busy ? 'Đang gửi...' : 'Gửi kết quả'}
                      </button>
                    </div>
                  </div>
                )}
              </div>
            )}
          </div>
        )}
      </section>
    </div>
  )
}
