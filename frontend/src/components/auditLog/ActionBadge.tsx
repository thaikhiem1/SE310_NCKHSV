type ActionBadgeProps = {
  action: string
}

function getTone(action: string): { badge: string; dot: string } {
  const value = action.toUpperCase()

  if (/(CREATE|INSERT|ADD|THEM|TAO)/.test(value))
    return { badge: 'bg-success/10 text-success', dot: 'bg-success' }
  if (/(UPDATE|EDIT|SUA|CAPNHAT)/.test(value))
    return { badge: 'bg-primary-soft text-primary', dot: 'bg-primary' }
  if (/(DELETE|REMOVE|XOA)/.test(value))
    return { badge: 'bg-danger/10 text-danger', dot: 'bg-danger' }
  return { badge: 'bg-pending/10 text-pending', dot: 'bg-pending' }
}

function getLabel(action: string): string {
  const value = action.toUpperCase()

  if (/(CREATE|INSERT|ADD|THEM|TAO)/.test(value)) return 'Đã tạo'
  if (/(UPDATE|EDIT|SUA|CAPNHAT)/.test(value)) return 'Đã cập nhật'
  if (/(DELETE|REMOVE|XOA)/.test(value)) return 'Đã xóa'
  if (/(APPROVE|DUYET|CHAPNHAN)/.test(value)) return 'Đã duyệt'
  if (/(REJECT|TUCHOI)/.test(value)) return 'Đã từ chối'
  if (/(LOGIN|DANGNHAP)/.test(value)) return 'Đăng nhập'
  if (/(LOGOUT|DANGXUAT)/.test(value)) return 'Đăng xuất'
  return 'Thao tác khác'
}

export default function ActionBadge({ action }: ActionBadgeProps) {
  const tone = getTone(action)

  return (
    <span
      className={`inline-flex items-center gap-1.5 rounded-full px-3 py-1 text-sm font-bold uppercase ${tone.badge}`}
    >
      <span className={`size-2 rounded-full ${tone.dot}`} aria-hidden="true" />
      {getLabel(action)}
    </span>
  )
}
