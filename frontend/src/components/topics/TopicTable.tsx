import type { ReactNode } from 'react'
import { TOPIC_STATUS_LABELS, type TopicListItem } from '../../types/topic'

type TopicTableProps = {
  items: TopicListItem[]
  periodNames: Record<number, string>
  onSelect: (id: number) => void
  /** Cột thao tác bổ sung theo từng dòng (ví dụ sửa/hủy ở GV02). */
  actions?: (item: TopicListItem) => ReactNode
}

export function TopicStatusBadges({ item }: { item: TopicListItem }) {
  return (
    <span className="flex flex-wrap gap-1.5 text-sm">
      {item.daHuy
        ? <span className="rounded-full bg-danger/10 px-2 py-0.5 text-danger">Đã hủy</span>
        : <span className="rounded-full bg-page px-2 py-0.5">{TOPIC_STATUS_LABELS[item.trangThai] ?? item.trangThai}</span>}
      <span className="rounded-full bg-page px-2 py-0.5">{item.coNhom ? 'Đã có nhóm' : 'Chưa có nhóm'}</span>
    </span>
  )
}

export default function TopicTable({ items, periodNames, onSelect, actions }: TopicTableProps) {
  return (
    <div className="overflow-x-auto">
      <table className="w-full text-left text-base">
        <thead>
          <tr className="border-b border-gray-200 text-pending">
            <th className="py-2 pr-3">Tên đề tài</th>
            <th className="py-2 pr-3">Đợt</th>
            <th className="py-2 pr-3">Giảng viên</th>
            <th className="py-2 pr-3">Trạng thái</th>
            {actions && <th className="py-2" />}
          </tr>
        </thead>
        <tbody>
          {items.map(item => (
            <tr key={item.maDeTai} className="border-b border-gray-100">
              <td className="py-2 pr-3">
                <button type="button" onClick={() => onSelect(item.maDeTai)} className="text-left font-semibold text-primary hover:underline">
                  {item.tenDeTai}
                </button>
              </td>
              <td className="py-2 pr-3">{periodNames[item.maDot] ?? `Đợt ${item.maDot}`}</td>
              <td className="py-2 pr-3">{item.giangVien?.hoTen ?? '–'}</td>
              <td className="py-2 pr-3"><TopicStatusBadges item={item} /></td>
              {actions && <td className="py-2">{actions(item)}</td>}
            </tr>
          ))}
        </tbody>
      </table>
    </div>
  )
}
