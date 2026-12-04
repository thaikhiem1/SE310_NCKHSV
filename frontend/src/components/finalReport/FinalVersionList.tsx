import { useState } from 'react'
import { FileBadge, formatFileSize } from '../outline/OutlineVersionList'
import DocumentComments from './DocumentComments'
import { formatDate, secondary } from '../../pages/groupResearch/shared'
import { finalReportService, type FinalVersion } from '../../services/finalReportService'
import { getErrorMessage } from '../../utils/getErrorMessage'
import { toast } from '../../utils/toast'

const RESULT: Record<'Duyet' | 'YeuCauSua', { label: string; box: string; chip: string }> = {
  Duyet: { label: 'GVHD đã duyệt', box: 'border-emerald-200 bg-emerald-50', chip: 'bg-emerald-600 text-white' },
  YeuCauSua: { label: 'GVHD yêu cầu nộp lại', box: 'border-rose-200 bg-rose-50', chip: 'bg-rose-600 text-white' },
}

/**
 * Các lần nộp báo cáo cuối kỳ (mới nhất trước): báo cáo, source code (file hoặc liên kết), nhận xét của GVHD và bình luận trên file.
 * `withComments = false` ẩn khung bình luận.
 */
export default function FinalVersionList({ versions, withComments = true }: { versions: FinalVersion[]; withComments?: boolean }) {
  const [openComments, setOpenComments] = useState<number | null>(null)
  const run = async (action: () => Promise<void>) => {
    try { await action() } catch (e) { toast.error(getErrorMessage(e)) }
  }
  return (
    <ul className="space-y-4">
      {versions.map((v, index) => (
        <li key={v.maBaoCao} className={`rounded-2xl border p-4 ${index === 0 ? 'border-primary/40 bg-primary-soft/30' : 'border-slate-300 bg-white'}`}>
          <p className="flex flex-wrap items-center gap-2 font-semibold">
            Lần nộp {v.phienBan}
            {index === 0 && <span className="rounded-full bg-primary px-2 py-0.5 text-sm text-white">Mới nhất</span>}
            {v.nopMuon && <span className="rounded-full bg-amber-100 px-2 py-0.5 text-sm text-amber-800">Nộp muộn</span>}
            <span className="ml-auto text-sm font-normal text-slate-500">{v.nguoiNop} · {formatDate(v.ngayNop)}</span>
          </p>

          <div className="mt-3 space-y-2">
            <div className="flex flex-wrap items-center gap-3 rounded-xl border border-slate-200 bg-white p-3">
              <FileBadge kind="pdf" />
              <div className="min-w-0 flex-1">
                <p className="truncate font-medium">{v.baoCao.tenFile}</p>
                <p className="text-sm text-slate-500">Báo cáo · {formatFileSize(v.baoCao.kichThuoc)}</p>
              </div>
              <div className="flex gap-2">
                <button className={secondary} onClick={() => void run(() => finalReportService.openReport(v, 'bao-cao'))}>Xem PDF</button>
                {v.coBanGoc && <button className={secondary} onClick={() => void run(() => finalReportService.openReport(v, 'ban-goc'))}>Tải bản gốc</button>}
              </div>
            </div>

            {v.sourceZip && (
              <div className="flex flex-wrap items-center gap-3 rounded-xl border border-slate-200 bg-white p-3">
                <span aria-hidden className="flex size-11 shrink-0 items-center justify-center rounded-lg bg-violet-100 text-xs font-bold text-violet-700">ZIP</span>
                <div className="min-w-0 flex-1">
                  <p className="truncate font-medium">{v.sourceZip.tenFile}</p>
                  <p className="text-sm text-slate-500">Source code · {formatFileSize(v.sourceZip.kichThuoc)}</p>
                </div>
                <button className={secondary} onClick={() => void run(() => finalReportService.openSourceZip(v))}>Tải source code</button>
              </div>
            )}

            {v.lienKet.map(link => (
              <div key={link.url} className="flex flex-wrap items-center gap-3 rounded-xl border border-slate-200 bg-white p-3">
                <FileBadge kind="link" />
                <div className="min-w-0 flex-1">
                  <p className="truncate font-medium">{link.nhan ?? 'Source code'}</p>
                  <p className="truncate text-sm text-slate-500">{link.url}</p>
                </div>
                <a className={`${secondary} inline-block`} href={link.url} target="_blank" rel="noopener noreferrer nofollow">Mở liên kết</a>
              </div>
            ))}
            {v.moTaLienKet && <p className="rounded-lg bg-slate-50 px-3 py-2 text-sm text-slate-700">Phiên bản liên kết: {v.moTaLienKet}</p>}
          </div>

          {v.duyetGVHD ? (
            <div className={`mt-3 rounded-xl border p-3 ${RESULT[v.duyetGVHD.ketQua].box}`}>
              <p className="flex flex-wrap items-center gap-2">
                <span className={`rounded-full px-2.5 py-0.5 text-sm font-semibold ${RESULT[v.duyetGVHD.ketQua].chip}`}>{RESULT[v.duyetGVHD.ketQua].label}</span>
                <span className="text-sm text-slate-600">{v.duyetGVHD.nguoiDuyet} · {formatDate(v.duyetGVHD.thoiGian)}</span>
              </p>
              {v.duyetGVHD.nhanXet && <p className="mt-2 whitespace-pre-wrap text-base text-slate-900">{v.duyetGVHD.nhanXet}</p>}
            </div>
          ) : <p className="mt-3 text-sm text-slate-500">Chưa có nhận xét của GVHD.</p>}

          {withComments && (
            <div className="mt-3 border-t border-slate-200 pt-3">
              <button type="button" className="text-base font-semibold text-primary hover:underline" aria-expanded={openComments === v.maBaoCao}
                onClick={() => setOpenComments(current => (current === v.maBaoCao ? null : v.maBaoCao))}>
                {openComments === v.maBaoCao ? 'Ẩn bình luận' : 'Bình luận trên báo cáo và source code'}
              </button>
              {openComments === v.maBaoCao && (
                <div className="mt-3 space-y-4">
                  <DocumentComments documentId={v.maBaoCao} title="Bình luận trên báo cáo" />
                  {v.maSourceCode && <DocumentComments documentId={v.maSourceCode} title="Bình luận trên source code" />}
                </div>
              )}
            </div>
          )}
        </li>
      ))}
    </ul>
  )
}
