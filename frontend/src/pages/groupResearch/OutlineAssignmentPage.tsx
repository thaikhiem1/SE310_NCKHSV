import { useCallback, useEffect, useMemo, useState } from 'react'
import { Link } from 'react-router-dom'
import OutlineVersionList from '../../components/outline/OutlineVersionList'
import { outlineService, type OutlineAssignment, type OutlineView, type ReviewerCandidate } from '../../services/outlineService'
import { getErrorMessage } from '../../utils/getErrorMessage'
import { toast } from '../../utils/toast'
import { formatDate, panel, primary } from './shared'

/** K04: Khoa phân công giảng viên phản biện (GVPB) cho đề cương đã qua GVHD, hoặc đổi GVPB khi đang phản biện. */
export default function OutlineAssignmentPage() {
  const [items, setItems] = useState<OutlineAssignment[] | null>(null)
  const [selected, setSelected] = useState<OutlineAssignment | null>(null)
  const [detail, setDetail] = useState<OutlineView | null>(null)
  const [candidates, setCandidates] = useState<ReviewerCandidate[]>([])
  const [loading, setLoading] = useState(false)
  const [pick, setPick] = useState<number | null>(null)
  const [search, setSearch] = useState('')
  const [reason, setReason] = useState('')
  const [busy, setBusy] = useState(false)

  const load = useCallback(async () => {
    try { setItems(await outlineService.assignments()) }
    catch (e) { toast.error(getErrorMessage(e)); setItems(current => current ?? []) }
  }, [])
  useEffect(() => { void load() }, [load])

  const choose = async (item: OutlineAssignment) => {
    setSelected(item); setDetail(null); setCandidates([]); setPick(null); setSearch(''); setReason('')
    setLoading(true)
    try {
      const [view, list] = await Promise.all([outlineService.view(item.maDeTai), outlineService.candidates(item.maDeTai)])
      setDetail(view); setCandidates(list)
    } catch (e) { toast.error(getErrorMessage(e)) }
    finally { setLoading(false) }
  }

  const changing = !!selected?.maGVPB
  const shown = useMemo(() => {
    const term = search.trim().toLowerCase()
    return candidates.filter(c => !term || c.hoTen.toLowerCase().includes(term) || c.maSo.toLowerCase().includes(term))
  }, [candidates, search])

  const submit = async () => {
    if (!selected || pick === null) return
    if (changing && !reason.trim()) { toast.warning('Cần nhập lý do khi đổi GVPB.'); return }
    const chosen = candidates.find(c => c.maGiangVien === pick)
    const question = changing
      ? `Đổi GVPB của đề tài từ ${selected.gvpb} sang ${chosen?.hoTen} (${chosen?.maSo})?`
      : `Phân công ${chosen?.hoTen} (${chosen?.maSo}) phản biện đề cương của đề tài này?`
    if (!await toast.confirm(question, { confirmLabel: changing ? 'Đổi GVPB' : 'Phân công' })) return
    setBusy(true)
    try {
      await outlineService.assign(selected.maDeTai, pick, reason.trim())
      toast.success(changing ? 'Đã đổi giảng viên phản biện.' : 'Đã phân công giảng viên phản biện.')
      setSelected(null); setDetail(null); setCandidates([]); setPick(null)
      await load()
    } catch (e) { toast.error(getErrorMessage(e)) }
    finally { setBusy(false) }
  }

  if (items === null) return <div className="space-y-3" aria-busy="true">{[1, 2].map(i => <div key={i} className="h-24 animate-pulse rounded-xl bg-slate-200/70" />)}</div>
  const waiting = items.filter(i => !i.maGVPB)
  const reviewing = items.filter(i => i.maGVPB)

  const card = (item: OutlineAssignment) => (
    <button key={item.maDeTai} type="button" onClick={() => void choose(item)} aria-pressed={selected?.maDeTai === item.maDeTai}
      className={`block w-full rounded-xl border p-4 text-left transition-colors ${selected?.maDeTai === item.maDeTai ? 'border-primary bg-primary-soft/50' : 'border-slate-200 bg-white hover:bg-slate-50'}`}>
      <p className="font-semibold leading-snug">{item.tenDeTai}</p>
      <p className="mt-1 text-sm text-slate-600">Chủ nhiệm: {item.truongNhom}</p>
      <p className="text-sm text-slate-600">GVHD: {item.gvhd}</p>
      <p className="mt-2 flex flex-wrap items-center gap-2 text-sm text-slate-500">
        <span>Phiên bản {item.phienBan} · {formatDate(item.ngayNop)}</span>
        {item.gvpb
          ? <span className="rounded-full bg-primary-soft px-2 py-0.5 text-primary-dark">GVPB: {item.gvpb}</span>
          : <span className="rounded-full bg-amber-100 px-2 py-0.5 text-amber-800">Chưa có GVPB</span>}
      </p>
    </button>
  )

  return (
    <div className="grid gap-5 lg:grid-cols-[22rem_1fr]">
      <section aria-label="Đề tài cần phân công" className="space-y-3">
        <h2 className="text-lg font-semibold">Chờ phân công ({waiting.length})</h2>
        {waiting.length === 0
          ? <div className={`${panel} text-center text-base text-slate-500`}>Không có đề tài nào chờ phân công GVPB.</div>
          : waiting.map(card)}
        {reviewing.length > 0 && (
          <>
            <h2 className="pt-2 text-lg font-semibold">Đang phản biện ({reviewing.length})</h2>
            {reviewing.map(card)}
          </>
        )}
      </section>

      <section aria-label="Phân công GVPB" className="min-w-0">
        {!selected ? (
          <div className={`${panel} text-center text-base text-slate-500`}>Chọn một đề tài ở danh sách bên trái để phân công hoặc đổi GVPB.</div>
        ) : (
          <div className="space-y-5">
            <div className={panel}>
              <p className="text-sm font-medium uppercase tracking-wide text-slate-500">Đề tài</p>
              <h2 className="mt-1 text-xl font-semibold leading-snug">{selected.tenDeTai}</h2>
              <dl className="mt-3 grid gap-x-6 gap-y-1 text-base sm:grid-cols-[auto_1fr]">
                <dt className="text-slate-500">Chủ nhiệm</dt><dd>{selected.truongNhom}</dd>
                <dt className="text-slate-500">GVHD</dt><dd>{selected.gvhd}</dd>
                <dt className="text-slate-500">GVPB hiện tại</dt><dd>{selected.gvpb ?? 'Chưa phân công'}</dd>
              </dl>
              <Link className="mt-3 inline-block text-sm font-medium text-primary underline" to={`/topics/${selected.maDeTai}`}>Xem tiến trình đề tài</Link>
            </div>

            <div className={panel}>
              <h3 className="text-lg font-semibold">Đề cương</h3>
              {loading || !detail ? <div className="mt-3 h-16 animate-pulse rounded-lg bg-slate-200/70" />
                : detail.phienBans.length === 0 ? <p className="mt-2 text-base text-slate-500">Chưa có đề cương.</p>
                  : <OutlineVersionList versions={detail.phienBans} latestLabel="Mới nhất" />}
            </div>

            <div className={panel}>
              <h3 className="text-lg font-semibold">{changing ? 'Đổi giảng viên phản biện' : 'Chọn giảng viên phản biện'}</h3>
              <p className="mt-1 text-sm text-slate-500">Không chọn được GVHD của đề tài. Danh sách xếp theo số đề tài đang phản biện, ít nhất lên trước.</p>
              <input aria-label="Tìm giảng viên" placeholder="Tìm theo tên hoặc mã giảng viên..." value={search} onChange={e => setSearch(e.target.value)}
                className="mt-3 w-full rounded-lg border border-slate-300 px-3 py-2.5 text-base focus:border-primary focus:outline-none focus:ring-2 focus:ring-primary/20" />
              <ul className="mt-3 max-h-72 space-y-2 overflow-y-auto" role="radiogroup" aria-label="Giảng viên phản biện">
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
                  <label className="block text-base font-medium" htmlFor="assign-reason">Lý do đổi GVPB <span className="text-rose-600">(bắt buộc)</span></label>
                  <textarea id="assign-reason" rows={3} maxLength={1000} value={reason} onChange={e => setReason(e.target.value)}
                    className="mt-1 w-full rounded-lg border border-slate-300 p-3 text-base focus:border-primary focus:outline-none focus:ring-2 focus:ring-primary/20" />
                </div>
              )}
              <div className="mt-4 flex justify-end">
                <button className={primary} disabled={busy || pick === null || (changing && !reason.trim())} onClick={() => void submit()}>
                  {busy ? 'Đang lưu...' : changing ? 'Đổi GVPB' : 'Phân công'}
                </button>
              </div>
            </div>
          </div>
        )}
      </section>
    </div>
  )
}
