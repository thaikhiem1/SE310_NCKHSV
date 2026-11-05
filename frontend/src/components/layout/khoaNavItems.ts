import type { AdminNavItem } from './adminNavItems'

/** Menu cho vai trò Khoa: chỉ các chức năng Khoa được phép (duyệt đề xuất, xem nhật ký). */
export const khoaNavItems: AdminNavItem[] = [
  {
    label: 'Duyệt đề xuất cấu hình',
    to: '/khoa/config-requests',
    title: 'Duyệt đề xuất sửa cấu hình giữa Đợt',
  },
  { label: 'Nhật ký audit', to: '/khoa/audit-logs', title: 'Nhật ký hệ thống' },
]
