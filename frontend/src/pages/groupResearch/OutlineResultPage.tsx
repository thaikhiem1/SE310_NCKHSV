import { useCallback, useEffect, useState } from 'react'
import { Link } from 'react-router-dom'
import OutlineVersionList from '../../components/outline/OutlineVersionList'
import { OUTLINE_MAX_COMMENT, outlineService, type FacultyOutlineItem, type OutlineView } from '../../services/outlineService'
import { getErrorMessage } from '../../utils/getErrorMessage'
import { toast } from '../../utils/toast'
import { formatDate, panel, primary, danger } from './shared'

const RESULT_LABEL: Record<string, string> = { Dat: 'Đạt', YeuCauSua: 'Yêu cầu sửa', KhongDat: 'Không đạt' }
const resultBadge = (value: string) =>
  value === 'Dat' ? 'bg-emerald-100 text-emerald-800' : value === 'YeuCauSua' ? 'bg-amber-100 text-amber-800' : 'bg-rose-100 text-rose-800'

/** K05: Khoa xem biên bản và nhận xét của GVPB rồi xác nhận kết quả đề cương (Đạt hoặc Không đạt). */
export default function OutlineResultPage() {
  const [items, setItems] = useState<FacultyOutlineItem[] | null>(null)
  const [selected, setSelected] = useState<FacultyOutlineItem | null>(null)
  const [detail, setDetail] = useState<OutlineView | null>(null)
  const [detailLoading, setDetailLoading] = useState(false)
  const [decision, setDecision] = useState<boolean | null>(null)
  const [comment, setComment] = useState('')
  const [busy, setBusy] = useState(false)

  const load = useCallback(async () => {
    try { setItems(await outlineService.facultyResults()) }
    catch (e) { toast.error(getErrorMessage(e)); setItems(current => current ?? []) }
  }, [])
  useEffect(() => { void load() }, [load])

  const choose = async (item: FacultyOutlineItem) => {
    setSelected(item); setDetail(null); setDecision(null); setComment('')
    setDetailLoading(true)
    try { setDetail(await outlineService.view(item.maDeTai)) }
    catch (e) { toast.error(getErrorMessage(e)) }
    finally { setDetailLoading(false) }
  }

  // Khoa quyết định cuối, nhưng khi Không đạt hoặc khác kết quả GVPB thì phải nêu lý do.
  const differs = !!selected && decision !== null && decision !== (selected.ketQuaGVPB === 'Dat')
  const needsReason = decision === false || differs

  const submit = async () => {
    if (!selected || decision === null) return
    if (needsReason && !comment.trim()) { toast.warning('Cần nhập lý do.'); return }
    const question = decision
      ? 'Xác nhận đề cương ĐẠT? Đề tài sẽ chuyển sang bước chờ chủ nhiệm và GVHD xác nhận thực hiện.'
      : 'Xác nhận đề cương KHÔNG ĐẠT? Đề tài sẽ kết thúc, phân công GVHD và GVPB bị kết thúc, không thể hoàn tác.'
    if (!await toast.confirm(question, { danger: !decision, confirmLabel: decision ? 'Xác nhận Đạt' : 'Xác nhận Không đạt' })) return
    setBusy(true)
    try {
      await outlineService.facultyConfirm(selected.maDeTai, decision, comment.trim())
      toast.success(decision ? 'Đã xác nhận đề cương đạt.' : 'Đã xác nhận đề cương không đạt. Đề tài kết thúc.')
      setSelected(null); setDetail(null); setDecision(null); setComment('')
      await load()
    } catch (e) { toast.error(getErrorMessage(e)) }
    finally { setBusy(false) }
  }

  if (items === null) return <div className="space-y-3" aria-busy="true">{[1, 2].map(i => <div key={i} className="h-24 animate-pulse rounded-xl bg-slate-200/70" />)}</div>

  return (
    <div className="grid gap-5 lg:grid-cols-[22rem_1fr]">
      <section aria-label="Đề cương chờ xác nhận" className="space-y-3">
        <h2 className="text-lg font-semibold">Chờ xác nhận ({items.length})</h2>
        {items.length === 0 ? (
          <div className={`${panel} text-center text-base text-slate-500`}>Không có đề cương nào chờ Khoa xác nhận.</div>
        ) : items.map(item => (
          <button key={item.maDeTai} type="button" onClick={() => void choose(item)} aria-pressed={selected?.maDeTai === item.maDeTai}
            className={`block w-full rounded-xl border p-4 text-left transition-colors ${selected?.maDeTai === item.maDeTai ? 'border-primary bg-primary-soft/50' : 'border-slate-200 bg-white hover:bg-slate-50'}`}>
            <p className="font-semibold leading-snug">{item.tenDeTai}</p>
            <p className="mt-1 text-sm text-slate-600">Chủ nhiệm: {item.truongNhom}</p>
            <p className="mt-2 flex flex-wrap items-center gap-2 text-sm text-slate-500">
              <span className={`rounded-full px-2 py-0.5 ${resultBadge(item.ketQuaGVPB)}`}>GVPB: {RESULT_LABEL[item.ketQuaGVPB] ?? item.ketQuaGVPB}</span>
              <span>{formatDate(item.ngayPhanBien)}</span>
              {item.bienBans.length === 0 && <span className="rounded-full bg-amber-100 px-2 py-0.5 text-amber-800">Chưa có biên bản</span>}
            </p>
          </button>
        ))}
      </section>

      <section aria-label="Chi tiết xác nhận" className="min-w-0">
        {!selected ? (
          <div className={`${panel} text-center text-base text-slate-500`}>Chọn một đề tài ở danh sách bên trái để xem biên bản phản biện và xác nhận.</div>
        ) : (
          <div className="space-y-5">
            <div className={panel}>
              <p className="text-sm font-medium uppercase tracking-wide text-slate-500">Đề tài</p>
              <h2 className="mt-1 text-xl font-semibold leading-snug">{selected.tenDeTai}</h2>
              <dl className="mt-3 grid gap-x-6 gap-y-1 text-base sm:grid-cols-[auto_1fr]">
                <dt className="text-slate-500">Chủ nhiệm</dt><dd>{selected.truongNhom}</dd>
                <dt className="text-slate-500">GVHD</dt><dd>{selected.gvhd || 'Chưa có'}</dd>
                <dt className="text-slate-500">GVPB</dt><dd>{selected.gvpb ?? 'Chưa có'}</dd>
                <dt className="text-slate-500">Vòng sửa</dt><dd>Đã sửa {selected.soVongDaSua} trên tối đa {selected.soVongToiDa} vòng</dd>
              </dl>
              <Link className="mt-3 inline-block text-sm font-medium text-primary underline" to={`/topics/${selected.maDeTai}`}>Xem tiến trình đề tài</Link>
            </div>

            <div className={panel}>
              <h3 className="text-lg font-semibold">Kết quả phản biện của GVPB</h3>
              <p className="mt-2"><span className={`rounded-full px-3 py-1 text-base font-medium ${resultBadge(selected.ketQuaGVPB)}`}>{RESULT_LABEL[selected.ketQuaGVPB] ?? selected.ketQuaGVPB}</span></p>
              <p className="mt-3 whitespace-pre-wrap text-base">{selected.nhanXetGVPB || 'GVPB không ghi nhận xét.'}</p>
              {selected.lichSuPhanBien.length > 1 && (
                <details className="mt-3">
                  <summary className="cursor-pointer text-sm font-medium text-primary">Các lần phản biện trước ({selected.lichSuPhanBien.length - 1})</summary>
                  <ul className="mt-2 space-y-2">
                    {selected.lichSuPhanBien.slice(0, -1).map(entry => (
                      <li key={entry.soVong + entry.thoiGian} className="rounded-lg bg-slate-50 p-3 text-sm">
                        <p className="font-medium">Lần {entry.soVong}: {RESULT_LABEL[entry.ketQua] ?? entry.ketQua} · {formatDate(entry.thoiGian)}</p>
                        {entry.nhanXet && <p className="mt-1 whitespace-pre-wrap text-slate-600">{entry.nhanXet}</p>}
                      </li>
                    ))}
                  </ul>
                </details>
              )}
            </div>

            <div className={panel}>
              <h3 className="text-lg font-semibold">Biên bản phản biện</h3>
              {selected.bienBans.length === 0
                ? <p className="mt-2 text-base text-slate-500">GVPB chưa nộp biên bản.</p>
                : <OutlineVersionList versions={selected.bienBans} latestLabel="Mới nhất" />}
            </div>

            <div className={panel}>
              <h3 className="text-lg font-semibold">Các phiên bản đề cương</h3>
              {detailLoading || !detail ? <div className="mt-3 h-16 animate-pulse rounded-lg bg-slate-200/70" />
                : <OutlineVersionList versions={detail.phienBans} latestLabel="Mới nhất" />}
            </div>

            <div className={panel}>
              <h3 className="text-lg font-semibold">Xác nhận của Khoa</h3>
              <div className="mt-3 grid gap-3 sm:grid-cols-2" role="radiogroup" aria-label="Kết quả xác nhận">
                <button type="button" role="radio" aria-checked={decision === true} onClick={() => setDecision(true)}
                  className={`rounded-xl border-2 p-4 text-left ${decision === true ? 'border-emerald-600 bg-emerald-50' : 'border-slate-200 hover:bg-slate-50'}`}>
                  <p className="font-semibold">Đạt</p>
                  <p className="mt-1 text-sm text-slate-600">Chuyển sang bước chủ nhiệm và GVHD xác nhận thực hiện.</p>
                </button>
                <button type="button" role="radio" aria-checked={decision === false} onClick={() => setDecision(false)}
                  className={`rounded-xl border-2 p-4 text-left ${decision === false ? 'border-rose-600 bg-rose-50' : 'border-slate-200 hover:bg-slate-50'}`}>
                  <p className="font-semibold">Không đạt</p>
                  <p className="mt-1 text-sm text-slate-600">Đề tài kết thúc, phân công GVHD và GVPB bị kết thúc.</p>
                </button>
              </div>
              {differs && (
                <p role="alert" className="mt-3 rounded-lg border border-amber-300 bg-amber-50 p-3 text-base text-amber-900">
                  Lựa chọn này khác kết quả của GVPB ({RESULT_LABEL[selected.ketQuaGVPB]}). Vui lòng nêu lý do.
                </p>
              )}
              {decision !== null && (
                <div className="mt-4">
                  <label className="block text-base font-medium" htmlFor="faculty-comment">
                    Lý do {needsReason ? <span className="text-rose-600">(bắt buộc)</span> : <span className="text-slate-500">(không bắt buộc)</span>}
                  </label>
                  <textarea id="faculty-comment" rows={5} maxLength={OUTLINE_MAX_COMMENT} value={comment} onChange={e => setComment(e.target.value)}
                    className="mt-1 w-full rounded-lg border border-slate-300 p-3 text-base focus:border-primary focus:outline-none focus:ring-2 focus:ring-primary/20" />
                  <p className="mt-1 text-right text-sm text-slate-500">{comment.length}/{OUTLINE_MAX_COMMENT}</p>
                  <div className="mt-3 flex justify-end">
                    <button className={decision ? primary : danger} disabled={busy || (needsReason && !comment.trim())} onClick={() => void submit()}>
                      {busy ? 'Đang gửi...' : decision ? 'Xác nhận Đạt' : 'Xác nhận Không đạt'}
                    </button>
                  </div>
                </div>
              )}
            </div>
          </div>
        )}
      </section>
    </div>
  )
}
