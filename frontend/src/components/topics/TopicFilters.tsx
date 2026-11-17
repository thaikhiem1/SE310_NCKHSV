import { useState, type FormEvent } from 'react'
import type { CatalogueGroupStatus, TopicPeriodOption, TopicSupervisor } from '../../types/topic'

export type CatalogueFilterValues = {
  keyword: string
  maDot: number | null
  maGiangVien: number | null
  trangThai: CatalogueGroupStatus | null
}

type TopicFiltersProps = {
  periods: TopicPeriodOption[]
  lecturers: TopicSupervisor[]
  value: CatalogueFilterValues
  onApply: (value: CatalogueFilterValues) => void
}

const inputClass = 'rounded-lg border border-gray-200 bg-white px-3 py-2 text-base'

export default function TopicFilters({ periods, lecturers, value, onApply }: TopicFiltersProps) {
  const [draft, setDraft] = useState(value)

  const handleSubmit = (event: FormEvent) => {
    event.preventDefault()
    onApply(draft)
  }

  return (
    <form onSubmit={handleSubmit} className="flex flex-wrap items-end gap-3" role="search">
      <label className="flex min-w-56 flex-1 flex-col text-sm font-semibold">
        Từ khóa
        <input
          className={inputClass}
          placeholder="Tên, mô tả hoặc mục tiêu"
          value={draft.keyword}
          onChange={e => setDraft({ ...draft, keyword: e.target.value })}
        />
      </label>
      <label className="flex flex-col text-sm font-semibold">
        Đợt
        <select
          className={inputClass}
          value={draft.maDot ?? ''}
          onChange={e => setDraft({ ...draft, maDot: e.target.value ? Number(e.target.value) : null })}
        >
          <option value="">Tất cả</option>
          {periods.map(p => <option key={p.maDot} value={p.maDot}>{p.tenDot}</option>)}
        </select>
      </label>
      <label className="flex flex-col text-sm font-semibold">
        Giảng viên
        <select
          className={inputClass}
          value={draft.maGiangVien ?? ''}
          onChange={e => setDraft({ ...draft, maGiangVien: e.target.value ? Number(e.target.value) : null })}
        >
          <option value="">Tất cả</option>
          {lecturers.map(l => <option key={l.ma} value={l.ma}>{l.hoTen}</option>)}
        </select>
      </label>
      <label className="flex flex-col text-sm font-semibold">
        Trạng thái nhóm
        <select
          className={inputClass}
          value={draft.trangThai ?? ''}
          onChange={e => setDraft({ ...draft, trangThai: (e.target.value || null) as CatalogueGroupStatus | null })}
        >
          <option value="">Tất cả</option>
          <option value="ChuaCoNhom">Chưa có nhóm</option>
          <option value="DaCoNhom">Đã có nhóm</option>
        </select>
      </label>
      <button type="submit" className="rounded-lg bg-primary px-5 py-2 text-base font-semibold text-white hover:bg-primary-dark">
        Tìm kiếm
      </button>
    </form>
  )
}
