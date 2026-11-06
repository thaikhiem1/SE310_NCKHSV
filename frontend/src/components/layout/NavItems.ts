export type NavItem = {
  label: string
  to: string
  /** Tiêu đề topbar nếu khác label. */
  title?: string
}

export const adminNavItems: NavItem[] = [
  { label: 'Dashboard hệ thống', to: '/admin/dashboard' },
  { label: 'Quản lý tài khoản', to: '/admin/accounts' },
  { label: 'Phân công vai trò nghiệp vụ', to: '/admin/role-assignments' },
  { label: 'Danh sách Đợt', to: '/admin/rounds' },
  { label: 'Cấu hình đợt', to: '/admin/round-config' },
  { label: 'Đề xuất sửa cấu hình giữa Đợt', to: '/admin/config-requests' },
  { label: 'Nhật ký audit', to: '/admin/audit-logs', title: 'Nhật ký hệ thống' },
  { label: 'Kho lưu trữ & tra cứu', to: '/admin/archive' },
  { label: 'Cấu hình kênh & template thông báo', to: '/admin/notification-config' },
]

export const gvNavItems: NavItem[] = [
  { label: 'Dashboard GV', to: '' },
  { label: 'Quản lý đề tài đăng', to: '' },
  { label: 'Duyệt nhóm và đề xuất', to: '' },
  { label: 'Kiểm tra đề cương', to: '' },
  { label: 'Theo dõi tiến độ nhóm', to: '' },
  { label: 'Duyệt báo cáo giữa kỳ', to: '' },
  { label: 'Phản biện đề cương', to: '' },
  { label: 'Chấm điểm quá trình', to: '' },
  { label: 'Chấm phản biện báo cáo giữa kỳ', to: '' },
  { label: 'Nhập điểm hội đồng', to: '' },
  { label: 'Chốt điểm hội đồng', to: '' },
  { label: 'Biên bản xác nhận chỉnh sửa sau', to: '' },
]

export const svNavItems: NavItem[] = [
  { label: 'Dashboard SV', to: '' },
  { label: 'Nhóm của tôi', to: '' },
  { label: 'Đề tài GV đăng', to: '' },
  { label: 'Đề xuất đề tài mới', to: '' },
  { label: 'Nộp đề cương', to: '' },
  { label: 'Xác nhận thực hiện đề tài', to: '' },
  { label: 'Kanban', to: '' },
  { label: 'Báo cáo giữa kỳ', to: '' },
  { label: 'Tài liệu & Báo cáo giữa kỳ', to: '' },
  { label: 'Lịch bảo vệ', to: '' },
  { label: 'Kết quả và Bảng điểm', to: '' },
  { label: 'Chỉnh sửa sau bảo vệ', to: '' },
]
