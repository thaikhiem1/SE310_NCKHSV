import { useCallback, useEffect, useRef, useState } from 'react'
import { Link } from 'react-router-dom'
import OutlineVersionList, { FileBadge, formatFileSize } from '../../components/outline/OutlineVersionList'
import {
  OUTLINE_MAX_COMMENT, outlineService, type OutlineView, type ReviewerPending, type ReviewerResult,
} from '../../services/outlineService'
import { getErrorMessage } from '../../utils/getErrorMessage'
import { toast } from '../../utils/toast'
import { formatDate, panel, primary, secondary, danger, warning } from '../groupResearch/shared'

const OPTIONS: { value: ReviewerResult; title: string; hint: string; box: string }[] = [
  { value: 'Dat', title: 'Đạt', hint: 'Chuyển Khoa xác nhận kết quả.', box: 'border-emerald-600 bg-emerald-50' },
  { value: 'YeuCauSua', title: 'Yêu cầu sửa', hint: 'Nhóm sửa và nộp lại. Tính vào số vòng sửa tối đa.', box: 'border-amber-500 bg-amber-50' },
  { value: 'KhongDat', title: 'Không đạt', hint: 'Chuyển Khoa xác nhận. Nếu Khoa xác nhận, đề tài kết thúc.', box: 'border-rose-600 bg-rose-50' },
]

/** GV07: GVPB phản biện đề cương và gửi kết quả Đạt, Yêu cầu sửa hoặc Không đạt. */
export default function OutlineReviewPage() {
  const [items, setItems] = useState<ReviewerPending[] | null>(null)
  const [selected, setSelected] = useState<ReviewerPending | null>(null)
  const [detail, setDetail] = useState<OutlineView | null>(null)
  const [detailLoading, setDetailLoading] = useState(false)
  const [result, setResult] = useState<ReviewerResult | null>(null)
  const [comment, setComment] = useState('')
  const [busy, setBusy] = useState(false)
  const [minutes, setMinutes] = useState<File | null>(null)
  const fileInput = useRef<HTMLInputElement>(null)

  const load = useCallback(async () => {
    try { setItems(await outlineService.reviewerPending()) }
    catch (e) { toast.error(getErrorMessage(e)); setItems(current => current ?? []) }
  }, [])
  useEffect(() => { void load() }, [load])

  const choose = async (item: ReviewerPending) => {
    setSelected(item); setDetail(null); setResult(null); setComment(''); setMinutes(null)
    setDetailLoading(true)
    try { setDetail(await outlineService.view(item.maDeTai)) }
    catch (e) { toast.error(getErrorMessage(e)) }
    finally { setDetailLoading(false) }
  }

  const needsComment = result === 'YeuCauSua' || result === 'KhongDat'
  // Khi vượt số vòng sửa, Yêu cầu sửa cũng trở thành Không đạt và phải có biên bản.
  const overLimit = !!selected && result === 'YeuCauSua' && selected.soVongDaSua + 1 > selected.soVongToiDa
  const needsMinutes = result === 'Dat' || result === 'KhongDat' || overLimit

  const pickMinutes = (file: File | undefined) => {
    if (!file) return
    if (!/\.(pdf|docx)$/i.test(file.name)) { toast.warning('Chỉ nhận file PDF hoặc DOCX.'); return }
    if (file.size > 20 * 1024 * 1024) { toast.warning('File vượt quá 20 MB.'); return }
    setMinutes(file)
  }
  // Yêu cầu sửa khi đã dùng hết số vòng: hệ thống sẽ ghi Không đạt.

  const submit = async () => {
    if (!selected || !result) return
    if (needsMinutes && !minutes) { toast.warning('Cần nộp biên bản phản biện (PDF hoặc DOCX).'); return }
    if (needsComment && !comment.trim()) { toast.warning('Cần nhập nhận xét khi yêu cầu sửa hoặc đánh giá không đạt.'); return }
    const label = OPTIONS.find(o => o.value === result)!.title
    const question = overLimit
      ? `Nhóm đã sửa đủ ${selected.soVongToiDa} vòng. Yêu cầu sửa thêm sẽ được ghi là KHÔNG ĐẠT và chuyển Khoa xác nhận. Tiếp tục?`
      : `Gửi kết quả phản biện "${label}" cho đề tài này?`
    if (!await toast.confirm(question, { danger: result !== 'Dat', confirmLabel: `Gửi: ${label}` })) return
    setBusy(true)
    try {
      const response = await outlineService.reviewerReview(selected.maDeTai, result, comment.trim(), minutes)
      toast.success(response.biEpKhongDat
        ? 'Đã gửi. Vì vượt số vòng sửa nên kết quả được ghi là Không đạt, chờ Khoa xác nhận.'
        : result === 'YeuCauSua' ? 'Đã trả đề cương về cho nhóm sửa.' : 'Đã gửi kết quả phản biện, chờ Khoa xác nhận.')
      setSelected(null); setDetail(null); setResult(null); setComment(''); setMinutes(null)
      await load()
    } catch (e) { toast.error(getErrorMessage(e)) }
    finally { setBusy(false) }
  }

  if (items === null) return <div className="space-y-3" aria-busy="true">{[1, 2].map(i => <div key={i} className="h-24 animate-pulse rounded-xl bg-slate-200/70" />)}</div>

  return (
    <div className="grid gap-5 lg:grid-cols-[22rem_1fr]">
      <section aria-label="Đề cương chờ phản biện" className="space-y-3">
        <h2 className="text-lg font-semibold">Chờ phản biện ({items.length})</h2>
        {items.length === 0 ? (
          <div className={`${panel} text-center text-base text-slate-500`}>Không có đề cương nào đang chờ bạn phản biện.</div>
        ) : items.map(item => (
          <button key={item.maDeTai} type="button" onClick={() => void choose(item)} aria-pressed={selected?.maDeTai === item.maDeTai}
            className={`block w-full rounded-xl border p-4 text-left transition-colors ${selected?.maDeTai === item.maDeTai ? 'border-primary bg-primary-soft/50' : 'border-slate-200 bg-white hover:bg-slate-50'}`}>
            <p className="font-semibold leading-snug">{item.tenDeTai}</p>
            <p className="mt-1 text-sm text-slate-600">Chủ nhiệm: {item.truongNhom}</p>
            <p className="mt-2 flex flex-wrap items-center gap-2 text-sm text-slate-500">
              <span>Phiên bản {item.phienBan}</span>
              <span>· {formatDate(item.ngayNop)}</span>
              {item.daNopLai && <span className="rounded-full bg-slate-200 px-2 py-0.5 text-slate-700">Đã nộp lại</span>}
              {item.nopMuon && <span className="rounded-full bg-amber-100 px-2 py-0.5 text-amber-800">Nộp muộn</span>}
              <span className="rounded-full bg-primary-soft px-2 py-0.5 text-primary-dark">Đã sửa {item.soVongDaSua}/{item.soVongToiDa} vòng</span>
            </p>
          </button>
        ))}
      </section>

      <section aria-label="Chi tiết phản biện" className="min-w-0">
        {!selected ? (
          <div className={`${panel} text-center text-base text-slate-500`}>Chọn một đề tài ở danh sách bên trái để xem đề cương và phản biện.</div>
        ) : (
          <div className="space-y-5">
            <div className={panel}>
              <p className="text-sm font-medium uppercase tracking-wide text-slate-500">Đề tài</p>
              <h2 className="mt-1 text-xl font-semibold leading-snug">{selected.tenDeTai}</h2>
              <dl className="mt-3 grid gap-x-6 gap-y-1 text-base sm:grid-cols-[auto_1fr]">
                <dt className="text-slate-500">Chủ nhiệm</dt><dd>{selected.truongNhom}</dd>
                <dt className="text-slate-500">Thành viên</dt><dd>{selected.thanhVien.length ? selected.thanhVien.join(', ') : 'Không có'}</dd>
                <dt className="text-slate-500">Số vòng sửa</dt><dd>Đã yêu cầu sửa {selected.soVongDaSua} trên tối đa {selected.soVongToiDa} vòng</dd>
              </dl>
              <Link className="mt-3 inline-block text-sm font-medium text-primary underline" to={`/topics/${selected.maDeTai}`}>Xem tiến trình đề tài</Link>
            </div>

            <div className={panel}>
              <h3 className="text-lg font-semibold">Các phiên bản đề cương</h3>
              {detailLoading || !detail ? <div className="mt-3 h-16 animate-pulse rounded-lg bg-slate-200/70" />
                : <OutlineVersionList versions={detail.phienBans} latestLabel="Cần phản biện" />}
            </div>

            <div className={panel}>
              <h3 className="text-lg font-semibold">Kết quả phản biện</h3>
              <div className="mt-3 grid gap-3 sm:grid-cols-3" role="radiogroup" aria-label="Kết quả phản biện">
                {OPTIONS.map(option => (
                  <button key={option.value} type="button" role="radio" aria-checked={result === option.value} onClick={() => setResult(option.value)}
                    className={`rounded-xl border-2 p-4 text-left ${result === option.value ? option.box : 'border-slate-200 hover:bg-slate-50'}`}>
                    <p className="font-semibold">{option.title}</p>
                    <p className="mt-1 text-sm text-slate-600">{option.hint}</p>
                  </button>
                ))}
              </div>

              {overLimit && (
                <p role="alert" className="mt-3 rounded-lg border border-amber-300 bg-amber-50 p-3 text-base text-amber-900">
                  Nhóm đã sửa đủ số vòng tối đa. Nếu chọn Yêu cầu sửa, hệ thống sẽ ghi kết quả là Không đạt và chuyển Khoa xác nhận.
                </p>
              )}

              {result && (
                <div className="mt-4">
                  <label className="block text-base font-medium" htmlFor="review-comment">
                    Nhận xét {needsComment ? <span className="text-rose-600">(bắt buộc)</span> : <span className="text-slate-500">(không bắt buộc)</span>}
                  </label>
                  <textarea id="review-comment" rows={6} maxLength={OUTLINE_MAX_COMMENT} value={comment} onChange={e => setComment(e.target.value)}
                    className="mt-1 w-full rounded-lg border border-slate-300 p-3 text-base focus:border-primary focus:outline-none focus:ring-2 focus:ring-primary/20"
                    placeholder={needsComment ? 'Nêu rõ lý do và những điểm cần sửa...' : 'Ghi chú thêm cho Khoa (nếu có)...'} />
                  <p className="mt-1 text-right text-sm text-slate-500">{comment.length}/{OUTLINE_MAX_COMMENT}</p>
                  <div className="mt-4">
                    <p className="text-base font-medium">
                      Biên bản phản biện {needsMinutes ? <span className="text-rose-600">(bắt buộc)</span> : <span className="text-slate-500">(không bắt buộc)</span>}
                    </p>
                    <input ref={fileInput} type="file" hidden accept=".pdf,.docx" aria-label="Chọn file biên bản phản biện"
                      onChange={e => { pickMinutes(e.target.files?.[0]); e.target.value = '' }} />
                    {minutes ? (
                      <div className="mt-2 flex flex-wrap items-center gap-3 rounded-xl border border-slate-200 p-3">
                        <FileBadge kind={minutes.name.toLowerCase().endsWith('.pdf') ? 'pdf' : 'docx'} />
                        <div className="min-w-0 flex-1">
                          <p className="truncate font-medium">{minutes.name}</p>
                          <p className="text-sm text-slate-500">{formatFileSize(minutes.size)}</p>
                        </div>
                        <button type="button" className={secondary} onClick={() => fileInput.current?.click()}>Chọn file khác</button>
                        <button type="button" className={secondary} onClick={() => setMinutes(null)}>Bỏ</button>
                      </div>
                    ) : (
                      <button type="button" onClick={() => fileInput.current?.click()}
                        className="mt-2 w-full rounded-xl border-2 border-dashed border-slate-300 p-5 text-center text-base text-slate-600 hover:bg-slate-50">
                        Chọn file biên bản (PDF hoặc DOCX, tối đa 20 MB)
                      </button>
                    )}
                    <p className="mt-1 text-sm text-slate-500">Khoa sẽ xem biên bản này khi xác nhận kết quả. File DOCX được chuyển sang PDF để xem.</p>
                  </div>
                  <div className="mt-3 flex justify-end">
                    <button className={result === 'Dat' ? primary : result === 'YeuCauSua' && !overLimit ? warning : danger}
                      disabled={busy || (needsComment && !comment.trim()) || (needsMinutes && !minutes)} onClick={() => void submit()}>
                      {busy ? 'Đang gửi...' : 'Gửi kết quả'}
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
