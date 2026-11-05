import { useMemo, useState } from 'react'
import { Link } from 'react-router-dom'
import { errorMessage } from '../../pages/registrations/uiHelpers'
import { configChangeService } from '../../services/configChangeService'
import type { ConfigChangeListItem } from '../../types/configChangeRequest'
import type { RegistrationWizard } from '../../types/registrations'
import { diffWizard } from '../../utils/wizardDiff'
import { preCheck } from '../../utils/wizardPreCheck'
import ChangeDiffTable from './ChangeDiffTable'
import WizardChangeEditor from './WizardChangeEditor'

export type ConfigChangePeriod = {
  maDot: number
  ngayBatDau: string
  ngayKetThuc: string
  /** Cấu hình đang áp dụng của đợt (đã khóa). */
  wizard: RegistrationWizard
}

type ConfigChangeFormProps = {
  period: ConfigChangePeriod
  /** Yêu cầu đang chờ duyệt của đợt này (nếu có) — chặn gửi thêm. */
  pendingRequest: ConfigChangeListItem | null
  onSubmitted: (maYeuCau: number) => void
}

const MIN_REASON = 10

export default function ConfigChangeForm({ period, pendingRequest, onSubmitted }: ConfigChangeFormProps) {
  const [now] = useState(() => Date.now())
  const [draft, setDraft] = useState<RegistrationWizard>(() => JSON.parse(JSON.stringify(period.wizard)) as RegistrationWizard)
  const [reason, setReason] = useState('')
  const [submitting, setSubmitting] = useState(false)
  const [error, setError] = useState<string | null>(null)
  const [showDiff, setShowDiff] = useState(false)

  const changes = useMemo(() => diffWizard(period.wizard, draft), [period.wizard, draft])
  const problems = useMemo(
    () => (changes.length > 0 ? preCheck(draft, period.ngayBatDau, period.ngayKetThuc) : []),
    [changes.length, draft, period.ngayBatDau, period.ngayKetThuc],
  )

  const reasonOk = reason.trim().length >= MIN_REASON
  const canSubmit = !pendingRequest && changes.length > 0 && problems.length === 0 && reasonOk && !submitting

  const submit = async () => {
    setSubmitting(true)
    setError(null)
    try {
      const created = await configChangeService.create({ maDot: period.maDot, lyDo: reason.trim(), duLieuMoi: draft })
      onSubmitted(created.maYeuCau)
    } catch (e) {
      setError(errorMessage(e))
      setSubmitting(false)
    }
  }

  return (
    <div className="grid items-start gap-5 xl:grid-cols-[minmax(0,1fr)_380px]">
      <div className="min-w-0 space-y-4">
        {pendingRequest && (
          <p role="alert" className="rounded-xl border border-warning/50 bg-warning/10 p-4 text-base">
            Đợt này đang có yêu cầu <Link className="font-semibold text-primary underline" to={`/admin/config-requests?id=${pendingRequest.maYeuCau}`}>YC-{pendingRequest.maYeuCau}</Link> chờ Khoa duyệt.
            Bạn vẫn có thể soạn thử, nhưng chỉ gửi được yêu cầu mới sau khi yêu cầu đó được xử lý.
          </p>
        )}
        <WizardChangeEditor base={period.wizard} value={draft} onChange={setDraft} now={now} />
      </div>

      <aside className="space-y-4 rounded-2xl border border-gray-200 bg-white p-4 shadow-sm sm:p-5 xl:sticky xl:top-4">
        <div className="flex items-center justify-between gap-2">
          <h3 className="text-lg font-bold">Tóm tắt thay đổi</h3>
          <span className={`rounded-full px-3 py-1 text-sm font-bold ${changes.length ? 'bg-warning/30' : 'bg-page text-pending'}`}>
            {changes.length} trường
          </span>
        </div>

        {changes.length === 0 ? (
          <p className="text-base text-pending">Chưa có thay đổi. Sửa các trường ở bên trái, phần thay đổi sẽ hiện tại đây.</p>
        ) : (
          <>
            <ul className="max-h-64 space-y-2 overflow-y-auto pr-1 text-base">
              {changes.map(item => (
                <li key={item.truong} className="rounded-lg bg-page p-2.5">
                  <span className="block font-semibold">{item.nhan}</span>
                  <span className="text-danger line-through">{item.giaTriHienTai}</span>
                  <span className="mx-1.5 text-pending">→</span>
                  <span className="font-semibold text-success">{item.giaTriDeXuat}</span>
                </li>
              ))}
            </ul>
            <button type="button" onClick={() => setShowDiff(true)} className="text-base font-semibold text-primary underline">
              Xem bảng so sánh đầy đủ
            </button>
          </>
        )}

        {problems.length > 0 && (
          <div role="alert" className="rounded-xl border border-danger/40 bg-danger/5 p-3">
            <h4 className="text-base font-semibold text-danger">Cần sửa trước khi gửi</h4>
            <ul className="mt-1 list-disc space-y-1 pl-5 text-base text-danger">
              {problems.map(problem => <li key={problem}>{problem}</li>)}
            </ul>
          </div>
        )}

        <label className="block">
          <span className="mb-1 block text-sm font-semibold text-pending">Lý do chỉnh sửa * (tối thiểu {MIN_REASON} ký tự)</span>
          <textarea
            rows={4} maxLength={2000} value={reason} onChange={e => setReason(e.target.value)}
            placeholder="VD: Nhiều nhóm đề xuất đề tài lớn cần thêm 1 thành viên."
            className="w-full rounded-lg border border-gray-200 bg-page px-3 py-2.5 text-base focus:border-primary focus:outline-none focus:ring-2 focus:ring-primary/20"
          />
          <span className="mt-1 block text-right text-sm text-pending">{reason.length}/2000</span>
        </label>

        {error && <p role="alert" className="rounded-lg bg-danger/10 px-4 py-3 text-base text-danger">{error}</p>}

        <div className="flex flex-wrap gap-2">
          <button
            type="button" disabled={!canSubmit} onClick={() => void submit()}
            className="rounded-lg bg-primary px-5 py-2.5 text-base font-semibold text-white transition-colors hover:bg-primary-dark disabled:cursor-not-allowed disabled:opacity-40"
          >
            {submitting ? 'Đang gửi...' : 'Gửi yêu cầu'}
          </button>
          <button
            type="button" disabled={changes.length === 0 || submitting}
            onClick={() => { setDraft(JSON.parse(JSON.stringify(period.wizard)) as RegistrationWizard); setError(null) }}
            className="rounded-lg border border-gray-200 bg-white px-5 py-2.5 text-base font-semibold transition-colors hover:bg-page disabled:opacity-40"
          >
            Hủy mọi thay đổi
          </button>
        </div>
        <p className="text-sm text-pending">
          Cấu hình đợt chỉ thay đổi sau khi Khoa duyệt. Hệ thống kiểm tra lại toàn bộ dữ liệu khi nhận yêu cầu.
        </p>
      </aside>

      {showDiff && (
        <div className="fixed inset-0 z-50 flex items-start justify-center overflow-y-auto p-4 sm:p-8" role="dialog" aria-modal="true" aria-label="So sánh thay đổi">
          <div className="fixed inset-0 bg-black/40" onClick={() => setShowDiff(false)} aria-hidden="true" />
          <div className="relative w-full max-w-3xl rounded-2xl bg-white p-4 shadow-xl sm:p-6">
            <div className="mb-4 flex items-center justify-between">
              <h3 className="text-xl font-bold">So sánh thay đổi ({changes.length})</h3>
              <button type="button" onClick={() => setShowDiff(false)} className="rounded-lg p-2 text-pending hover:bg-page" aria-label="Đóng">✕</button>
            </div>
            <ChangeDiffTable items={changes} />
          </div>
        </div>
      )}
    </div>
  )
}
