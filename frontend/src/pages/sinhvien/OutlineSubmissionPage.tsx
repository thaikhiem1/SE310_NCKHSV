import { useCallback, useEffect, useRef, useState } from 'react'
import { Link } from 'react-router-dom'
import TopicStatusBadge from '../../components/topics/TopicStatusBadge'
import { OUTLINE_MAX_BYTES, outlineService, type OutlineVersion, type OutlineView } from '../../services/outlineService'
import { getErrorMessage } from '../../utils/getErrorMessage'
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

/** SV05: nộp đề cương (PDF hoặc DOCX, DOCX được chuyển sang PDF) và xem các phiên bản đã nộp. */
export default function OutlineSubmissionPage() {
  const [view, setView] = useState<OutlineView | null>(null)
  const [loading, setLoading] = useState(true)
  const [error, setError] = useState('')
  const [notice, setNotice] = useState('')
  const [file, setFile] = useState<File | null>(null)
  const [busy, setBusy] = useState(false)
  const input = useRef<HTMLInputElement>(null)

  const load = useCallback(async () => {
    setLoading(true)
    try { setView(await outlineService.mine()); setError('') }
    catch (e) { setError(getErrorMessage(e)) }
    finally { setLoading(false) }
  }, [])
  useEffect(() => { void load() }, [load])

  const pick = (selected: File | null) => {
    setNotice('')
    if (!selected) { setFile(null); return }
    const problem = validateFile(selected)
    if (problem) { setError(problem); setFile(null); if (input.current) input.current.value = ''; return }
    setError('')
    setFile(selected)
  }

  const submit = async () => {
    if (!view?.maDeTai || !file) return
    setBusy(true); setError(''); setNotice('')
    try {
      setView(await outlineService.submit(view.maDeTai, file))
      setFile(null)
      if (input.current) input.current.value = ''
      setNotice('Đã nộp đề cương. Giảng viên hướng dẫn sẽ kiểm tra.')
    } catch (e) { setError(getErrorMessage(e)) }
    finally { setBusy(false) }
  }

  const open = async (version: OutlineVersion, original: boolean) => {
    try { await outlineService.open(version, original) } catch (e) { setError(getErrorMessage(e)) }
  }

  if (loading) return <p className="text-base text-slate-600">Đang tải...</p>
  if (!view) return <div className="rounded-lg border border-rose-200 bg-rose-50 p-4 text-rose-700">{error || 'Không tải được dữ liệu.'}</div>

  if (view.tinhHuong === 'NoGroup') return (
    <div className={panel}>Bạn chưa có nhóm. <Link className="text-primary underline" to="/sinhvien/group-topic/my-group">Tạo hoặc tham gia nhóm</Link> để bắt đầu.</div>
  )
  if (view.tinhHuong === 'NoTopic') return (
    <div className={panel}>Nhóm của bạn chưa có đề tài. <Link className="text-primary underline" to="/sinhvien/group-topic/topics">Chọn đề tài</Link> hoặc <Link className="text-primary underline" to="/sinhvien/group-topic/proposals">đề xuất đề tài mới</Link>.</div>
  )

  const returned = view.traVe
  return (
    <div className="space-y-5">
      <div className={panel}>
        <div className="flex flex-wrap items-center justify-between gap-3">
          <div>
            <p className="text-sm text-slate-500">Đề tài</p>
            <p className="text-lg font-semibold">{view.tenDeTai}</p>
          </div>
          <TopicStatusBadge status={view.trangThai} size="lg" />
        </div>
        {view.maDeTai && <Link className="mt-3 inline-block text-primary underline" to={`/topics/${view.maDeTai}`}>Xem tiến trình đề tài</Link>}
      </div>

      {error && <div role="alert" className="rounded-lg border border-rose-200 bg-rose-50 p-4 text-rose-700">{error}</div>}
      {notice && <div role="status" className="rounded-lg border border-emerald-200 bg-emerald-50 p-4 text-emerald-800">{notice}</div>}

      {returned && (
        <div className="rounded-xl border border-amber-300 bg-amber-50 p-5">
          <p className="font-semibold text-amber-900">
            {returned.buoc === 'GVPBPhanBien' ? 'Giảng viên phản biện' : 'Giảng viên hướng dẫn'} yêu cầu sửa đề cương
          </p>
          <p className="mt-2 whitespace-pre-wrap text-base text-amber-900">{returned.nhanXet || 'Không có nhận xét kèm theo.'}</p>
          <p className="mt-2 text-sm text-amber-800">{formatDate(returned.thoiGian)}</p>
        </div>
      )}

      {view.coTheNop ? (
        <div className={panel}>
          <h3 className="text-lg font-semibold">{view.phienBans.length === 0 ? 'Nộp đề cương' : 'Nộp lại đề cương'}</h3>
          {view.hanNop && <p className="mt-1 text-base text-slate-600">Hạn nộp: {formatDate(view.hanNop)}</p>}
          <p className="mt-1 text-sm text-slate-500">Nhận file PDF hoặc DOCX, tối đa 20 MB. File DOCX được chuyển sang PDF khi nộp.</p>
          <div className="mt-4 flex flex-wrap items-center gap-3">
            <input ref={input} type="file" aria-label="Chọn file đề cương" accept=".pdf,.docx"
              onChange={e => pick(e.target.files?.[0] ?? null)} className="block text-base" />
            <button className={primary} disabled={!file || busy} onClick={() => void submit()}>
              {busy ? 'Đang nộp...' : 'Nộp đề cương'}
            </button>
            {file && <button className={secondary} disabled={busy} onClick={() => pick(null)}>Bỏ file</button>}
          </div>
          {file && <p className="mt-2 text-sm text-slate-600">{file.name} ({formatSize(file.size)})</p>}
        </div>
      ) : view.lyDoKhongNop && (
        <div className={panel}>{view.lyDoKhongNop}</div>
      )}

      <div className={panel}>
        <h3 className="text-lg font-semibold">Các phiên bản đã nộp</h3>
        {view.phienBans.length === 0 ? <p className="mt-2 text-base text-slate-600">Chưa có đề cương nào được nộp.</p> : (
          <ul className="mt-3 divide-y divide-slate-100">
            {view.phienBans.map(version => (
              <li key={version.maTaiLieu} className="flex flex-wrap items-center justify-between gap-3 py-3">
                <div>
                  <p className="font-medium">Phiên bản {version.phienBan}: {version.tenFile}
                    {version.nopMuon && <span className="ml-2 rounded-full bg-amber-100 px-2 py-0.5 text-sm text-amber-800">Nộp muộn</span>}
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
    </div>
  )
}
