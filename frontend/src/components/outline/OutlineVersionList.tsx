import { outlineService, type OutlineVersion } from '../../services/outlineService'
import { getErrorMessage } from '../../utils/getErrorMessage'
import { toast } from '../../utils/toast'
import { formatDate, secondary } from '../../pages/groupResearch/shared'

export const formatFileSize = (bytes: number) => bytes >= 1024 * 1024
  ? `${(bytes / 1024 / 1024).toFixed(1)} MB`
  : `${Math.max(1, Math.round(bytes / 1024))} KB`

export function FileBadge({ kind }: { kind: string }) {
  const isPdf = kind.toLowerCase() === 'pdf'
  const isLink = kind.toLowerCase() === 'link'
  return (
    <span aria-hidden className={`flex size-11 shrink-0 items-center justify-center rounded-lg text-xs font-bold ${isLink ? 'bg-cyan-100 text-cyan-800' : isPdf ? 'bg-rose-100 text-rose-700' : 'bg-blue-100 text-blue-700'}`}>
      {isLink ? 'LINK' : isPdf ? 'PDF' : 'DOCX'}
    </span>
  )
}

/** Danh sách phiên bản đề cương (mới nhất trước) kèm nút xem PDF và tải bản gốc. Dùng cho giảng viên và Khoa. */
export default function OutlineVersionList({ versions, latestLabel }: { versions: OutlineVersion[]; latestLabel: string }) {
  const open = async (version: OutlineVersion, original: boolean) => {
    try { await outlineService.open(version, original) } catch (e) { toast.error(getErrorMessage(e)) }
  }
  return (
    <ul className="mt-3 space-y-3">
      {versions.map((version, index) => (
        <li key={version.maTaiLieu} className={`flex flex-wrap items-center gap-3 rounded-xl border p-3 ${index === 0 ? 'border-primary/40 bg-primary-soft/40' : 'border-slate-200'}`}>
          <FileBadge kind={version.loaiGoc} />
          <div className="min-w-0 flex-1">
            <p className="flex flex-wrap items-center gap-2 font-medium">
              <span className="truncate">{version.tenFile}</span>
              <span className="rounded-full bg-slate-200 px-2 py-0.5 text-sm">Phiên bản {version.phienBan}</span>
              {index === 0 && <span className="rounded-full bg-primary px-2 py-0.5 text-sm text-white">{latestLabel}</span>}
              {version.nopMuon && <span className="rounded-full bg-amber-100 px-2 py-0.5 text-sm text-amber-800">Nộp muộn</span>}
            </p>
            <p className="text-sm text-slate-500">{version.lienKet ? 'Liên kết Drive/Git (không lưu file)' : formatFileSize(version.kichThuoc)} · {version.nguoiNop} · {formatDate(version.ngayNop)}</p>
          </div>
          <div className="flex gap-2">
            <button className={secondary} onClick={() => void open(version, false)}>{version.lienKet ? 'Mở liên kết' : 'Xem PDF'}</button>
            {version.coBanGoc && <button className={secondary} onClick={() => void open(version, true)}>Tải bản gốc</button>}
          </div>
        </li>
      ))}
    </ul>
  )
}
