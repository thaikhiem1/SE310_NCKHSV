import { FileBadge, formatFileSize } from '../outline/OutlineVersionList'
import { formatDate, secondary } from '../../pages/groupResearch/shared'
import { midtermService, type MidtermVersion } from '../../services/midtermService'
import { getErrorMessage } from '../../utils/getErrorMessage'
import { toast } from '../../utils/toast'

const RESULT: Record<'Duyet' | 'YeuCauSua', { label: string; box: string; chip: string }> = {
  Duyet: { label: 'GVHD đã duyệt', box: 'border-emerald-200 bg-emerald-50', chip: 'bg-emerald-600 text-white' },
  YeuCauSua: { label: 'GVHD yêu cầu sửa', box: 'border-rose-200 bg-rose-50', chip: 'bg-rose-600 text-white' },
}

/** Danh sách các lần nộp báo cáo giữa kỳ (mới nhất trước): báo cáo, source code, liên kết và nhận xét của GVHD. */
export default function MidtermVersionList({ versions }: { versions: MidtermVersion[] }) {
  const open = async (version: MidtermVersion, kind: 'bao-cao' | 'ban-goc' | 'source') => {
    try { await midtermService.open(version, kind) } catch (e) { toast.error(getErrorMessage(e)) }
  }
  return (
    <ul className="space-y-4">
      {versions.map((version, index) => (
        <li key={version.maTaiLieu} className={`rounded-2xl border p-4 ${index === 0 ? 'border-primary/40 bg-primary-soft/30' : 'border-slate-300 bg-white'}`}>
          <p className="flex flex-wrap items-center gap-2 font-semibold">
            Lần nộp {version.phienBan}
            {index === 0 && <span className="rounded-full bg-primary px-2 py-0.5 text-sm text-white">Mới nhất</span>}
            {version.nopMuon && <span className="rounded-full bg-amber-100 px-2 py-0.5 text-sm text-amber-800">Nộp muộn</span>}
            <span className="ml-auto text-sm font-normal text-slate-500">{version.nguoiNop} · {formatDate(version.ngayNop)}</span>
          </p>

          <div className="mt-3 space-y-2">
            <div className="flex flex-wrap items-center gap-3 rounded-xl border border-slate-200 bg-white p-3">
              <FileBadge kind={version.baoCao.loaiGoc} />
              <div className="min-w-0 flex-1">
                <p className="truncate font-medium">{version.baoCao.tenFile}</p>
                <p className="text-sm text-slate-500">Báo cáo · {formatFileSize(version.baoCao.kichThuoc)}</p>
              </div>
              <div className="flex gap-2">
                <button className={secondary} onClick={() => void open(version, 'bao-cao')}>Xem PDF</button>
                {version.baoCao.coBanGoc && <button className={secondary} onClick={() => void open(version, 'ban-goc')}>Tải bản gốc</button>}
              </div>
            </div>

            {version.sourceCode && (
              <div className="flex flex-wrap items-center gap-3 rounded-xl border border-slate-200 bg-white p-3">
                <span aria-hidden className="flex size-11 shrink-0 items-center justify-center rounded-lg bg-violet-100 text-xs font-bold text-violet-700">ZIP</span>
                <div className="min-w-0 flex-1">
                  <p className="truncate font-medium">{version.sourceCode.tenFile}</p>
                  <p className="text-sm text-slate-500">Source code · {formatFileSize(version.sourceCode.kichThuoc)}</p>
                </div>
                <button className={secondary} onClick={() => void open(version, 'source')}>Tải source code</button>
              </div>
            )}

            {version.lienKet.map(link => (
              <div key={link.url} className="flex flex-wrap items-center gap-3 rounded-xl border border-slate-200 bg-white p-3">
                <span aria-hidden className="flex size-11 shrink-0 items-center justify-center rounded-lg bg-sky-100 text-xs font-bold text-sky-700">LINK</span>
                <div className="min-w-0 flex-1">
                  {link.nhan && <p className="truncate font-medium">{link.nhan}</p>}
                  <p className="truncate text-sm text-slate-500">{link.url}</p>
                </div>
                <a className={`${secondary} inline-block`} href={link.url} target="_blank" rel="noopener noreferrer nofollow">Mở liên kết</a>
              </div>
            ))}
          </div>

          {version.duyetGVHD ? (
            <div className={`mt-3 rounded-xl border p-3 ${RESULT[version.duyetGVHD.ketQua].box}`}>
              <p className="flex flex-wrap items-center gap-2">
                <span className={`rounded-full px-2.5 py-0.5 text-sm font-semibold ${RESULT[version.duyetGVHD.ketQua].chip}`}>{RESULT[version.duyetGVHD.ketQua].label}</span>
                <span className="text-sm text-slate-600">{version.duyetGVHD.nguoiDuyet} · {formatDate(version.duyetGVHD.thoiGian)}</span>
              </p>
              {version.duyetGVHD.nhanXet && <p className="mt-2 whitespace-pre-wrap text-base text-slate-900">{version.duyetGVHD.nhanXet}</p>}
            </div>
          ) : <p className="mt-3 text-sm text-slate-500">Chưa có nhận xét của GVHD.</p>}
        </li>
      ))}
    </ul>
  )
}
