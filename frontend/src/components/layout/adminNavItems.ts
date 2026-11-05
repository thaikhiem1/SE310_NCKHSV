export type AdminNavItem = {
  label: string
  to: string
  /** Tiêu đề topbar nếu khác label. */
  title?: string
}

export const adminNavItems: AdminNavItem[] = [
  { label: 'Dashboard hệ thống', to: '/admin/dashboard' },
  { label: 'Quản lý tài khoản', to: '/admin/accounts' },
  { label: 'Phân công vai trò nghiệp vụ', to: '/admin/role-assignments' },
  { label: 'Danh sách Đợt', to: '/admin/rounds' },
  { label: 'Cấu hình đợt', to: '/admin/round-config' },
  { label: 'Đề xuất sửa cấu hình giữa Đợt', to: '/admin/config-requests' },
  {
    label: 'Nhật ký audit',
    to: '/admin/audit-logs',
    title: 'Nhật ký hệ thống',
  },
  { label: 'Kho lưu trữ & tra cứu', to: '/admin/archive' },
  {
    label: 'Cấu hình kênh & template thông báo',
    to: '/admin/notification-config',
  },
]
