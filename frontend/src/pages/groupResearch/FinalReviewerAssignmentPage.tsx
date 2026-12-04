import { useCallback, useEffect, useMemo, useState } from 'react'
import { Link } from 'react-router-dom'
import { finalReportService, type FinalReviewerItem } from '../../services/finalReportService'
import { outlineService, type ReviewerCandidate } from '../../services/outlineService'
import { getErrorMessage } from '../../utils/getErrorMessage'
import { toast } from '../../utils/toast'
import { topicStatusShort } from '../../utils/topicDisplay'
import { panel, primary, secondary } from './shared'

/**
 * K04 (tab GVPB chấm báo cáo): Khoa xác nhận hoặc đổi giảng viên phản biện chấm báo cáo cuối kỳ. Mặc định giữ GVPB đã phản biện
 * đề cương; mỗi đề tài chỉ có một GVPB đang hiệu lực, GVPB không được là GVHD, và không đổi người khi GVPB đã chốt điểm.
 */
export default function FinalReviewerAssignmentPage() {
  const [items, setItems] = useState<FinalReviewerItem[] | null>(null)
  const [selected, setSelected] = useState<FinalReviewerItem | null>(null)
  const [candidates, setCandidates] = useState<ReviewerCandidate[]>([])
  const [loading, setLoading] = useState(false)
  const [pick, setPick] = useState<number | null>(null)
  const [search, setSearch] = useState('')
  const [reason, setReason] = useState('')
  const [busy, setBusy] = useState(false)

  const load = useCallback(async () => {
    try { setItems(await finalReportService.reviewerAssignments()) }
    catch (e) { toast.error(getErrorMessage(e)); setItems(current => current ?? []) }
  }, [])
  useEffect(() => { void load() }, [load])

  const choose = async (item: FinalReviewerItem) => {
    setSelected(item); setCandidates([]); setPick(null); setSearch(''); setReason(''); setLoading(true)
    try { setCandidates(await outlineService.candidates(item.maDeTai)) }
    catch (e) { toast.error(getErrorMessage(e)) }
    finally { setLoading(false) }
  }

  const shown = useMemo(() => {
    const term = search.trim().toLowerCase()
    return candidates.filter(c => !term || c.hoTen.toLowerCase().includes(term) || c.maSo.toLowerCase().includes(term))
  }, [candidates, search])

  const assign = async (reviewerId: number, why: string, question: string, confirmLabel: string) => {
    if (!selected) return
    if (!await toast.confirm(question, { confirmLabel })) return
    setBusy(true)
    try {
      await finalReportService.assignReviewer(selected.maDeTai, reviewerId, why)
      toast.success('Đã phân công GVPB chấm báo cáo cuối kỳ.')
      setSelected(null); setCandidates([]); setPick(null)
      await load()
    } catch (e) { toast.error(getErrorMessage(e)) }
    finally { setBusy(false) }
  }

  if (items === null) return <div className="space-y-3" aria-busy="true">{[1, 2].map(i => <div key={i} className="h-24 animate-pulse rounded-xl bg-slate-200/70" />)}</div>
  const waiting = items.filter(i => i.giaiDoanGVPB !== 'ChamBaoCao')
  const assigned = items.filter(i => i.giaiDoanGVPB === 'ChamBaoCao')
  const changing = selected?.maGVPB != null
  const outlineReviewer = selected?.giaiDoanGVPB === 'PhanBienDeCuong'

  const card = (item: FinalReviewerItem) => (
    <button key={item.maDeTai} type="button" onClick={() => void choose(item)} aria-pressed={selected?.maDeTai === item.maDeTai}
      className={`block w-full rounded-xl border p-4 text-left transition-colors ${selected?.maDeTai === item.maDeTai ? 'border-primary bg-primary-soft/50' : 'border-slate-200 bg-white hover:bg-slate-50'}`}>
      <p className="font-semibold leading-snug">{item.tenDeTai}</p>
      <p className="mt-1 text-sm text-slate-600">Chủ nhiệm: {item.truongNhom}</p>
      <p className="text-sm text-slate-600">GVHD: {item.gvhd}</p>
      <p className="mt-2 flex flex-wrap items-center gap-2 text-sm text-slate-500">
        <span className="rounded-full bg-slate-100 px-2 py-0.5 text-slate-700">{topicStatusShort(item.trangThaiDeTai)}</span>
        {item.gvpb
          ? <span className="rounded-full bg-primary-soft px-2 py-0.5 text-primary-dark">GVPB: {item.gvpb}{item.giaiDoanGVPB === 'PhanBienDeCuong' ? ' (đề cương)' : ''}</span>
          : <span className="rounded-full bg-amber-100 px-2 py-0.5 text-amber-800">Chưa có GVPB</span>}
        {item.diemGVPBDaChot && <span className="rounded-full bg-emerald-100 px-2 py-0.5 text-emerald-800">Đã chốt điểm</span>}
      </p>
    </button>
  )

  return (
    <div className="grid gap-5 lg:grid-cols-[22rem_1fr]">
      <section aria-label="Đề tài" className="space-y-3">
        <h2 className="text-lg font-semibold">Chờ xác nhận ({waiting.length})</h2>
        {waiting.length === 0
          ? <div className={`${panel} text-center text-base text-slate-500`}>Mọi đề tài đang thực hiện đã có GVPB chấm báo cáo.</div>
          : waiting.map(card)}
        {assigned.length > 0 && (<><h2 className="pt-2 text-lg font-semibold">Đã phân công ({assigned.length})</h2>{assigned.map(card)}</>)}
      </section>

      <section aria-label="Phân công GVPB chấm báo cáo" className="min-w-0">
        {!selected ? (
          <div className={`${panel} text-center text-base text-slate-500`}>Chọn một đề tài ở danh sách bên trái để xác nhận hoặc đổi GVPB chấm báo cáo cuối kỳ.</div>
        ) : (
          <div className="space-y-5">
            <div className={panel}>
              <h2 className="text-xl font-semibold leading-snug">{selected.tenDeTai}</h2>
              <dl className="mt-3 grid gap-x-6 gap-y-1 text-base sm:grid-cols-[auto_1fr]">
                <dt className="text-slate-500">Chủ nhiệm</dt><dd>{selected.truongNhom}</dd>
                <dt className="text-slate-500">GVHD</dt><dd>{selected.gvhd}</dd>
                <dt className="text-slate-500">GVPB hiện tại</dt><dd>{selected.gvpb ?? 'Chưa phân công'}{outlineReviewer ? ' (đã phản biện đề cương, chưa xác nhận chấm báo cáo)' : ''}</dd>
              </dl>
              <Link className="mt-3 inline-block text-sm font-medium text-primary underline" to={`/topics/${selected.maDeTai}`}>Xem tiến trình đề tài</Link>
            </div>

            {!selected.coTheDoi ? (
              <p role="status" className="rounded-xl border border-slate-300 bg-slate-50 p-4 text-base text-slate-700">GVPB đã chốt điểm nên không đổi người chấm được.</p>
            ) : (
              <div className={panel}>
                {outlineReviewer && selected.maGVPB && (
                  <div className="mb-5 rounded-xl border border-emerald-200 bg-emerald-50 p-4">
                    <p className="font-semibold">Giữ GVPB đã phản biện đề cương</p>
                    <p className="mt-1 text-sm text-slate-700">Xác nhận {selected.gvpb} chấm báo cáo cuối kỳ (không cần lý do).</p>
                    <button className={`${primary} mt-3`} disabled={busy}
                      onClick={() => void assign(selected.maGVPB!, '', `Xác nhận ${selected.gvpb} làm GVPB chấm báo cáo cuối kỳ?`, 'Xác nhận')}>
                      {busy ? 'Đang lưu...' : 'Xác nhận GVPB này'}
                    </button>
                  </div>
                )}
                <h3 className="text-lg font-semibold">{changing ? 'Đổi giảng viên chấm báo cáo' : 'Chọn giảng viên chấm báo cáo'}</h3>
                <p className="mt-1 text-sm text-slate-500">Không chọn được GVHD của đề tài. Danh sách xếp theo số đề tài đang phản biện, ít nhất lên trước.</p>
                <input aria-label="Tìm giảng viên" placeholder="Tìm theo tên hoặc mã giảng viên..." value={search} onChange={e => setSearch(e.target.value)}
                  className="mt-3 w-full rounded-lg border border-slate-300 px-3 py-2.5 text-base focus:border-primary focus:outline-none focus:ring-2 focus:ring-primary/20" />
                <ul className="mt-3 max-h-72 space-y-2 overflow-y-auto" role="radiogroup" aria-label="Giảng viên chấm báo cáo">
                  {loading ? <li className="h-12 animate-pulse rounded-lg bg-slate-200/70" />
                    : shown.length === 0 ? <li className="rounded-lg bg-slate-50 p-3 text-center text-base text-slate-500">Không có giảng viên phù hợp.</li>
                      : shown.map(c => (
                        <li key={c.maGiangVien}>
                          <button type="button" role="radio" aria-checked={pick === c.maGiangVien} onClick={() => setPick(c.maGiangVien)}
                            disabled={c.maGiangVien === selected.maGVPB}
                            className={`flex w-full items-center justify-between gap-3 rounded-lg border-2 p-3 text-left disabled:cursor-not-allowed disabled:opacity-50 ${pick === c.maGiangVien ? 'border-primary bg-primary-soft/50' : 'border-slate-200 hover:bg-slate-50'}`}>
                            <span><span className="font-medium">{c.hoTen}</span> <span className="text-slate-500">({c.maSo})</span>
                              {c.maGiangVien === selected.maGVPB && <span className="ml-2 text-sm text-slate-500">đang là GVPB</span>}</span>
                            <span className="shrink-0 rounded-full bg-slate-100 px-2 py-0.5 text-sm text-slate-700">{c.dangPhanBien} đề tài</span>
                          </button>
                        </li>
                      ))}
                </ul>
                {changing && (
                  <div className="mt-4">
                    <label className="block text-base font-medium" htmlFor="final-assign-reason">Lý do đổi GVPB <span className="text-rose-600">(bắt buộc)</span></label>
                    <textarea id="final-assign-reason" rows={3} maxLength={1000} value={reason} onChange={e => setReason(e.target.value)}
                      className="mt-1 w-full rounded-lg border border-slate-300 p-3 text-base focus:border-primary focus:outline-none focus:ring-2 focus:ring-primary/20" />
                  </div>
                )}
                <div className="mt-4 flex justify-end gap-2">
                  <button className={secondary} onClick={() => setSelected(null)}>Đóng</button>
                  <button className={primary} disabled={busy || pick === null || (changing && !reason.trim())}
                    onClick={() => {
                      const chosen = candidates.find(c => c.maGiangVien === pick)
                      void assign(pick!, reason.trim(), changing
                        ? `Đổi GVPB chấm báo cáo từ ${selected.gvpb} sang ${chosen?.hoTen} (${chosen?.maSo})?`
                        : `Phân công ${chosen?.hoTen} (${chosen?.maSo}) chấm báo cáo cuối kỳ?`, changing ? 'Đổi GVPB' : 'Phân công')
                    }}>
                    {busy ? 'Đang lưu...' : changing ? 'Đổi GVPB' : 'Phân công'}
                  </button>
                </div>
              </div>
            )}
          </div>
        )}
      </section>
    </div>
  )
}
