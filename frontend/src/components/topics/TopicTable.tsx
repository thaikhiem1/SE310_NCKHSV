import type { ReactNode } from 'react'
import type { TopicListItem } from '../../types/topic'
import TopicStatusBadge from './TopicStatusBadge'

type TopicTableProps = {
  items: TopicListItem[]
  periodNames: Record<number, string>
  onSelect: (id: number) => void
  /** Cột thao tác bổ sung theo từng dòng (ví dụ sửa/hủy ở GV02). */
  actions?: (item: TopicListItem) => ReactNode
}

export function TopicStatusBadges({ item }: { item: TopicListItem }) {
  return (
    <span className="flex flex-col items-start gap-0.5 text-sm">
      {item.daHuy
        ? <span className="whitespace-nowrap rounded-full border border-rose-200 bg-rose-50 px-2.5 py-0.5 font-semibold text-rose-700">Đã hủy</span>
        : <TopicStatusBadge status={item.trangThai} />}
      <span className="whitespace-nowrap text-pending">{item.coNhom ? 'Đã có nhóm' : 'Chưa có nhóm'}</span>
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
            <th className="py-2 pr-3">Người đề xuất</th>
            <th className="py-2 pr-3">Giảng viên hướng dẫn</th>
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
              <td className="py-2 pr-3">{item.nguoiDeXuat?.hoTen ?? '–'}</td>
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
