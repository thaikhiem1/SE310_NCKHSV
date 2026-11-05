import { useEffect } from 'react'
import { useAuditLogDetail } from '../../hooks/useAuditLogDetail'
import { formatDateTime } from '../../utils/formatDateTime'
import ActionBadge from './ActionBadge'
import JsonDiffView from './JsonDiffView'

type AuditLogDetailDrawerProps = {
  id: number | null
  onClose: () => void
}

function InfoItem({ label, children }: { label: string; children: React.ReactNode }) {
  return (
    <div>
      <dt className="text-sm font-semibold text-pending">{label}</dt>
      <dd className="mt-0.5 break-words text-base">{children}</dd>
    </div>
  )
}

const dash = '—'

export default function AuditLogDetailDrawer({ id, onClose }: AuditLogDetailDrawerProps) {
  const { data, loading, error } = useAuditLogDetail(id)
  const open = id !== null

  useEffect(() => {
    if (!open) return
    const handleKeyDown = (event: KeyboardEvent) => {
      if (event.key === 'Escape') onClose()
    }
    window.addEventListener('keydown', handleKeyDown)
    return () => window.removeEventListener('keydown', handleKeyDown)
  }, [open, onClose])

  if (!open) return null

  return (
    <div className="fixed inset-0 z-50 flex justify-end" role="dialog" aria-modal="true" aria-label="Chi tiết nhật ký">
      <div className="absolute inset-0 bg-black/40" onClick={onClose} aria-hidden="true" />

      <aside className="relative flex h-full w-full max-w-3xl flex-col bg-white shadow-xl">
        <header className="flex items-center justify-between gap-3 border-b border-gray-200 px-4 py-4 sm:px-6">
          <h3 className="text-xl font-bold">Chi tiết nhật ký NK-{id}</h3>
          <button
            type="button"
            onClick={onClose}
            className="rounded-lg p-2 text-pending hover:bg-page"
            aria-label="Đóng"
          >
            <svg className="size-5" fill="none" stroke="currentColor" strokeWidth="2" viewBox="0 0 24 24">
              <path strokeLinecap="round" d="M6 6l12 12M18 6L6 18" />
            </svg>
          </button>
        </header>

        <div className="flex-1 space-y-6 overflow-y-auto p-4 sm:p-6">
          {loading && <p className="text-pending">Đang tải...</p>}

          {error && (
            <p role="alert" className="rounded-lg bg-danger/10 px-4 py-3 text-base text-danger">
              {error}
            </p>
          )}

          {data && (
            <>
              <dl className="grid grid-cols-1 gap-4 sm:grid-cols-2">
                <InfoItem label="Mã nhật ký">{data.maNhatKy}</InfoItem>
                <InfoItem label="Thời gian">{formatDateTime(data.thoiGian)}</InfoItem>
                <InfoItem label="Mã người dùng">{data.maNguoiDung ?? dash}</InfoItem>
                <InfoItem label="Mã đề tài">{data.maDeTai ?? dash}</InfoItem>
                <InfoItem label="Hành động">
                  <ActionBadge action={data.hanhDong} />
                </InfoItem>
                <InfoItem label="Loại thực thể">{data.loaiThucThe}</InfoItem>
                <InfoItem label="Mã thực thể">{data.maThucThe ?? dash}</InfoItem>
                <InfoItem label="Địa chỉ IP">{data.diaChiIP ?? dash}</InfoItem>
                <div className="sm:col-span-2">
                  <InfoItem label="Lý do">{data.lyDo ?? dash}</InfoItem>
                </div>
              </dl>

              <JsonDiffView oldValue={data.giaTriCu} newValue={data.giaTriMoi} />
            </>
          )}
        </div>
      </aside>
    </div>
  )
}
