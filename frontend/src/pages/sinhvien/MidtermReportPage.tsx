import { useCallback, useEffect, useRef, useState, type DragEvent } from 'react'
import RegistrationDeadline from '../../components/common/RegistrationDeadline'
import MidtermVersionList from '../../components/midterm/MidtermVersionList'
import { FileBadge, formatFileSize } from '../../components/outline/OutlineVersionList'
import {
  MIDTERM_MAX_LINKS, MIDTERM_MAX_REPORT_BYTES, MIDTERM_MAX_ZIP_BYTES, MIDTERM_STATUS, midtermService, validateMidtermLink,
  type MidtermLink, type MidtermView,
} from '../../services/midtermService'
import { getErrorMessage } from '../../utils/getErrorMessage'
import { toast } from '../../utils/toast'
import { field, panel, primary, secondary } from '../groupResearch/shared'

function checkReport(file: File): string | null {
  if (!/\.(pdf|docx)$/i.test(file.name)) return 'Báo cáo chỉ nhận file PDF hoặc DOCX.'
  if (file.size === 0) return 'File rỗng.'
  if (file.size > MIDTERM_MAX_REPORT_BYTES) return 'Báo cáo vượt quá 20 MB.'
  return null
}

function checkZip(file: File): string | null {
  if (!/\.zip$/i.test(file.name)) return 'Source code chỉ nhận file .zip.'
  if (file.size === 0) return 'File rỗng.'
  if (file.size > MIDTERM_MAX_ZIP_BYTES) return 'Source code vượt quá 50 MB.'
  return null
}

/** SV08: nhóm trưởng nộp báo cáo giữa kỳ (báo cáo bắt buộc, source code .zip và liên kết https tùy chọn). */
export default function MidtermReportPage() {
  const [view, setView] = useState<MidtermView | null>(null)
  const [report, setReport] = useState<File | null>(null)
  const [zip, setZip] = useState<File | null>(null)
  const [links, setLinks] = useState<{ url: string; nhan: string }[]>([])
  const [dragging, setDragging] = useState(false)
  const [busy, setBusy] = useState(false)
  const reportInput = useRef<HTMLInputElement>(null)
  const zipInput = useRef<HTMLInputElement>(null)

  const load = useCallback(async () => {
    try { setView(await midtermService.mine()) }
    catch (e) { toast.error(getErrorMessage(e)); setView(current => current ?? null) }
  }, [])
  useEffect(() => { void load() }, [load])

  const pickReport = (file: File | undefined) => {
    if (!file) return
    const error = checkReport(file)
    if (error) { toast.warning(error); return }
    setReport(file)
  }
  const pickZip = (file: File | undefined) => {
    if (!file) return
    const error = checkZip(file)
    if (error) { toast.warning(error); return }
    setZip(file)
  }
  const onDrop = (event: DragEvent<HTMLDivElement>) => { event.preventDefault(); setDragging(false); pickReport(event.dataTransfer.files[0]) }

  const linkErrors = links.map(l => (l.url.trim() ? validateMidtermLink(l.url) : null))
  const hasLinkError = linkErrors.some(Boolean)

  const submit = async () => {
    if (!view?.maDeTai || !report) return
    const filled: MidtermLink[] = links.filter(l => l.url.trim()).map(l => ({ url: l.url.trim(), nhan: l.nhan.trim() || null }))
    setBusy(true)
    try {
      setView(await midtermService.submit(view.maDeTai, report, zip, filled))
      setReport(null); setZip(null); setLinks([])
      toast.success('Đã nộp báo cáo giữa kỳ. Đang chờ giảng viên hướng dẫn duyệt.')
    } catch (e) { toast.error(getErrorMessage(e)) }
    finally { setBusy(false) }
  }

  if (view === null) return <div className="space-y-3" aria-busy="true"><div className="h-32 animate-pulse rounded-2xl bg-slate-200" /></div>
  if (view.tinhHuong !== 'Ready') {
    return <div className={`${panel} text-center text-base text-slate-600`}>
      {view.tinhHuong === 'NoGroup' ? 'Bạn chưa thuộc nhóm nào.' : 'Nhóm của bạn chưa có đề tài.'}
    </div>
  }

  const status = MIDTERM_STATUS[view.trangThai]
  return (
    <div className="space-y-5">
      <section className={panel}>
        <p className="text-sm font-medium uppercase tracking-wide text-slate-500">Đề tài</p>
        <h2 className="mt-1 text-xl font-semibold leading-snug">{view.tenDeTai}</h2>
        <div className="mt-3 flex flex-wrap items-center gap-2 text-sm">
          <span className={`rounded-full px-3 py-1 font-semibold ${status.chip}`}>Báo cáo giữa kỳ: {status.label}</span>
          {view.daBat && <span className="text-slate-600">Đã nộp {view.soLanDaNop}/{view.soLanToiDa} lần</span>}
        </div>
        {view.daBat && <RegistrationDeadline mo={view.moNop} han={view.hanNop} action="nộp báo cáo giữa kỳ" />}
        <p className="mt-3 text-sm text-slate-600">Báo cáo giữa kỳ không tính điểm. Nhận xét của giảng viên hướng dẫn sẽ được dùng khi chấm điểm quá trình cuối kỳ.</p>
      </section>

      {!view.daBat && view.phienBans.length === 0 && (
        <div className={`${panel} text-center text-base text-slate-600`}>Đợt này không yêu cầu báo cáo giữa kỳ.</div>
      )}

      {view.coTheNop && (
        <section className={panel} aria-label="Nộp báo cáo giữa kỳ">
          <h3 className="text-lg font-semibold">{view.phienBans.length > 0 ? 'Nộp lại báo cáo giữa kỳ' : 'Nộp báo cáo giữa kỳ'}</h3>

          <div className="mt-4">
            <p className="text-base font-medium">Báo cáo <span className="text-rose-600">(bắt buộc)</span></p>
            <div onDragOver={e => { e.preventDefault(); setDragging(true) }} onDragLeave={() => setDragging(false)} onDrop={onDrop}
              className={`mt-2 rounded-xl border-2 border-dashed p-5 text-center transition-colors ${dragging ? 'border-primary bg-primary-soft' : 'border-slate-300 bg-slate-50'}`}>
              {report ? (
                <div className="flex flex-wrap items-center justify-center gap-3">
                  <FileBadge kind={report.name.toLowerCase().endsWith('.pdf') ? 'pdf' : 'docx'} />
                  <div className="text-left"><p className="font-medium">{report.name}</p><p className="text-sm text-slate-500">{formatFileSize(report.size)}</p></div>
                  <button type="button" className={secondary} onClick={() => reportInput.current?.click()}>Chọn file khác</button>
                  <button type="button" className={secondary} onClick={() => setReport(null)}>Bỏ</button>
                </div>
              ) : (
                <>
                  <p className="text-base text-slate-700">Kéo thả file vào đây hoặc</p>
                  <button type="button" className={`${primary} mt-2`} onClick={() => reportInput.current?.click()}>Chọn file báo cáo</button>
                  <p className="mt-2 text-sm text-slate-500">PDF hoặc DOCX, tối đa 20 MB. DOCX được chuyển sang PDF để xem.</p>
                </>
              )}
              <input ref={reportInput} type="file" className="sr-only" tabIndex={-1} aria-label="Chọn file báo cáo" accept=".pdf,.docx"
                onChange={e => { pickReport(e.target.files?.[0]); e.target.value = '' }} />
            </div>
          </div>

          <div className="mt-5">
            <p className="text-base font-medium">Source code <span className="font-normal text-slate-500">(tùy chọn)</span></p>
            <div className="mt-2 flex flex-wrap items-center gap-3 rounded-xl border border-slate-300 bg-white p-3">
              {zip ? (
                <>
                  <span aria-hidden className="flex size-11 items-center justify-center rounded-lg bg-violet-100 text-xs font-bold text-violet-700">ZIP</span>
                  <div className="min-w-0 flex-1"><p className="truncate font-medium">{zip.name}</p><p className="text-sm text-slate-500">{formatFileSize(zip.size)}</p></div>
                  <button type="button" className={secondary} onClick={() => zipInput.current?.click()}>Chọn file khác</button>
                  <button type="button" className={secondary} onClick={() => setZip(null)}>Bỏ</button>
                </>
              ) : (
                <>
                  <button type="button" className={secondary} onClick={() => zipInput.current?.click()}>Chọn file .zip</button>
                  <span className="text-sm text-slate-500">Tối đa 50 MB. Hệ thống không giải nén hay quét nội dung file.</span>
                </>
              )}
              <input ref={zipInput} type="file" className="sr-only" tabIndex={-1} aria-label="Chọn file source code" accept=".zip"
                onChange={e => { pickZip(e.target.files?.[0]); e.target.value = '' }} />
            </div>
          </div>

          <div className="mt-5">
            <p className="text-base font-medium">Liên kết <span className="font-normal text-slate-500">(tùy chọn, tối đa {MIDTERM_MAX_LINKS}, chỉ nhận https)</span></p>
            <ul className="mt-2 space-y-2">
              {links.map((link, index) => (
                <li key={index} className="grid gap-2 sm:grid-cols-[1fr_12rem_auto]">
                  <div>
                    <input className={field} aria-label={`Liên kết ${index + 1}`} placeholder="https://github.com/nhom/de-tai" value={link.url}
                      onChange={e => setLinks(list => list.map((l, i) => (i === index ? { ...l, url: e.target.value } : l)))} />
                    {linkErrors[index] && <p role="alert" className="mt-1 text-sm text-rose-700">{linkErrors[index]}</p>}
                  </div>
                  <input className={field} aria-label={`Tên liên kết ${index + 1}`} placeholder="Tên (Git, Drive...)" maxLength={100} value={link.nhan}
                    onChange={e => setLinks(list => list.map((l, i) => (i === index ? { ...l, nhan: e.target.value } : l)))} />
                  <button type="button" className={`${secondary} self-start`} onClick={() => setLinks(list => list.filter((_, i) => i !== index))}>Xóa</button>
                </li>
              ))}
            </ul>
            {links.length < MIDTERM_MAX_LINKS && (
              <button type="button" className={`${secondary} mt-2`} onClick={() => setLinks(list => [...list, { url: '', nhan: '' }])}>+ Thêm liên kết</button>
            )}
            <p className="mt-2 text-sm text-slate-500">Hệ thống không tải nội dung liên kết. Hãy chắc chắn giảng viên hướng dẫn có quyền truy cập (ví dụ chia sẻ Drive hoặc repository).</p>
          </div>

          <div className="mt-5 flex justify-end">
            <button className={primary} disabled={busy || !report || hasLinkError} onClick={() => void submit()}>{busy ? 'Đang nộp...' : 'Nộp báo cáo'}</button>
          </div>
        </section>
      )}

      {!view.coTheNop && view.laNhomTruong && view.lyDoKhongNop && view.daBat && (
        <p role="status" className="rounded-xl border border-slate-300 bg-slate-50 p-4 text-base text-slate-700">{view.lyDoKhongNop}</p>
      )}
      {!view.laNhomTruong && view.daBat && <p className="rounded-xl border border-slate-300 bg-slate-50 p-4 text-base text-slate-700">Chỉ nhóm trưởng nộp báo cáo giữa kỳ. Bạn có thể xem các lần nộp tại đây.</p>}

      {view.phienBans.length > 0 && (
        <section className={panel} aria-label="Các lần nộp">
          <h3 className="mb-3 text-lg font-semibold">Các lần nộp</h3>
          <MidtermVersionList versions={view.phienBans} />
        </section>
      )}
    </div>
  )
}
