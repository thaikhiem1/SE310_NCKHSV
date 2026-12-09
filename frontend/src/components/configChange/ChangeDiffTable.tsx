import { CHANGE_GROUPS, type ChangeItem } from '../../types/configChangeRequest'

type ChangeDiffTableProps = {
  items: ChangeItem[]
  /** Nhãn cột "trước": đợt đã duyệt dùng "Trước khi sửa", còn lại là "Hiện tại". */
  beforeLabel?: string
}

/** Bảng so sánh giá trị hiện tại và giá trị đề xuất, nhóm theo 4 bước của wizard. */
export default function ChangeDiffTable({ items, beforeLabel = 'Hiện tại' }: ChangeDiffTableProps) {
  if (items.length === 0) return <p className="text-pending">Không có thay đổi nào.</p>

  return (
    <div className="space-y-4">
      {CHANGE_GROUPS.map(group => {
        const rows = items.filter(item => item.nhom === group.key)
        if (rows.length === 0) return null

        return (
          <section key={group.key} className="overflow-hidden rounded-xl border border-gray-200">
            <h4 className="flex items-center justify-between bg-page px-4 py-2.5 text-base font-semibold">
              {group.label}
              <span className="rounded-full bg-primary-soft px-2.5 py-0.5 text-sm font-bold text-primary">{rows.length}</span>
            </h4>
            <div className="overflow-x-auto">
              <table className="w-full min-w-[520px] text-left text-base">
                <thead>
                  <tr className="text-sm font-semibold text-pending">
                    <th scope="col" className="px-4 py-2">Trường</th>
                    <th scope="col" className="px-4 py-2">{beforeLabel}</th>
                    <th scope="col" className="px-4 py-2">Đề xuất</th>
                  </tr>
                </thead>
                <tbody>
                  {rows.map(row => (
                    <tr key={row.truong} className="border-t border-gray-200 align-top">
                      <td className="px-4 py-3 font-medium">{row.nhan}</td>
                      <td className="break-words bg-danger/5 px-4 py-3">{row.giaTriHienTai}</td>
                      <td className="break-words bg-success/10 px-4 py-3 font-medium">{row.giaTriDeXuat}</td>
                    </tr>
                  ))}
                </tbody>
              </table>
            </div>
          </section>
        )
      })}
    </div>
  )
}
