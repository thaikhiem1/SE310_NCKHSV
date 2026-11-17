import { useCallback, useEffect, useRef, useState, type DragEvent } from 'react'
import { Link } from 'react-router-dom'
import TopicStatusBadge from '../../components/topics/TopicStatusBadge'
import { OUTLINE_MAX_BYTES, outlineService, type OutlineVersion, type OutlineView } from '../../services/outlineService'
import { getErrorMessage } from '../../utils/getErrorMessage'
import { toast } from '../../utils/toast'
import { buildOutlineSteps, type OutlineStep } from '../../utils/topicDisplay'
import { formatDate, panel, primary, secondary } from '../groupResearch/shared'

const formatSize = (bytes: number) => bytes >= 1024 * 1024
  ? `${(bytes / 1024 / 1024).toFixed(1)} MB`
  : `${Math.max(1, Math.round(bytes / 1024))} KB`

function validateFile(file: File): string | null {
  const name = file.name.toLowerCase()
  if (!name.endsWith('.pdf') && !name.endsWith('.docx')) return 'Chỉ nhận file PDF hoặc DOCX.'
  if (file.size === 0) return 'File rỗng.'
  if (file.size > OUTLINE_MAX_BYTES) return 'File vượt quá 20 MB.'
  return null
}

/** Còn bao lâu đến hạn, kèm mức độ khẩn để tô màu. */
function deadlineInfo(iso: string) {
  const days = Math.ceil((new Date(iso).getTime() - Date.now()) / 86_400_000)
  if (days < 0) return { text: 'Đã quá hạn', tone: 'bg-rose-100 text-rose-800 border-rose-200' }
  if (days === 0) return { text: 'Hạn nộp là hôm nay', tone: 'bg-rose-100 text-rose-800 border-rose-200' }
  if (days <= 3) return { text: `Còn ${days} ngày`, tone: 'bg-amber-100 text-amber-800 border-amber-200' }
  return { text: `Còn ${days} ngày`, tone: 'bg-emerald-100 text-emerald-800 border-emerald-200' }
}

const STEP_DOT: Record<OutlineStep['state'], string> = {
  done: 'border-emerald-600 bg-emerald-600 text-white',
  current: 'border-primary bg-primary text-white ring-4 ring-primary/20',
  upcoming: 'border-slate-300 bg-white text-slate-400',
  failed: 'border-rose-600 bg-rose-600 text-white ring-4 ring-rose-200',
}
const STEP_MARK: Record<OutlineStep['state'], string> = { done: '✓', current: '●', upcoming: '', failed: '✕' }

function Stepper({ steps }: { steps: OutlineStep[] }) {
  if (steps.length === 0) return null
  return (
    <ol className="mt-5 flex gap-0 overflow-x-auto pb-1" aria-label="Các bước của đề cương">
      {steps.map((step, index) => (
        <li key={step.key} className="relative flex min-w-[6.5rem] flex-1 flex-col items-center text-center">
          {index > 0 && (
            <span aria-hidden className={`absolute left-[-50%] top-4 h-0.5 w-full ${steps[index - 1].state === 'done' ? 'bg-emerald-500' : 'bg-slate-200'}`} />
          )}
          <span className={`relative z-10 flex size-8 items-center justify-center rounded-full border-2 text-sm font-bold ${STEP_DOT[step.state]}`}>
            {STEP_MARK[step.state] || index + 1}
          </span>
          <span className={`mt-2 px-1 text-sm leading-tight ${step.state === 'current' ? 'font-semibold text-primary' : step.state === 'failed' ? 'font-semibold text-rose-700' : 'text-slate-600'}`}>
            {step.label}
          </span>
        </li>
      ))}
    </ol>
  )
}

function FileBadge({ kind }: { kind: string }) {
  const isPdf = kind.toLowerCase() === 'pdf'
  const isLink = kind.toLowerCase() === 'link'
  return (
    <span aria-hidden className={`flex size-11 shrink-0 items-center justify-center rounded-lg text-xs font-bold ${isLink ? 'bg-cyan-100 text-cyan-800' : isPdf ? 'bg-rose-100 text-rose-700' : 'bg-blue-100 text-blue-700'}`}>
      {isLink ? 'LINK' : isPdf ? 'PDF' : 'DOCX'}
    </span>
  )
}

function Skeleton() {
  return (
    <div className="space-y-5" aria-busy="true" aria-label="Đang tải">
      {[28, 40, 24].map(height => <div key={height} className="animate-pulse rounded-xl bg-slate-200/70" style={{ height: `${height * 4}px` }} />)}
    </div>
  )
}

function InfoCard({ icon, title, children }: { icon: string; title: string; children: React.ReactNode }) {
  return (
    <div className={`${panel} flex items-start gap-4`}>
      <span aria-hidden className="flex size-11 shrink-0 items-center justify-center rounded-full bg-primary-soft text-xl text-primary">{icon}</span>
      <div>
        <p className="text-lg font-semibold">{title}</p>
        <div className="mt-1 text-base text-slate-600">{children}</div>
      </div>
    </div>
  )
}

/** SV05: nộp đề cương (PDF hoặc DOCX, DOCX được chuyển sang PDF) và xem các phiên bản đã nộp. */
export default function OutlineSubmissionPage() {
  const [view, setView] = useState<OutlineView | null>(null)
  const [loading, setLoading] = useState(true)
  const [file, setFile] = useState<File | null>(null)
  const [source, setSource] = useState<'file' | 'link'>('file')
  const [link, setLink] = useState('')

  const [busy, setBusy] = useState(false)
  const [dragging, setDragging] = useState(false)
  const input = useRef<HTMLInputElement>(null)

  const load = useCallback(async () => {
    setLoading(true)
    try { setView(await outlineService.mine()) }
    catch (e) { toast.error(getErrorMessage(e)) }
    finally { setLoading(false) }
  }, [])
  useEffect(() => { void load() }, [load])

  const pick = (selected: File | null) => {
    if (input.current) input.current.value = ''
    if (!selected) { setFile(null); return }
    const problem = validateFile(selected)
    if (problem) { toast.warning(problem); setFile(null); return }
    setFile(selected)
  }

  const onDrop = (event: DragEvent<HTMLDivElement>) => {
    event.preventDefault()
    setDragging(false)
    if (!busy) pick(event.dataTransfer.files?.[0] ?? null)
  }

  const submit = async () => {
    if (!view?.maDeTai || (source === 'file' && !file) || (source === 'link' && !link.trim())) return
    setBusy(true)
    try {
      setView(source === 'link' ? await outlineService.submitLink(view.maDeTai, link.trim())
        : await outlineService.submit(view.maDeTai, file!))
      setFile(null); setLink('')
      toast.success('Đã nộp đề cương. Người phụ trách sẽ nhận thông báo kiểm tra.')
    } catch (e) { toast.error(getErrorMessage(e)) }
    finally { setBusy(false) }
  }

  const open = async (version: OutlineVersion, original: boolean) => {
    try { await outlineService.open(version, original) } catch (e) { toast.error(getErrorMessage(e)) }
  }

  if (loading) return <Skeleton />
  if (!view) return (
    <InfoCard icon="!" title="Không tải được dữ liệu">
      <button className="font-medium text-primary underline" onClick={() => void load()}>Thử lại</button>
    </InfoCard>
  )
  if (view.tinhHuong === 'NoGroup') return (
    <InfoCard icon="👥" title="Bạn chưa có nhóm">
      <Link className="text-primary underline" to="/sinhvien/group-topic/my-group">Tạo hoặc tham gia nhóm</Link> để bắt đầu nghiên cứu.
    </InfoCard>
  )
  if (view.tinhHuong === 'NoTopic') return (
    <InfoCard icon="📄" title="Nhóm của bạn chưa có đề tài">
      <Link className="text-primary underline" to="/sinhvien/group-topic/topics">Chọn đề tài giảng viên đăng</Link> hoặc{' '}
      <Link className="text-primary underline" to="/sinhvien/group-topic/proposals">đề xuất đề tài mới</Link>.
    </InfoCard>
  )

  const returned = view.traVe
  const steps = buildOutlineSteps(view.trangThai ?? '', returned ? (returned.buoc === 'GVPBPhanBien' ? 'GVPB' : 'GVHD') : null)
  const deadline = view.hanNop ? deadlineInfo(view.hanNop) : null
  const resubmit = view.phienBans.length > 0

  return (
    <div className="space-y-5">
      <section className={panel}>
        <div className="flex flex-wrap items-start justify-between gap-3">
          <div className="min-w-0">
            <p className="text-sm font-medium uppercase tracking-wide text-slate-500">Đề tài của nhóm</p>
            <h2 className="mt-1 text-xl font-semibold leading-snug">{view.tenDeTai}</h2>
            {view.maDeTai && <Link className="mt-2 inline-block text-sm font-medium text-primary underline" to={`/topics/${view.maDeTai}`}>Xem tiến trình đề tài</Link>}
          </div>
          <TopicStatusBadge status={view.trangThai} size="lg" />
        </div>
        <Stepper steps={steps} />
      </section>

      {returned && (
        <section className="flex items-start gap-4 rounded-xl border border-amber-300 bg-amber-50 p-5" aria-label="Yêu cầu sửa đề cương">
          <span aria-hidden className="flex size-10 shrink-0 items-center justify-center rounded-full bg-amber-500 text-lg font-bold text-white">!</span>
          <div className="min-w-0">
            <p className="text-lg font-semibold text-amber-900">
              {returned.buoc === 'KhoaXacNhan' ? 'Khoa' : returned.buoc === 'GVPBPhanBien' ? 'Giảng viên phản biện' : 'Giảng viên hướng dẫn'} yêu cầu sửa đề cương
            </p>
            <blockquote className="mt-2 whitespace-pre-wrap border-l-4 border-amber-400 pl-3 text-base text-amber-950">
              {returned.nhanXet || 'Không có nhận xét kèm theo.'}
            </blockquote>
            <p className="mt-2 text-sm text-amber-800">{formatDate(returned.thoiGian)}</p>
          </div>
        </section>
      )}

      {view.coTheNop ? (
        <section className={panel} aria-label="Nộp đề cương">
          <div className="flex flex-wrap items-center justify-between gap-3">
            <h3 className="text-lg font-semibold">{resubmit ? 'Nộp lại đề cương' : 'Nộp đề cương'}</h3>
            {view.hanNop && deadline && (
              <span className={`rounded-full border px-3 py-1 text-sm font-medium ${deadline.tone}`}>
                {deadline.text} · hạn {formatDate(view.hanNop)}
              </span>
            )}
          </div>

          <div role="group" aria-label="Hình thức nộp" className="mt-4 flex flex-wrap gap-2">
            <button type="button" className={source === 'file' ? primary : secondary} disabled={busy}
              onClick={() => setSource('file')}>Tải PDF/DOCX</button>
            <button type="button" className={source === 'link' ? primary : secondary} disabled={busy}
              onClick={() => setSource('link')}>Liên kết Drive/Git</button>
          </div>
          {source === 'file' ? <div
            onDragOver={e => { e.preventDefault(); setDragging(true) }}
            onDragLeave={() => setDragging(false)}
            onDrop={onDrop}
            className={`mt-4 rounded-xl border-2 border-dashed p-6 text-center transition-colors ${dragging ? 'border-primary bg-primary-soft' : 'border-slate-300 bg-slate-50'}`}
          >
            {file ? (
              <div className="mx-auto flex max-w-md items-center gap-3 rounded-lg border border-slate-200 bg-white p-3 text-left shadow-sm">
                <FileBadge kind={file.name.toLowerCase().endsWith('.pdf') ? 'pdf' : 'docx'} />
                <div className="min-w-0 flex-1">
                  <p className="truncate font-medium">{file.name}</p>
                  <p className="text-sm text-slate-500">
                    {formatSize(file.size)}{file.name.toLowerCase().endsWith('.docx') && ' · sẽ được chuyển sang PDF khi nộp'}
                  </p>
                </div>
                <button type="button" className="rounded-md px-2 py-1 text-xl leading-none text-slate-500 hover:bg-slate-100 disabled:opacity-50"
                  aria-label="Bỏ file đã chọn" disabled={busy} onClick={() => pick(null)}>×</button>
              </div>
            ) : (
              <>
                <p aria-hidden className="text-3xl">⬆</p>
                <p className="mt-2 text-base font-medium">Kéo thả file vào đây hoặc</p>
                <button type="button" className={`${secondary} mt-3`} onClick={() => input.current?.click()}>Chọn file từ máy</button>
                <p className="mt-3 text-sm text-slate-500">PDF hoặc DOCX, tối đa 20 MB</p>
              </>
            )}
            <input ref={input} type="file" className="sr-only" tabIndex={-1} aria-label="Chọn file đề cương" accept=".pdf,.docx"
              onChange={e => pick(e.target.files?.[0] ?? null)} />
          </div> : <div className="mt-4 rounded-xl border border-slate-200 bg-slate-50 p-5">
            <label htmlFor="outline-link" className="font-medium">Đường dẫn Google Drive, GitHub, GitLab hoặc Bitbucket</label>
            <input id="outline-link" type="url" value={link} onChange={e => setLink(e.target.value)}
              placeholder="https://drive.google.com/..." maxLength={1000}
              className="mt-2 w-full rounded-lg border border-slate-300 bg-white p-3 focus:border-primary focus:outline-none focus:ring-2 focus:ring-primary/20" />
            <p className="mt-2 text-sm text-slate-600">Liên kết cần được cấp quyền xem cho GVHD/GVPB/Khoa. Hệ thống chỉ lưu URL và phiên bản, không sao chép nội dung ngoài.</p>
          </div>}

          <div className="mt-4 flex flex-wrap items-center justify-between gap-3">
            <p className="text-sm text-slate-500">
              {resubmit ? 'Bản mới sẽ trở thành phiên bản ' + (view.phienBans[0].phienBan + 1) + '; các bản cũ vẫn được lưu.' : 'Chỉ chủ nhiệm nộp đề cương, giảng viên hướng dẫn sẽ nhận thông báo.'}
            </p>
            <button className={`${primary} min-w-40`} disabled={busy || (source === 'file' ? !file : !link.trim())} onClick={() => void submit()}>
              {busy ? 'Đang nộp...' : resubmit ? 'Nộp lại' : 'Nộp đề cương'}
            </button>
          </div>
        </section>
      ) : view.lyDoKhongNop && (
        <div className="flex items-start gap-3 rounded-xl border border-slate-200 bg-slate-50 p-4 text-base text-slate-700">
          <span aria-hidden className="mt-0.5 flex size-6 shrink-0 items-center justify-center rounded-full bg-primary text-sm font-bold text-white">i</span>
          <p>{view.lyDoKhongNop}</p>
        </div>
      )}

      <section className={panel} aria-label="Các phiên bản đã nộp">
        <h3 className="text-lg font-semibold">Các phiên bản đã nộp</h3>
        {view.phienBans.length === 0 ? (
          <p className="mt-3 rounded-lg bg-slate-50 p-4 text-center text-base text-slate-500">Chưa có đề cương nào được nộp.</p>
        ) : (
          <ul className="mt-4 space-y-3">
            {view.phienBans.map((version, index) => (
              <li key={version.maTaiLieu} className={`flex flex-wrap items-center gap-3 rounded-xl border p-4 ${index === 0 ? 'border-primary/40 bg-primary-soft/40' : 'border-slate-200'}`}>
                <FileBadge kind={version.loaiGoc} />
                <div className="min-w-0 flex-1">
                  <p className="flex flex-wrap items-center gap-2 font-medium">
                    <span className="truncate">{version.tenFile}</span>
                    <span className="rounded-full bg-slate-200 px-2 py-0.5 text-sm">Phiên bản {version.phienBan}</span>
                    {index === 0 && <span className="rounded-full bg-primary px-2 py-0.5 text-sm text-white">Mới nhất</span>}
                    {version.nopMuon && <span className="rounded-full bg-amber-100 px-2 py-0.5 text-sm text-amber-800">Nộp muộn</span>}
                  </p>
                  <p className="mt-0.5 text-sm text-slate-500">{version.lienKet ? 'Liên kết Drive/Git (không lưu file)' : formatSize(version.kichThuoc)} · {version.nguoiNop} · {formatDate(version.ngayNop)}</p>
                </div>
                <div className="flex gap-2">
                  <button className={secondary} onClick={() => void open(version, false)}>{version.lienKet ? 'Mở liên kết' : 'Xem PDF'}</button>
                  {version.coBanGoc && <button className={secondary} onClick={() => void open(version, true)}>Tải bản gốc</button>}
                </div>
              </li>
            ))}
          </ul>
        )}
      </section>
    </div>
  )
}
