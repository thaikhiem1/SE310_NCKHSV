import type { KeyboardEvent } from 'react'
import type { AuditLogListItem } from '../../types/auditLog'
import { formatDateTime } from '../../utils/formatDateTime'
import ActionBadge from './ActionBadge'

type AuditLogTableProps = {
  items: AuditLogListItem[]
  onSelect: (id: number) => void
}

const dash = '—'

const headers = [
  'Mã',
  'Thời gian',
  'Mã người dùng',
  'Mã đề tài',
  'Hành động',
  'Loại thực thể',
  'Mã thực thể',
]

export default function AuditLogTable({ items, onSelect }: AuditLogTableProps) {
  const handleKeyDown = (event: KeyboardEvent, id: number) => {
    if (event.key === 'Enter' || event.key === ' ') {
      event.preventDefault()
      onSelect(id)
    }
  }

  return (
    <>
      {/* Desktop / tablet: bảng */}
      <div className="hidden overflow-x-auto md:block">
        <table className="w-full min-w-[720px] text-left text-base">
          <thead>
            <tr className="bg-page text-sm font-semibold text-pending">
              {headers.map((header, i) => (
                <th
                  key={header}
                  scope="col"
                  className={`px-3 py-3 ${i === 0 ? 'rounded-l-lg' : ''} ${
                    i === headers.length - 1 ? 'rounded-r-lg' : ''
                  }`}
                >
                  {header}
                </th>
              ))}
            </tr>
          </thead>
          <tbody>
            {items.map((log) => (
              <tr
                key={log.maNhatKy}
                tabIndex={0}
                onClick={() => onSelect(log.maNhatKy)}
                onKeyDown={(e) => handleKeyDown(e, log.maNhatKy)}
                className="cursor-pointer border-b border-gray-200 transition-colors hover:bg-primary-soft/50 focus:bg-primary-soft/50 focus:outline-none"
              >
                <td className="px-3 py-4 font-medium">{log.maNhatKy}</td>
                <td className="whitespace-nowrap px-3 py-4">{formatDateTime(log.thoiGian)}</td>
                <td className="px-3 py-4">{log.maNguoiDung ?? dash}</td>
                <td className="px-3 py-4">{log.maDeTai ?? dash}</td>
                <td className="px-3 py-4">
                  <ActionBadge action={log.hanhDong} />
                </td>
                <td className="px-3 py-4">{log.loaiThucThe}</td>
                <td className="px-3 py-4">{log.maThucThe ?? dash}</td>
              </tr>
            ))}
          </tbody>
        </table>
      </div>

      {/* Mobile: dạng thẻ */}
      <ul className="space-y-3 md:hidden">
        {items.map((log) => (
          <li key={log.maNhatKy}>
            <button
              type="button"
              onClick={() => onSelect(log.maNhatKy)}
              className="w-full rounded-xl border border-gray-200 p-4 text-left transition-colors hover:bg-primary-soft/50"
            >
              <div className="flex items-start justify-between gap-2">
                <span className="text-base font-bold">NK-{log.maNhatKy}</span>
                <ActionBadge action={log.hanhDong} />
              </div>
              <p className="mt-1 text-sm text-pending">{formatDateTime(log.thoiGian)}</p>
              <dl className="mt-3 grid grid-cols-2 gap-x-3 gap-y-1 text-base">
                <dt className="text-pending">Người dùng</dt>
                <dd>{log.maNguoiDung ?? dash}</dd>
                <dt className="text-pending">Đề tài</dt>
                <dd>{log.maDeTai ?? dash}</dd>
                <dt className="text-pending">Loại thực thể</dt>
                <dd className="break-words">{log.loaiThucThe}</dd>
                <dt className="text-pending">Mã thực thể</dt>
                <dd>{log.maThucThe ?? dash}</dd>
              </dl>
            </button>
          </li>
        ))}
      </ul>
    </>
  )
}
