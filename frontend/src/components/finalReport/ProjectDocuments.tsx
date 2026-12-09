import { useCallback, useEffect, useRef, useState } from 'react'
import DocumentComments from './DocumentComments'
import { FileBadge, formatFileSize } from '../outline/OutlineVersionList'
import { field, formatDate, panel, primary, secondary } from '../../pages/groupResearch/shared'
import {
  FINAL_MAX_LINKS, FINAL_MAX_NOTE, FINAL_MAX_PROJECT_BYTES, finalReportService, type ProjectDocument, type ProjectDocumentsView,
} from '../../services/finalReportService'
import { validateMidtermLink } from '../../services/midtermService'
import { getErrorMessage } from '../../utils/getErrorMessage'
import { toast } from '../../utils/toast'

const ACCEPT = '.pdf,.docx,.xlsx,.zip,.txt,.png,.jpg,.jpeg'

function checkFile(file: File): string | null {
  if (!/\.(pdf|docx|xlsx|zip|txt|png|jpe?g)$/i.test(file.name)) return 'Chỉ nhận file PDF, DOCX, XLSX, ZIP, TXT, PNG hoặc JPG.'
  if (file.size === 0) return 'File rỗng.'
  if (file.size > FINAL_MAX_PROJECT_BYTES) return 'File vượt quá 25 MB.'
  return null
}

/**
 * Tài liệu dự án trong quá trình thực hiện (UC-25): thành viên nhóm nộp file hoặc liên kết Drive/Git; GVHD, GVPB (sau khi GVHD
 * duyệt báo cáo), Khoa và Admin xem. Mỗi tài liệu có luồng bình luận riêng.
 */
export default function ProjectDocuments({ topicId }: { topicId: number }) {
  const [view, setView] = useState<ProjectDocumentsView | null>(null)
  const [error, setError] = useState('')
  const [open, setOpen] = useState<number | null>(null)
  const [title, setTitle] = useState('')
  const [note, setNote] = useState('')
  const [mode, setMode] = useState<'file' | 'link'>('file')
  const [file, setFile] = useState<File | null>(null)
  const [links, setLinks] = useState<{ url: string; nhan: string }[]>([{ url: '', nhan: '' }])
  const [linkNote, setLinkNote] = useState('')
  const [busy, setBusy] = useState(false)
  const input = useRef<HTMLInputElement>(null)

  const load = useCallback(async () => {
    try { setView(await finalReportService.projectDocuments(topicId)); setError('') }
    catch (e) { setError(getErrorMessage(e)) }
  }, [topicId])
  useEffect(() => { void load() }, [load])

  const filled = links.filter(l => l.url.trim())
  const linkErrors = links.map(l => (l.url.trim() ? validateMidtermLink(l.url) : null))
  const canSubmit = title.trim().length > 0 && (mode === 'file' ? file !== null
    : filled.length > 0 && !linkErrors.some(Boolean) && linkNote.trim().length > 0)

  const submit = async () => {
    setBusy(true)
    try {
      setView(await finalReportService.addProjectDocument(topicId, {
        tieuDe: title.trim(), moTa: note.trim(), tep: mode === 'file' ? file : null,
        lienKet: mode === 'link' ? filled.map(l => ({ url: l.url.trim(), nhan: l.nhan.trim() || null })) : [], moTaLienKet: linkNote.trim(),
      }))
      setTitle(''); setNote(''); setFile(null); setLinks([{ url: '', nhan: '' }]); setLinkNote('')
      toast.success('Đã nộp tài liệu.')
    } catch (e) { toast.error(getErrorMessage(e)) }
    finally { setBusy(false) }
  }

  if (error) return <p role="alert" className="rounded-xl bg-rose-50 px-4 py-3 text-base text-rose-700">{error}</p>
  if (view === null) return <div className="h-24 animate-pulse rounded-2xl bg-slate-200/70" aria-busy="true" />

  const row = (doc: ProjectDocument) => (
    <li key={doc.maTaiLieu} className="rounded-2xl border border-slate-300 bg-white p-4">
      <div className="flex flex-wrap items-center gap-3">
        {doc.laTep ? <FileBadge kind={doc.tep?.tenFile.toLowerCase().endsWith('.pdf') ? 'pdf' : 'docx'} /> : <FileBadge kind="link" />}
        <div className="min-w-0 flex-1">
          <p className="font-semibold leading-snug">{doc.tieuDe} <span className="text-sm font-normal text-slate-500">· lần {doc.phienBan}</span></p>
          <p className="text-sm text-slate-500">{doc.nguoiNop} · {formatDate(doc.ngayNop)}{doc.tep ? ` · ${doc.tep.tenFile} (${formatFileSize(doc.tep.kichThuoc)})` : ''}</p>
          {doc.moTa && <p className="mt-1 whitespace-pre-wrap text-base text-slate-700">{doc.moTa}</p>}
          {doc.moTaLienKet && <p className="mt-1 text-sm text-slate-600">Phiên bản liên kết: {doc.moTaLienKet}</p>}
        </div>
        {doc.laTep
          ? <button className={secondary} onClick={() => void finalReportService.openProjectDocument(doc).catch(e => toast.error(getErrorMessage(e)))}>Tải về</button>
          : doc.lienKet.map(l => <a key={l.url} className={`${secondary} inline-block`} href={l.url} target="_blank" rel="noopener noreferrer nofollow">{l.nhan ?? 'Mở liên kết'}</a>)}
      </div>
      <button type="button" className="mt-2 text-base font-semibold text-primary hover:underline" aria-expanded={open === doc.maTaiLieu}
        onClick={() => setOpen(current => (current === doc.maTaiLieu ? null : doc.maTaiLieu))}>
        {open === doc.maTaiLieu ? 'Ẩn bình luận' : `Bình luận (${doc.soBinhLuan})`}
      </button>
      {open === doc.maTaiLieu && <div className="mt-3"><DocumentComments documentId={doc.maTaiLieu} /></div>}
    </li>
  )

  return (
    <div className="space-y-5">
      {view.coTheNop ? (
        <section className={panel} aria-label="Nộp tài liệu dự án">
          <h3 className="text-lg font-semibold">Nộp tài liệu dự án</h3>
          <p className="mt-1 text-sm text-slate-500">Tài liệu thiết kế, kết quả thử nghiệm, hình ảnh, mã nguồn... trong quá trình thực hiện. Mỗi lần nộp là một phiên bản mới, không ghi đè.</p>
          <div className="mt-4 grid gap-3 sm:grid-cols-2">
            <label className="block text-base font-medium">Tiêu đề <span className="text-rose-600">(bắt buộc)</span>
              <input className={field} maxLength={150} value={title} onChange={e => setTitle(e.target.value)} />
            </label>
            <label className="block text-base font-medium">Mô tả
              <input className={field} maxLength={FINAL_MAX_NOTE} value={note} onChange={e => setNote(e.target.value)} />
            </label>
          </div>
          <div className="mt-4 flex gap-2" role="radiogroup" aria-label="Nguồn tài liệu">
            {(['file', 'link'] as const).map(m => (
              <button key={m} type="button" role="radio" aria-checked={mode === m} onClick={() => setMode(m)}
                className={`rounded-lg border-2 px-4 py-2 text-base font-medium ${mode === m ? 'border-primary bg-primary-soft/50' : 'border-slate-200 hover:bg-slate-50'}`}>
                {m === 'file' ? 'Tải file lên' : 'Liên kết Drive/Git'}
              </button>
            ))}
          </div>
          {mode === 'file' ? (
            <div className="mt-3 flex flex-wrap items-center gap-3 rounded-xl border border-slate-300 bg-white p-3">
              {file ? (
                <>
                  <div className="min-w-0 flex-1"><p className="truncate font-medium">{file.name}</p><p className="text-sm text-slate-500">{formatFileSize(file.size)}</p></div>
                  <button type="button" className={secondary} onClick={() => setFile(null)}>Bỏ</button>
                </>
              ) : (
                <>
                  <button type="button" className={secondary} onClick={() => input.current?.click()}>Chọn file</button>
                  <span className="text-sm text-slate-500">PDF, DOCX, XLSX, ZIP, TXT, PNG, JPG, tối đa 25 MB.</span>
                </>
              )}
              <input ref={input} type="file" className="sr-only" tabIndex={-1} aria-label="Chọn file tài liệu" accept={ACCEPT}
                onChange={e => {
                  const picked = e.target.files?.[0]; e.target.value = ''
                  if (!picked) return
                  const problem = checkFile(picked)
                  if (problem) toast.warning(problem); else setFile(picked)
                }} />
            </div>
          ) : (
            <div className="mt-3 space-y-2">
              {links.map((l, i) => (
                <div key={i} className="grid gap-2 sm:grid-cols-[1fr_12rem_auto]">
                  <div>
                    <input className={field} aria-label={`Liên kết ${i + 1}`} placeholder="https://drive.google.com/..." value={l.url}
                      onChange={e => setLinks(list => list.map((x, j) => (j === i ? { ...x, url: e.target.value } : x)))} />
                    {linkErrors[i] && <p role="alert" className="mt-1 text-sm text-rose-700">{linkErrors[i]}</p>}
                  </div>
                  <input className={field} aria-label={`Tên liên kết ${i + 1}`} placeholder="Tên (Drive, Git...)" maxLength={100} value={l.nhan}
                    onChange={e => setLinks(list => list.map((x, j) => (j === i ? { ...x, nhan: e.target.value } : x)))} />
                  {links.length > 1 && <button type="button" className={`${secondary} self-start`} onClick={() => setLinks(list => list.filter((_, j) => j !== i))}>Xóa</button>}
                </div>
              ))}
              {links.length < FINAL_MAX_LINKS && <button type="button" className={secondary} onClick={() => setLinks(list => [...list, { url: '', nhan: '' }])}>+ Thêm liên kết</button>}
              <label className="block text-base font-medium">Mô tả phiên bản hoặc mã commit <span className="text-rose-600">(bắt buộc)</span>
                <input className={field} maxLength={FINAL_MAX_NOTE} value={linkNote} placeholder="Ví dụ: commit 3f2a9c1, thư mục báo cáo tuần 6" onChange={e => setLinkNote(e.target.value)} />
              </label>
              <p className="text-sm text-slate-500">Chỉ nhận liên kết https. Hệ thống không tải nội dung liên kết, hãy chia sẻ quyền truy cập cho GVHD.</p>
            </div>
          )}
          <div className="mt-4 flex justify-end">
            <button className={primary} disabled={busy || !canSubmit} onClick={() => void submit()}>{busy ? 'Đang nộp...' : 'Nộp tài liệu'}</button>
          </div>
        </section>
      ) : view.lyDoKhongNop && (
        <p role="status" className="rounded-xl border border-slate-300 bg-slate-50 p-4 text-base text-slate-700">{view.lyDoKhongNop}</p>
      )}

      <section aria-label="Tài liệu đã nộp">
        <h3 className="mb-3 text-lg font-semibold">Tài liệu đã nộp ({view.taiLieus.length})</h3>
        {view.taiLieus.length === 0
          ? <div className={`${panel} text-center text-base text-slate-500`}>Chưa có tài liệu dự án nào.</div>
          : <ul className="space-y-3">{view.taiLieus.map(row)}</ul>}
      </section>
    </div>
  )
}
