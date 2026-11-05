import { useEffect, useState } from 'react'
import { Link, useNavigate } from 'react-router-dom'
import ConfigChangeForm from '../../components/configChange/ConfigChangeForm'
import { errorMessage } from '../registrations/uiHelpers'
import { configChangeService } from '../../services/configChangeService'
import { registrationService } from '../../services/registrationService'
import type { ConfigChangeListItem } from '../../types/configChangeRequest'
import type { Registration, RegistrationWizard } from '../../types/registrations'
import { fmtDate } from '../../utils/wizardDiff'

type Selection = {
  maDot: number
  wizard: RegistrationWizard | null
  pending: ConfigChangeListItem | null
  error: string | null
}

const MAX_PAGES = 10

const inputClass =
  'w-full rounded-lg border border-gray-200 bg-page px-3 py-2.5 text-base focus:border-primary focus:outline-none focus:ring-2 focus:ring-primary/20'

/** Tải hết các trang danh sách đợt (API trả 20 đợt/trang) để tìm đợt đang chạy và đã khóa cấu hình. */
async function loadRegistrations(): Promise<Registration[]> {
  const all: Registration[] = []
  for (let page = 1; page <= MAX_PAGES; page++) {
    const result = await registrationService.list(page)
    all.push(...result.items)
    if (all.length >= result.total || result.items.length === 0) break
  }
  return all
}

/** Admin: chọn đợt đã khóa cấu hình, nhập dữ liệu mới và gửi yêu cầu cho Khoa. */
export default function ConfigChangeCreatePage() {
  const navigate = useNavigate()
  const [periods, setPeriods] = useState<Registration[] | null>(null)
  const [listError, setListError] = useState<string | null>(null)
  const [selectedId, setSelectedId] = useState('')
  const [selection, setSelection] = useState<Selection | null>(null)

  useEffect(() => {
    let cancelled = false
    loadRegistrations()
      .then(items => { if (!cancelled) setPeriods(items) })
      .catch((e: unknown) => { if (!cancelled) setListError(errorMessage(e)) })
    return () => { cancelled = true }
  }, [])

  // Chọn đợt: lấy cấu hình hiện tại (API cấu hình đợt có sẵn) và kiểm tra yêu cầu đang chờ duyệt.
  useEffect(() => {
    const maDot = Number(selectedId)
    if (!maDot) return
    let cancelled = false
    Promise.all([
      registrationService.wizard(maDot),
      configChangeService.list({ trangThai: 'ChoDuyet', maDot, pageSize: 1 }),
    ])
      .then(([view, pending]) => {
        if (cancelled) return
        setSelection({ maDot, wizard: view.duLieu, pending: pending.items[0] ?? null, error: null })
      })
      .catch((e: unknown) => {
        if (!cancelled) setSelection({ maDot, wizard: null, pending: null, error: errorMessage(e) })
      })
    return () => { cancelled = true }
  }, [selectedId])

  const eligible = (periods ?? []).filter(p => p.trangThai === 'DaKichHoat' && p.daKhoaCauHinh)
  const period = periods?.find(p => String(p.maDot) === selectedId) ?? null
  const current = selection?.maDot === period?.maDot ? selection : null

  return (
    <div className="space-y-4">
      <div>
        <Link to="/admin/config-requests" className="text-base font-medium text-primary hover:underline">← Danh sách đề xuất</Link>
        <p className="mt-2 text-base text-pending">Admin soạn thay đổi cho đợt đã khóa cấu hình, Khoa sẽ xét duyệt</p>
      </div>

      <section className="space-y-4 rounded-2xl border border-gray-200 bg-white p-4 shadow-sm sm:p-6">
        <h3 className="text-xl font-bold">Gửi yêu cầu sửa cấu hình giữa Đợt</h3>

        {!periods && !listError && <p className="text-pending">Đang tải danh sách đợt...</p>}
        {listError && <p role="alert" className="rounded-lg bg-danger/10 px-4 py-3 text-base text-danger">{listError}</p>}

        {periods && (
          <div className="grid gap-4">
            <label className="block max-w-xl">
              <span className="mb-1 block text-sm font-semibold text-pending">Chọn đợt cần sửa cấu hình *</span>
              <select className={inputClass} value={selectedId} onChange={e => setSelectedId(e.target.value)}>
                <option value="">— Chọn đợt —</option>
                {eligible.map(p => (
                  <option key={p.maDot} value={p.maDot}>{p.tenDot} (mã {p.maDot})</option>
                ))}
              </select>
              <span className="mt-1 block text-sm text-pending">
                {eligible.length === 0
                  ? 'Hiện không có đợt nào đang chạy và đã khóa cấu hình.'
                  : 'Chỉ đợt đang chạy và đã khóa cấu hình mới được gửi yêu cầu.'}
              </span>
            </label>

            {period && (
              <dl className="grid grid-cols-2 gap-3 rounded-xl bg-page p-4 text-base lg:grid-cols-3">
                <div><dt className="text-sm font-semibold text-pending">Trạng thái</dt><dd>Đang chạy · đã khóa</dd></div>
                <div><dt className="text-sm font-semibold text-pending">Bắt đầu</dt><dd>{fmtDate(period.ngayBatDau)}</dd></div>
                <div><dt className="text-sm font-semibold text-pending">Kết thúc</dt><dd>{fmtDate(period.ngayKetThuc)}</dd></div>
              </dl>
            )}
          </div>
        )}
      </section>

      {period && !current && <p className="text-pending">Đang tải cấu hình hiện tại...</p>}
      {current?.error && (
        <p role="alert" className="rounded-lg bg-danger/10 px-4 py-3 text-base text-danger">{current.error}</p>
      )}
      {period && current && !current.error && !current.wizard && (
        <p role="alert" className="rounded-lg bg-danger/10 px-4 py-3 text-base text-danger">
          Đợt này chưa có cấu hình được ghi nhận nên không thể gửi yêu cầu sửa.
        </p>
      )}

      {period && current?.wizard && (
        <ConfigChangeForm
          key={period.maDot}
          period={{ maDot: period.maDot, ngayBatDau: period.ngayBatDau, ngayKetThuc: period.ngayKetThuc, wizard: current.wizard }}
          pendingRequest={current.pending}
          onSubmitted={id => navigate(`/admin/config-requests?sent=${id}`)}
        />
      )}
    </div>
  )
}
