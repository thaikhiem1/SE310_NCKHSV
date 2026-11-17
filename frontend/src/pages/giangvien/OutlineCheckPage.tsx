import { useCallback, useEffect, useState } from 'react'
import { Link } from 'react-router-dom'
import {
  OUTLINE_MAX_COMMENT, outlineService, type OutlinePending, type OutlineVersion, type OutlineView,
} from '../../services/outlineService'
import { getErrorMessage } from '../../utils/getErrorMessage'
import { toast } from '../../utils/toast'
import { formatDate, panel, primary, secondary, danger } from '../groupResearch/shared'

const formatSize = (bytes: number) => bytes >= 1024 * 1024
  ? `${(bytes / 1024 / 1024).toFixed(1)} MB`
  : `${Math.max(1, Math.round(bytes / 1024))} KB`

function FileBadge({ kind }: { kind: string }) {
  const isPdf = kind.toLowerCase() === 'pdf'
  return (
    <span aria-hidden className={`flex size-11 shrink-0 items-center justify-center rounded-lg text-xs font-bold ${isPdf ? 'bg-rose-100 text-rose-700' : 'bg-blue-100 text-blue-700'}`}>
      {isPdf ? 'PDF' : 'DOCX'}
    </span>
  )
}

/** GV04: GVHD kiểm tra đề cương nhóm đã nộp, chọn Đạt (chuyển Khoa phân công GVPB) hoặc Trả về nhóm sửa. */
export default function OutlineCheckPage() {
  const [items, setItems] = useState<OutlinePending[] | null>(null)
  const [selected, setSelected] = useState<OutlinePending | null>(null)
  const [detail, setDetail] = useState<OutlineView | null>(null)
  const [detailLoading, setDetailLoading] = useState(false)
  const [decision, setDecision] = useState<'dat' | 'tra' | null>(null)
  const [comment, setComment] = useState('')
  const [busy, setBusy] = useState(false)

  const load = useCallback(async () => {
    try { setItems(await outlineService.pending()) }
    catch (e) { toast.error(getErrorMessage(e)); setItems(current => current ?? []) }
  }, [])
  useEffect(() => { void load() }, [load])

  const choose = async (item: OutlinePending) => {
    setSelected(item); setDetail(null); setDecision(null); setComment('')
    setDetailLoading(true)
    try { setDetail(await outlineService.view(item.maDeTai)) }
    catch (e) { toast.error(getErrorMessage(e)) }
    finally { setDetailLoading(false) }
  }

  const open = async (version: OutlineVersion, original: boolean) => {
    try { await outlineService.open(version, original) } catch (e) { toast.error(getErrorMessage(e)) }
  }

  const submit = async () => {
    if (!selected || !decision) return
    const pass = decision === 'dat'
    if (!pass && !comment.trim()) { toast.warning('Cần nhập nhận xét khi trả đề cương về.'); return }
    const question = pass
      ? 'Xác nhận đề cương đạt và chuyển Khoa phân công giảng viên phản biện?'
      : 'Trả đề cương về cho nhóm sửa và nộp lại?'
    if (!await toast.confirm(question, { danger: !pass, confirmLabel: pass ? 'Xác nhận Đạt' : 'Trả về nhóm' })) return
    setBusy(true)
    try {
      await outlineService.supervisorReview(selected.maDeTai, pass, comment.trim())
      toast.success(pass ? 'Đã duyệt đề cương, chuyển Khoa phân công GVPB.' : 'Đã trả đề cương về cho nhóm.')
      setSelected(null); setDetail(null); setDecision(null); setComment('')
      await load()
    } catch (e) { toast.error(getErrorMessage(e)) }
    finally { setBusy(false) }
  }

  if (items === null) return <div className="space-y-3" aria-busy="true">{[1, 2].map(i => <div key={i} className="h-24 animate-pulse rounded-xl bg-slate-200/70" />)}</div>

  return (
    <div className="grid gap-5 lg:grid-cols-[22rem_1fr]">
      <section aria-label="Đề cương chờ kiểm tra" className="space-y-3">
        <h2 className="text-lg font-semibold">Chờ kiểm tra ({items.length})</h2>
        {items.length === 0 ? (
          <div className={`${panel} text-center text-base text-slate-500`}>Không có đề cương nào đang chờ bạn kiểm tra.</div>
        ) : items.map(item => (
          <button key={item.maDeTai} type="button" onClick={() => void choose(item)} aria-pressed={selected?.maDeTai === item.maDeTai}
            className={`block w-full rounded-xl border p-4 text-left transition-colors ${selected?.maDeTai === item.maDeTai ? 'border-primary bg-primary-soft/50' : 'border-slate-200 bg-white hover:bg-slate-50'}`}>
            <p className="font-semibold leading-snug">{item.tenDeTai}</p>
            <p className="mt-1 text-sm text-slate-600">Chủ nhiệm: {item.truongNhom}</p>
            <p className="mt-2 flex flex-wrap items-center gap-2 text-sm text-slate-500">
              <span>Phiên bản {item.phienBan}</span>
              <span>· {formatDate(item.ngayNop)}</span>
              {item.lanNopLai > 0 && <span className="rounded-full bg-slate-200 px-2 py-0.5 text-slate-700">Nộp lại lần {item.lanNopLai}</span>}
              {item.nopMuon && <span className="rounded-full bg-amber-100 px-2 py-0.5 text-amber-800">Nộp muộn</span>}
            </p>
          </button>
        ))}
      </section>

      <section aria-label="Chi tiết đề cương" className="min-w-0">
        {!selected ? (
          <div className={`${panel} text-center text-base text-slate-500`}>Chọn một đề tài ở danh sách bên trái để xem đề cương và kiểm tra.</div>
        ) : (
          <div className="space-y-5">
            <div className={panel}>
              <p className="text-sm font-medium uppercase tracking-wide text-slate-500">Đề tài</p>
              <h2 className="mt-1 text-xl font-semibold leading-snug">{selected.tenDeTai}</h2>
              <dl className="mt-3 grid gap-x-6 gap-y-1 text-base sm:grid-cols-[auto_1fr]">
                <dt className="text-slate-500">Chủ nhiệm</dt><dd>{selected.truongNhom}</dd>
                <dt className="text-slate-500">Thành viên</dt><dd>{selected.thanhVien.length ? selected.thanhVien.join(', ') : 'Không có'}</dd>
              </dl>
              <Link className="mt-3 inline-block text-sm font-medium text-primary underline" to={`/topics/${selected.maDeTai}`}>Xem tiến trình đề tài</Link>
            </div>

            <div className={panel}>
              <h3 className="text-lg font-semibold">Các phiên bản đề cương</h3>
              {detailLoading || !detail ? <div className="mt-3 h-16 animate-pulse rounded-lg bg-slate-200/70" /> : (
                <ul className="mt-3 space-y-3">
                  {detail.phienBans.map((version, index) => (
                    <li key={version.maTaiLieu} className={`flex flex-wrap items-center gap-3 rounded-xl border p-3 ${index === 0 ? 'border-primary/40 bg-primary-soft/40' : 'border-slate-200'}`}>
                      <FileBadge kind={version.loaiGoc} />
                      <div className="min-w-0 flex-1">
                        <p className="flex flex-wrap items-center gap-2 font-medium">
                          <span className="truncate">{version.tenFile}</span>
                          <span className="rounded-full bg-slate-200 px-2 py-0.5 text-sm">Phiên bản {version.phienBan}</span>
                          {index === 0 && <span className="rounded-full bg-primary px-2 py-0.5 text-sm text-white">Cần kiểm tra</span>}
                          {version.nopMuon && <span className="rounded-full bg-amber-100 px-2 py-0.5 text-sm text-amber-800">Nộp muộn</span>}
                        </p>
                        <p className="text-sm text-slate-500">{formatSize(version.kichThuoc)} · {version.nguoiNop} · {formatDate(version.ngayNop)}</p>
                      </div>
                      <div className="flex gap-2">
                        <button className={secondary} onClick={() => void open(version, false)}>Xem PDF</button>
                        {version.coBanGoc && <button className={secondary} onClick={() => void open(version, true)}>Tải bản gốc</button>}
                      </div>
                    </li>
                  ))}
                </ul>
              )}
            </div>

            <div className={panel}>
              <h3 className="text-lg font-semibold">Kết quả kiểm tra</h3>
              <div className="mt-3 grid gap-3 sm:grid-cols-2" role="radiogroup" aria-label="Kết quả kiểm tra">
                <button type="button" role="radio" aria-checked={decision === 'dat'} onClick={() => setDecision('dat')}
                  className={`rounded-xl border-2 p-4 text-left ${decision === 'dat' ? 'border-emerald-600 bg-emerald-50' : 'border-slate-200 hover:bg-slate-50'}`}>
                  <p className="font-semibold text-emerald-800">Đạt</p>
                  <p className="mt-1 text-sm text-slate-600">Chuyển Khoa phân công giảng viên phản biện.</p>
                </button>
                <button type="button" role="radio" aria-checked={decision === 'tra'} onClick={() => setDecision('tra')}
                  className={`rounded-xl border-2 p-4 text-left ${decision === 'tra' ? 'border-amber-500 bg-amber-50' : 'border-slate-200 hover:bg-slate-50'}`}>
                  <p className="font-semibold text-amber-800">Trả về nhóm sửa</p>
                  <p className="mt-1 text-sm text-slate-600">Nhóm nộp lại. Không tính vào số vòng phản biện.</p>
                </button>
              </div>

              {decision && (
                <div className="mt-4">
                  <label className="block text-base font-medium" htmlFor="outline-comment">
                    Nhận xét {decision === 'tra' ? <span className="text-rose-600">(bắt buộc)</span> : <span className="text-slate-500">(không bắt buộc)</span>}
                  </label>
                  <textarea id="outline-comment" rows={5} maxLength={OUTLINE_MAX_COMMENT} value={comment} onChange={e => setComment(e.target.value)}
                    className="mt-1 w-full rounded-lg border border-slate-300 p-3 text-base focus:border-primary focus:outline-none focus:ring-2 focus:ring-primary/20"
                    placeholder={decision === 'tra' ? 'Nêu rõ những điểm nhóm cần bổ sung hoặc chỉnh sửa...' : 'Ghi chú thêm cho nhóm và Khoa (nếu có)...'} />
                  <p className="mt-1 text-right text-sm text-slate-500">{comment.length}/{OUTLINE_MAX_COMMENT}</p>
                  <div className="mt-3 flex justify-end">
                    <button className={decision === 'dat' ? primary : danger} disabled={busy || (decision === 'tra' && !comment.trim())} onClick={() => void submit()}>
                      {busy ? 'Đang gửi...' : decision === 'dat' ? 'Xác nhận Đạt' : 'Trả về nhóm'}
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
