import type { KeyboardEvent } from 'react'
import type { ConfigChangeListItem } from '../../types/configChangeRequest'
import { fmtDate } from '../../utils/wizardDiff'
import ChangeStatusBadge from './ChangeStatusBadge'

type ConfigChangeTableProps = {
  items: ConfigChangeListItem[]
  onSelect: (id: number) => void
}

const headers = ['Mã', 'Đợt', 'Người gửi', 'Số trường sửa', 'Ngày gửi', 'Trạng thái']

export default function ConfigChangeTable({ items, onSelect }: ConfigChangeTableProps) {
  const handleKeyDown = (event: KeyboardEvent, id: number) => {
    if (event.key === 'Enter' || event.key === ' ') {
      event.preventDefault()
      onSelect(id)
    }
  }

  return (
    <>
      <div className="hidden overflow-x-auto lg:block">
        <table className="w-full min-w-[720px] text-left text-base">
          <thead>
            <tr className="bg-page text-sm font-semibold text-pending">
              {headers.map((header, i) => (
                <th
                  key={header}
                  scope="col"
                  className={`px-3 py-3 ${i === 0 ? 'rounded-l-lg' : ''} ${i === headers.length - 1 ? 'rounded-r-lg' : ''}`}
                >
                  {header}
                </th>
              ))}
            </tr>
          </thead>
          <tbody>
            {items.map(item => (
              <tr
                key={item.maYeuCau}
                tabIndex={0}
                onClick={() => onSelect(item.maYeuCau)}
                onKeyDown={event => handleKeyDown(event, item.maYeuCau)}
                className="cursor-pointer border-b border-gray-200 transition-colors hover:bg-primary-soft/50 focus:bg-primary-soft/50 focus:outline-none"
              >
                <td className="px-3 py-4 font-medium">YC-{item.maYeuCau}</td>
                <td className="px-3 py-4">
                  <span className="block">{item.tenDot}</span>
                  <span className="text-sm text-pending">Mã đợt {item.maDot}</span>
                </td>
                <td className="px-3 py-4">{item.tenNguoiGui}</td>
                <td className="px-3 py-4">{item.soTruongThayDoi}</td>
                <td className="whitespace-nowrap px-3 py-4">{fmtDate(item.ngayGui)}</td>
                <td className="px-3 py-4">
                  <ChangeStatusBadge status={item.trangThai} />
                </td>
              </tr>
            ))}
          </tbody>
        </table>
      </div>

      <ul className="space-y-3 lg:hidden">
        {items.map(item => (
          <li key={item.maYeuCau}>
            <button
              type="button"
              onClick={() => onSelect(item.maYeuCau)}
              className="w-full rounded-xl border border-gray-200 p-4 text-left transition-colors hover:bg-primary-soft/50"
            >
              <div className="flex items-start justify-between gap-2">
                <span className="text-base font-bold">YC-{item.maYeuCau}</span>
                <ChangeStatusBadge status={item.trangThai} />
              </div>
              <p className="mt-1 text-sm text-pending">{fmtDate(item.ngayGui)}</p>
              <dl className="mt-3 grid grid-cols-2 gap-x-3 gap-y-1 text-base">
                <dt className="text-pending">Đợt</dt>
                <dd className="break-words">{item.tenDot}</dd>
                <dt className="text-pending">Người gửi</dt>
                <dd className="break-words">{item.tenNguoiGui}</dd>
                <dt className="text-pending">Số trường sửa</dt>
                <dd>{item.soTruongThayDoi}</dd>
              </dl>
            </button>
          </li>
        ))}
      </ul>
    </>
  )
}
