import { useEffect, useMemo, useState } from 'react'
import { errorMessage } from '../../pages/registrations/uiHelpers'
import { configChangeService } from '../../services/configChangeService'
import type { ConfigChangeDetail } from '../../types/configChangeRequest'
import { diffWizard, fmtDate } from '../../utils/wizardDiff'
import ChangeDiffTable from './ChangeDiffTable'
import ChangeStatusBadge from './ChangeStatusBadge'

type ConfigChangeDetailDrawerProps = {
  id: number | null
  /** true: giao diện Khoa (có nút duyệt/từ chối); false: giao diện Admin chỉ xem. */
  canDecide: boolean
  onClose: () => void
  /** Gọi sau khi Khoa duyệt/từ chối để danh sách cập nhật theo. */
  onDecided: () => void
}

type Loaded = { id: number; detail: ConfigChangeDetail | null; error: string | null }
type Pending = 'approve' | 'reject' | null

function InfoItem({ label, children }: { label: string; children: React.ReactNode }) {
  return (
    <div>
      <dt className="text-sm font-semibold text-pending">{label}</dt>
      <dd className="mt-0.5 break-words text-base">{children}</dd>
    </div>
  )
}

export default function ConfigChangeDetailDrawer({ id, canDecide, onClose, onDecided }: ConfigChangeDetailDrawerProps) {
  const [loaded, setLoaded] = useState<Loaded | null>(null)
  const [note, setNote] = useState('')
  const [confirming, setConfirming] = useState<Pending>(null)
  const [submitting, setSubmitting] = useState(false)
  const [error, setError] = useState<string | null>(null)
  const open = id !== null

  useEffect(() => {
    if (id === null) return
    let cancelled = false
    configChangeService.get(id)
      .then(detail => { if (!cancelled) setLoaded({ id, detail, error: null }) })
      .catch((e: unknown) => { if (!cancelled) setLoaded({ id, detail: null, error: errorMessage(e) }) })
    return () => { cancelled = true }
  }, [id])

  useEffect(() => {
    if (!open) return
    const handleKeyDown = (event: KeyboardEvent) => {
      if (event.key === 'Escape') onClose()
    }
    window.addEventListener('keydown', handleKeyDown)
    return () => window.removeEventListener('keydown', handleKeyDown)
  }, [open, onClose])

  const current = loaded?.id === id ? loaded : null
  const request = current?.detail ?? null
  // Bảng so sánh tính từ hai cấu hình đầy đủ server trả về (cùng bộ so sánh với màn Admin).
  const changes = useMemo(
    () => (request ? diffWizard(request.cauHinhTruoc, request.cauHinhDeXuat) : []),
    [request],
  )

  if (!open) return null

  const isPending = request?.trangThai === 'ChoDuyet'

  const startDecision = (kind: 'approve' | 'reject') => {
    if (kind === 'reject' && !note.trim()) {
      setError('Vui lòng nhập lý do từ chối để Admin biết cần điều chỉnh gì.')
      return
    }
    setError(null)
    setConfirming(kind)
  }

  const submitDecision = async () => {
    if (!request || !confirming) return
    setSubmitting(true)
    setError(null)
    try {
      const updated = confirming === 'approve'
        ? await configChangeService.approve(request.maYeuCau, note.trim())
        : await configChangeService.reject(request.maYeuCau, note.trim())
      setLoaded({ id: request.maYeuCau, detail: updated, error: null })
      setConfirming(null)
      setNote('')
      onDecided()
    } catch (e) {
      setError(errorMessage(e))
      setConfirming(null)
    } finally {
      setSubmitting(false)
    }
  }

  return (
    <div className="fixed inset-0 z-50 flex justify-end" role="dialog" aria-modal="true" aria-label="Chi tiết yêu cầu sửa cấu hình">
      <div className="absolute inset-0 bg-black/40" onClick={onClose} aria-hidden="true" />

      <aside className="relative flex h-full w-full max-w-4xl flex-col bg-white shadow-xl">
        <header className="flex items-center justify-between gap-3 border-b border-gray-200 px-4 py-4 sm:px-6">
          <h3 className="text-xl font-bold">Yêu cầu sửa cấu hình YC-{id}</h3>
          <button type="button" onClick={onClose} className="rounded-lg p-2 text-pending hover:bg-page" aria-label="Đóng">
            <svg className="size-5" fill="none" stroke="currentColor" strokeWidth="2" viewBox="0 0 24 24">
              <path strokeLinecap="round" d="M6 6l12 12M18 6L6 18" />
            </svg>
          </button>
        </header>

        <div className="flex-1 space-y-6 overflow-y-auto p-4 sm:p-6">
          {!current && <p className="text-pending">Đang tải...</p>}
          {current?.error && (
            <p role="alert" className="rounded-lg bg-danger/10 px-4 py-3 text-base text-danger">{current.error}</p>
          )}

          {request && (
            <>
              <dl className="grid grid-cols-1 gap-4 sm:grid-cols-2">
                <InfoItem label="Đợt">{request.tenDot} (mã đợt {request.maDot})</InfoItem>
                <InfoItem label="Trạng thái"><ChangeStatusBadge status={request.trangThai} /></InfoItem>
                <InfoItem label="Người gửi">{request.tenNguoiGui}</InfoItem>
                <InfoItem label="Ngày gửi">{fmtDate(request.ngayGui)}</InfoItem>
                <div className="sm:col-span-2">
                  <InfoItem label="Lý do chỉnh sửa">{request.lyDo}</InfoItem>
                </div>
              </dl>

              {request.tacDong.length > 0 && (
                <section className="rounded-xl border border-warning/40 bg-warning/10 p-4">
                  <h4 className="text-base font-semibold">Tác động cần lưu ý</h4>
                  <ul className="mt-2 list-disc space-y-1 pl-5 text-base">
                    {request.tacDong.map(item => <li key={item}>{item}</li>)}
                  </ul>
                </section>
              )}

              <section>
                <h4 className="mb-2 text-base font-semibold">
                  Nội dung thay đổi ({changes.length}) ·{' '}
                  {request.phienBanCoSo === 0 ? 'từ cấu hình gốc' : `từ phiên bản v${request.phienBanCoSo}`}
                </h4>
                <ChangeDiffTable
                  items={changes}
                  beforeLabel={request.trangThai === 'DaDuyet' ? 'Trước khi sửa' : 'Hiện tại'}
                />
              </section>

              {!isPending && (
                <section
                  className={`rounded-xl border p-4 ${request.trangThai === 'DaDuyet' ? 'border-success/40 bg-success/10' : 'border-danger/40 bg-danger/5'}`}
                >
                  <h4 className="text-base font-semibold">
                    {request.trangThai === 'DaDuyet'
                      ? `Đã duyệt · cấu hình mới lưu thành phiên bản v${request.phienBanCoSo + 1}`
                      : 'Đã từ chối · cấu hình giữ nguyên'}
                  </h4>
                  <p className="mt-1 text-base">
                    {request.tenNguoiDuyet} · {fmtDate(request.ngayDuyet)}
                  </p>
                  {request.ghiChuDuyet && <p className="mt-2 text-base">“{request.ghiChuDuyet}”</p>}
                </section>
              )}

              {isPending && !canDecide && (
                <p className="rounded-xl border border-gray-200 bg-page p-4 text-base">
                  Yêu cầu đang chờ Khoa xét duyệt. Cấu hình đợt chưa thay đổi cho tới khi Khoa duyệt.
                </p>
              )}

              {isPending && canDecide && (
                <section className="space-y-3 rounded-xl border border-gray-200 p-4">
                  <label className="block">
                    <span className="mb-1 block text-sm font-semibold text-pending">
                      Ghi chú / lý do (bắt buộc khi từ chối)
                    </span>
                    <textarea
                      value={note}
                      onChange={e => setNote(e.target.value)}
                      rows={3}
                      maxLength={2000}
                      disabled={confirming !== null || submitting}
                      className="w-full rounded-lg border border-gray-200 bg-page px-3 py-2.5 text-base focus:border-primary focus:outline-none focus:ring-2 focus:ring-primary/20 disabled:opacity-60"
                    />
                  </label>

                  {error && (
                    <p role="alert" className="rounded-lg bg-danger/10 px-4 py-3 text-base text-danger">{error}</p>
                  )}

                  {confirming === null ? (
                    <div className="flex flex-wrap gap-2">
                      <button
                        type="button"
                        onClick={() => startDecision('approve')}
                        className="rounded-lg bg-primary px-5 py-2.5 text-base font-semibold text-white transition-colors hover:bg-primary-dark"
                      >
                        Xác nhận duyệt
                      </button>
                      <button
                        type="button"
                        onClick={() => startDecision('reject')}
                        className="rounded-lg border border-danger px-5 py-2.5 text-base font-semibold text-danger transition-colors hover:bg-danger/10"
                      >
                        Từ chối
                      </button>
                    </div>
                  ) : (
                    <div className="space-y-3 rounded-lg bg-page p-4">
                      <p className="text-base">
                        {confirming === 'approve'
                          ? `Duyệt YC-${request.maYeuCau}? ${changes.length} thay đổi sẽ có hiệu lực ngay cho “${request.tenDot}” và được lưu thành phiên bản v${request.phienBanCoSo + 1}.`
                          : `Từ chối YC-${request.maYeuCau}? Cấu hình đợt giữ nguyên và Admin sẽ nhận lý do bạn vừa nhập.`}
                      </p>
                      <div className="flex flex-wrap gap-2">
                        <button
                          type="button"
                          disabled={submitting}
                          onClick={() => void submitDecision()}
                          className={`rounded-lg px-5 py-2.5 text-base font-semibold text-white transition-colors disabled:opacity-60 ${
                            confirming === 'approve' ? 'bg-primary hover:bg-primary-dark' : 'bg-danger hover:opacity-90'
                          }`}
                        >
                          {submitting ? 'Đang xử lý...' : confirming === 'approve' ? 'Xác nhận duyệt' : 'Xác nhận từ chối'}
                        </button>
                        <button
                          type="button"
                          disabled={submitting}
                          onClick={() => setConfirming(null)}
                          className="rounded-lg border border-gray-200 bg-white px-5 py-2.5 text-base font-semibold hover:bg-page"
                        >
                          Quay lại
                        </button>
                      </div>
                    </div>
                  )}
                </section>
              )}
            </>
          )}
        </div>
      </aside>
    </div>
  )
}
