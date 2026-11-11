import { useState, type FormEvent } from 'react'
import type { TopicDetail, TopicPayload, TopicPeriodOption } from '../../types/topic'

type TopicFormProps = {
  /** Có `topic` thì là sửa (không đổi được đợt); không có thì là đăng mới. */
  topic: TopicDetail | null
  periods: TopicPeriodOption[]
  submitting: boolean
  error: string | null
  fieldErrors: Record<string, string>
  onSubmit: (payload: TopicPayload & { maDot: number }) => void
  onCancel: () => void
}

const inputClass = 'w-full rounded-lg border border-gray-200 bg-white px-3 py-2 text-base'

export default function TopicForm({ topic, periods, submitting, error, fieldErrors, onSubmit, onCancel }: TopicFormProps) {
  const activePeriods = periods.filter(p => p.dangKichHoat)
  const [maDot, setMaDot] = useState<number>(topic?.maDot ?? activePeriods[0]?.maDot ?? 0)
  const [tenDeTai, setTenDeTai] = useState(topic?.tenDeTai ?? '')
  const [moTa, setMoTa] = useState(topic?.moTa ?? '')
  const [mucTieu, setMucTieu] = useState(topic?.mucTieu ?? '')

  const handleSubmit = (event: FormEvent) => {
    event.preventDefault()
    onSubmit({ maDot, tenDeTai, moTa, mucTieu })
  }

  const fieldError = (name: string) =>
    fieldErrors[name] ? <p role="alert" className="mt-1 text-sm text-danger">{fieldErrors[name]}</p> : null

  return (
    <form onSubmit={handleSubmit} className="space-y-4" noValidate>
      {error && <p role="alert" className="rounded-lg bg-danger/10 px-4 py-3 text-base text-danger">{error}</p>}

      <label className="block text-base font-semibold">
        Đợt
        <select
          className={inputClass}
          value={maDot}
          disabled={topic !== null}
          onChange={e => setMaDot(Number(e.target.value))}
        >
          {topic === null && activePeriods.length === 0 && <option value={0}>Chưa có đợt đang mở</option>}
          {(topic ? periods : activePeriods).map(p => <option key={p.maDot} value={p.maDot}>{p.tenDot}</option>)}
        </select>
        {fieldError('maDot')}
      </label>

      <label className="block text-base font-semibold">
        Tên đề tài
        <input className={inputClass} value={tenDeTai} maxLength={300} onChange={e => setTenDeTai(e.target.value)} />
        {fieldError('tenDeTai')}
      </label>

      <label className="block text-base font-semibold">
        Mô tả
        <textarea className={inputClass} rows={4} value={moTa} onChange={e => setMoTa(e.target.value)} />
        {fieldError('moTa')}
      </label>

      <label className="block text-base font-semibold">
        Mục tiêu
        <textarea className={inputClass} rows={3} value={mucTieu} onChange={e => setMucTieu(e.target.value)} />
        {fieldError('mucTieu')}
      </label>

      {topic?.trangThaiDuyet === 'DaDuyet' && (
        <p className="rounded-lg bg-pending/10 px-4 py-3 text-base">
          Đề tài đã được duyệt. Sau khi sửa, đề tài sẽ trở lại trạng thái chờ duyệt và tạm ẩn khỏi danh sách của sinh viên.
        </p>
      )}

      <div className="flex justify-end gap-2">
        <button type="button" onClick={onCancel} className="rounded-lg border border-gray-200 px-4 py-2 text-base hover:bg-page">
          Đóng
        </button>
        <button
          type="submit"
          disabled={submitting}
          className="rounded-lg bg-primary px-5 py-2 text-base font-semibold text-white hover:bg-primary-dark disabled:opacity-50"
        >
          {submitting ? 'Đang lưu…' : topic ? 'Lưu thay đổi' : 'Đăng đề tài'}
        </button>
      </div>
    </form>
  )
}
