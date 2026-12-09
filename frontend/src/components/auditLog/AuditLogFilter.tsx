import { useState } from 'react'
import type { FormEvent } from 'react'
import type { AuditLogFilters } from '../../types/auditLog'
import { emptyFilters } from '../../utils/auditLogQuery'

type AuditLogFilterProps = {
  value: AuditLogFilters
  onApply: (filters: AuditLogFilters) => void
  onReset: () => void
}

type Errors = Partial<Record<keyof AuditLogFilters, string>>

const integerFields = ['maNguoiDung', 'maDeTai', 'maThucThe'] as const

function validate(filters: AuditLogFilters): Errors {
  const errors: Errors = {}

  for (const field of integerFields) {
    if (filters[field] && !/^\d+$/.test(filters[field])) errors[field] = 'Phải là số nguyên dương.'
  }
  if (filters.tuNgay && filters.denNgay && filters.tuNgay > filters.denNgay) {
    errors.denNgay = 'Đến ngày phải sau hoặc bằng từ ngày.'
  }
  return errors
}

const inputClass =
  'w-full rounded-lg border border-gray-200 bg-page px-3 py-2.5 text-base text-ink placeholder:text-pending/70 focus:border-primary focus:outline-none focus:ring-2 focus:ring-primary/20'

type FieldProps = {
  label: string
  error?: string
  children: React.ReactNode
}

function Field({ label, error, children }: FieldProps) {
  return (
    <label className="block">
      <span className="mb-1 block text-sm font-semibold text-pending">{label}</span>
      {children}
      {error && <span className="mt-1 block text-sm text-danger">{error}</span>}
    </label>
  )
}

export default function AuditLogFilter({ value, onApply, onReset }: AuditLogFilterProps) {
  // Form giữ giá trị đang nhập; cha dùng `key` để đồng bộ lại khi URL đổi.
  const [form, setForm] = useState<AuditLogFilters>(value)
  const [errors, setErrors] = useState<Errors>({})
  const [open, setOpen] = useState(false)

  const setField = (field: keyof AuditLogFilters, fieldValue: string) =>
    setForm((prev) => ({ ...prev, [field]: fieldValue }))

  const handleSubmit = (event: FormEvent) => {
    event.preventDefault()
    const found = validate(form)
    setErrors(found)
    if (Object.keys(found).length === 0) onApply(form)
  }

  const handleReset = () => {
    setForm(emptyFilters)
    setErrors({})
    onReset()
  }

  return (
    <form onSubmit={handleSubmit} noValidate>
      <button
        type="button"
        onClick={() => setOpen((prev) => !prev)}
        aria-expanded={open}
        className="mb-3 flex w-full items-center justify-between rounded-lg border border-gray-200 bg-page px-4 py-2.5 text-base font-medium md:hidden"
      >
        Bộ lọc
        <span aria-hidden="true">{open ? '▲' : '▼'}</span>
      </button>

      <div className={`${open ? 'block' : 'hidden'} md:block`}>
        <div className="grid grid-cols-1 gap-3 sm:grid-cols-2 xl:grid-cols-4">
          <Field label="Mã người dùng" error={errors.maNguoiDung}>
            <input
              className={inputClass}
              inputMode="numeric"
              placeholder="VD: 3"
              value={form.maNguoiDung}
              onChange={(e) => setField('maNguoiDung', e.target.value)}
            />
          </Field>
          <Field label="Mã đề tài" error={errors.maDeTai}>
            <input
              className={inputClass}
              inputMode="numeric"
              placeholder="VD: 5"
              value={form.maDeTai}
              onChange={(e) => setField('maDeTai', e.target.value)}
            />
          </Field>
          <Field label="Hành động">
            <input
              className={inputClass}
              placeholder="VD: UPDATE"
              value={form.hanhDong}
              onChange={(e) => setField('hanhDong', e.target.value)}
            />
          </Field>
          <Field label="Loại thực thể">
            <input
              className={inputClass}
              placeholder="VD: DotDangKy"
              value={form.loaiThucThe}
              onChange={(e) => setField('loaiThucThe', e.target.value)}
            />
          </Field>
          <Field label="Mã thực thể" error={errors.maThucThe}>
            <input
              className={inputClass}
              inputMode="numeric"
              placeholder="VD: 12"
              value={form.maThucThe}
              onChange={(e) => setField('maThucThe', e.target.value)}
            />
          </Field>
          <Field label="Từ ngày">
            <input
              type="datetime-local"
              className={inputClass}
              value={form.tuNgay}
              onChange={(e) => setField('tuNgay', e.target.value)}
            />
          </Field>
          <Field label="Đến ngày" error={errors.denNgay}>
            <input
              type="datetime-local"
              className={inputClass}
              value={form.denNgay}
              onChange={(e) => setField('denNgay', e.target.value)}
            />
          </Field>
        </div>

        <div className="mt-4 flex flex-wrap gap-2">
          <button
            type="submit"
            className="rounded-lg bg-primary px-5 py-2.5 text-base font-semibold text-white transition-colors hover:bg-primary-dark"
          >
            Áp dụng
          </button>
          <button
            type="button"
            onClick={handleReset}
            className="rounded-lg border border-gray-200 bg-white px-5 py-2.5 text-base font-semibold transition-colors hover:bg-page"
          >
            Xóa bộ lọc
          </button>
        </div>
      </div>
    </form>
  )
}
