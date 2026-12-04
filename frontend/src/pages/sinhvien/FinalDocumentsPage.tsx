import { useCallback, useEffect, useRef, useState, type DragEvent } from 'react'
import RegistrationDeadline from '../../components/common/RegistrationDeadline'
import FinalVersionList from '../../components/finalReport/FinalVersionList'
import ProjectDocuments from '../../components/finalReport/ProjectDocuments'
import { FileBadge, formatFileSize } from '../../components/outline/OutlineVersionList'
import {
  FINAL_MAX_LINKS, FINAL_MAX_NOTE, FINAL_MAX_REPORT_BYTES, FINAL_MAX_ZIP_BYTES, FINAL_REPORT_STATUS, finalReportService,
  type FinalReportView,
} from '../../services/finalReportService'
import { validateMidtermLink } from '../../services/midtermService'
import { getErrorMessage } from '../../utils/getErrorMessage'
import { toast } from '../../utils/toast'
import { topicStatusLabel } from '../../utils/topicDisplay'
import { field, panel, primary, secondary } from '../groupResearch/shared'

function checkReport(file: File): string | null {
  if (!/\.(pdf|docx)$/i.test(file.name)) return 'Báo cáo chỉ nhận file PDF hoặc DOCX.'
  if (file.size === 0) return 'File rỗng.'
  if (file.size > FINAL_MAX_REPORT_BYTES) return 'Báo cáo vượt quá 20 MB.'
  return null
}

function checkZip(file: File): string | null {
  if (!/\.zip$/i.test(file.name)) return 'Source code chỉ nhận file .zip.'
  if (file.size === 0) return 'File rỗng.'
  if (file.size > FINAL_MAX_ZIP_BYTES) return 'Source code vượt quá 50 MB.'
  return null
}

function SubmitForm({ view, onDone }: { view: FinalReportView; onDone: (next: FinalReportView) => void }) {
  const [report, setReport] = useState<File | null>(null)
  const [zip, setZip] = useState<File | null>(null)
  const [source, setSource] = useState<'zip' | 'link'>('zip')
  const [links, setLinks] = useState<{ url: string; nhan: string }[]>([{ url: '', nhan: '' }])
  const [linkNote, setLinkNote] = useState('')
  const [dragging, setDragging] = useState(false)
  const [busy, setBusy] = useState(false)
  const reportInput = useRef<HTMLInputElement>(null)
  const zipInput = useRef<HTMLInputElement>(null)

  const pickReport = (file: File | undefined) => {
    if (!file) return
    const error = checkReport(file)
    if (error) toast.warning(error); else setReport(file)
  }
  const onDrop = (event: DragEvent<HTMLDivElement>) => { event.preventDefault(); setDragging(false); pickReport(event.dataTransfer.files[0]) }

  const filled = links.filter(l => l.url.trim())
  const linkErrors = links.map(l => (l.url.trim() ? validateMidtermLink(l.url) : null))
  const sourceReady = source === 'zip' ? zip !== null : filled.length > 0 && !linkErrors.some(Boolean) && linkNote.trim().length > 0
  const resubmit = view.phienBans.length > 0

  const submit = async () => {
    if (!view.maDeTai || !report) return
    if (!await toast.confirm(`Nộp báo cáo cuối kỳ (lần ${view.soLanDaNop + 1}/${view.soLanToiDa})? Sau khi nộp, giảng viên hướng dẫn sẽ duyệt và bạn chỉ nộp lại khi được yêu cầu.`, { confirmLabel: 'Nộp báo cáo' })) return
    setBusy(true)
    try {
      onDone(await finalReportService.submit(view.maDeTai, report, source === 'zip' ? zip : null,
        source === 'link' ? filled.map(l => ({ url: l.url.trim(), nhan: l.nhan.trim() || null })) : [], linkNote.trim()))
      toast.success('Đã nộp báo cáo cuối kỳ. Đang chờ giảng viên hướng dẫn duyệt.')
    } catch (e) { toast.error(getErrorMessage(e)) }
    finally { setBusy(false) }
  }

  return (
    <section className={panel} aria-label="Nộp báo cáo cuối kỳ">
      <h3 className="text-lg font-semibold">{resubmit ? 'Nộp lại báo cáo cuối kỳ' : 'Nộp báo cáo cuối kỳ (bản chốt)'}</h3>
      <p className="mt-1 text-sm text-slate-500">Bản chốt gồm báo cáo và source code. Bản nháp và báo cáo giữa kỳ không nộp ở đây.</p>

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
        <p className="text-base font-medium">Source code <span className="text-rose-600">(bắt buộc, chọn một)</span></p>
        <div className="mt-2 flex gap-2" role="radiogroup" aria-label="Cách nộp source code">
          {(['zip', 'link'] as const).map(m => (
            <button key={m} type="button" role="radio" aria-checked={source === m} onClick={() => setSource(m)}
              className={`rounded-lg border-2 px-4 py-2 text-base font-medium ${source === m ? 'border-primary bg-primary-soft/50' : 'border-slate-200 hover:bg-slate-50'}`}>
              {m === 'zip' ? 'File .zip' : 'Liên kết Drive/Git'}
            </button>
          ))}
        </div>
        {source === 'zip' ? (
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
              onChange={e => { const f = e.target.files?.[0]; e.target.value = ''; if (!f) return; const error = checkZip(f); if (error) toast.warning(error); else setZip(f) }} />
          </div>
        ) : (
          <div className="mt-2 space-y-2">
            {links.map((l, i) => (
              <div key={i} className="grid gap-2 sm:grid-cols-[1fr_12rem_auto]">
                <div>
                  <input className={field} aria-label={`Liên kết ${i + 1}`} placeholder="https://github.com/nhom/de-tai" value={l.url}
                    onChange={e => setLinks(list => list.map((x, j) => (j === i ? { ...x, url: e.target.value } : x)))} />
                  {linkErrors[i] && <p role="alert" className="mt-1 text-sm text-rose-700">{linkErrors[i]}</p>}
                </div>
                <input className={field} aria-label={`Tên liên kết ${i + 1}`} placeholder="Tên (Git, Drive...)" maxLength={100} value={l.nhan}
                  onChange={e => setLinks(list => list.map((x, j) => (j === i ? { ...x, nhan: e.target.value } : x)))} />
                {links.length > 1 && <button type="button" className={`${secondary} self-start`} onClick={() => setLinks(list => list.filter((_, j) => j !== i))}>Xóa</button>}
              </div>
            ))}
            {links.length < FINAL_MAX_LINKS && <button type="button" className={secondary} onClick={() => setLinks(list => [...list, { url: '', nhan: '' }])}>+ Thêm liên kết</button>}
            <label className="block text-base font-medium">Mô tả phiên bản hoặc mã commit <span className="text-rose-600">(bắt buộc)</span>
              <input className={field} maxLength={FINAL_MAX_NOTE} value={linkNote} placeholder="Ví dụ: commit 3f2a9c1 trên nhánh main" onChange={e => setLinkNote(e.target.value)} />
            </label>
            <p className="text-sm text-slate-500">Chỉ nhận liên kết https. Hệ thống lưu liên kết và mô tả tại thời điểm nộp, không tải nội dung liên kết.</p>
          </div>
        )}
      </div>

      <div className="mt-5 flex justify-end">
        <button className={primary} disabled={busy || !report || !sourceReady} onClick={() => void submit()}>{busy ? 'Đang nộp...' : 'Nộp báo cáo'}</button>
      </div>
    </section>
  )
}

function ReportTab({ view, onChange }: { view: FinalReportView; onChange: (next: FinalReportView) => void }) {
  const status = FINAL_REPORT_STATUS[view.trangThai]
  const latest = view.phienBans[0]
  return (
    <div className="space-y-5">
      <section className={panel}>
        <div className="flex flex-wrap items-center gap-2 text-sm">
          <span className={`rounded-full px-3 py-1 font-semibold ${status.chip}`}>Báo cáo cuối kỳ: {status.label}</span>
          <span className="text-slate-600">Đã nộp {view.soLanDaNop}/{view.soLanToiDa} lần</span>
          <span className="rounded-full bg-slate-100 px-3 py-1 text-slate-700">Đề tài: {topicStatusLabel(view.trangThaiDeTai)}</span>
        </div>
        <RegistrationDeadline mo={view.moNop} han={view.hanNop} action="nộp báo cáo cuối kỳ" />
        {view.daGiaHanNop && <p className="mt-2 text-sm text-slate-600">Khoa đã gia hạn hạn nộp cho đề tài của bạn.</p>}
        {view.trangThai === 'CanSua' && latest?.duyetGVHD && (
          <p role="status" className="mt-3 rounded-lg border border-rose-200 bg-rose-50 px-3 py-2 text-base text-rose-900">
            Giảng viên hướng dẫn yêu cầu nộp lại. Xem nhận xét ở lần nộp {latest.phienBan} bên dưới rồi nộp bản mới.
          </p>
        )}
        {view.trangThai === 'DaDuyet' && <p role="status" className="mt-3 rounded-lg border border-emerald-200 bg-emerald-50 px-3 py-2 text-base text-emerald-900">Báo cáo đã được duyệt. Đề tài chuyển sang bước chấm điểm; điểm chỉ hiển thị sau khi Khoa công bố.</p>}
      </section>

      {view.coTheNop && <SubmitForm view={view} onDone={onChange} />}
      {!view.coTheNop && view.lyDoKhongNop && <p role="status" className="rounded-xl border border-slate-300 bg-slate-50 p-4 text-base text-slate-700">{view.lyDoKhongNop}</p>}

      {view.phienBans.length > 0 && (
        <section className={panel} aria-label="Các lần nộp">
          <h3 className="mb-3 text-lg font-semibold">Các lần nộp</h3>
          <FinalVersionList versions={view.phienBans} />
        </section>
      )}
    </div>
  )
}

/** SV09: tài liệu dự án và báo cáo cuối kỳ. Chỉ nhóm trưởng nộp bản chốt; mọi thành viên nộp tài liệu dự án và bình luận. */
export default function FinalDocumentsPage() {
  const [view, setView] = useState<FinalReportView | null>(null)
  const [tab, setTab] = useState<'report' | 'docs'>('report')
  const load = useCallback(async () => {
    try { setView(await finalReportService.mine()) }
    catch (e) { toast.error(getErrorMessage(e)); setView(current => current) }
  }, [])
  useEffect(() => { void load() }, [load])

  if (view === null) return <div className="space-y-3" aria-busy="true"><div className="h-32 animate-pulse rounded-2xl bg-slate-200" /></div>
  if (view.tinhHuong !== 'Ready' || view.maDeTai === null) {
    return <div className={`${panel} text-center text-base text-slate-600`}>{view.tinhHuong === 'NoGroup' ? 'Bạn chưa thuộc nhóm nào.' : 'Nhóm của bạn chưa có đề tài.'}</div>
  }
  return (
    <div className="space-y-5">
      <section className={`${panel} flex flex-wrap items-center justify-between gap-3`}>
        <div>
          <p className="text-sm font-medium uppercase tracking-wide text-slate-500">Đề tài</p>
          <h2 className="mt-1 text-xl font-semibold leading-snug">{view.tenDeTai}</h2>
        </div>
        <button type="button" className={secondary} onClick={() => void load()}>↻ Làm mới</button>
      </section>
      <div role="tablist" aria-label="Tài liệu và báo cáo" className="flex gap-2 border-b border-slate-200">
        {([['report', 'Báo cáo cuối kỳ'], ['docs', 'Tài liệu dự án']] as const).map(([key, label]) => (
          <button key={key} type="button" role="tab" aria-selected={tab === key} onClick={() => setTab(key)}
            className={`-mb-px border-b-2 px-4 py-2.5 text-base font-semibold ${tab === key ? 'border-primary text-primary' : 'border-transparent text-slate-600 hover:text-slate-900'}`}>{label}</button>
        ))}
      </div>
      {tab === 'report' ? <ReportTab view={view} onChange={setView} /> : <ProjectDocuments topicId={view.maDeTai} />}
    </div>
  )
}
