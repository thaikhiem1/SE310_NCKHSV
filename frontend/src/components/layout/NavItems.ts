export type NavItem = {
  label: string
  to: string
  /** Tiêu đề topbar nếu khác label. */
  title?: string
  /** NavLink chỉ sáng khi khớp chính xác đường dẫn. */
  end?: boolean
  /** Nhóm có nhiều chức năng: mỗi tab là một route con của `to`. */
  tabs?: MenuTab[]
}

export type MenuTab = {
  /** Mã use case, ví dụ K02. */
  code: string
  label: string
  /** Đoạn đường dẫn con, ví dụ topic-approval. */
  path: string
}

export const adminNavItems: NavItem[] = [
  { label: 'Dashboard hệ thống', to: '/admin/dashboard', end: true },
  { label: 'Quản lý tài khoản', to: '/admin/accounts' },
  { label: 'Phân công vai trò nghiệp vụ', to: '/admin/role-assignments' },
  { label: 'Danh sách Đợt', to: '/admin/rounds', end: true },
  { label: 'Cấu hình đợt', to: '/admin/round-config' },
  { label: 'Định mức kinh phí', to: '/admin/budget-config' },
  { label: 'Đề xuất sửa cấu hình giữa Đợt', to: '/admin/config-requests' },
  { label: 'Nhật ký audit', to: '/admin/audit-logs', title: 'Nhật ký hệ thống' },
  { label: 'Theo dõi nhóm & GVHD', to: '/admin/groups-overview' },
  { label: 'Kho lưu trữ & tra cứu', to: '/admin/archive' },
  { label: 'Cấu hình kênh & template thông báo', to: '/admin/notification-config' },
]

export const gvNavItems: NavItem[] = [
  { label: 'Dashboard GV', to: '/giangvien/dashboard', end: true },
  { label: 'Hướng dẫn (GVHD)', to: '/giangvien/supervisor',
    tabs: [
      { code: 'GV02', label: 'Đề tài đăng', path: 'posted-topics' },
      { code: 'GV03', label: 'Duyệt nhóm & đề xuất', path: 'group-proposals' },
      { code: 'GV04', label: 'Kiểm tra đề cương', path: 'outline-check' },
      { code: 'GV16', label: 'Xác nhận thực hiện', path: 'execution-confirmation' },
      { code: 'GV05', label: 'Tiến độ nhóm', path: 'progress' },
      { code: 'GV06', label: 'Duyệt giữa kỳ', path: 'midterm-approval' },
      { code: 'GV08', label: 'Duyệt báo cáo & chấm quá trình', path: 'process-grading' },
      { code: 'GV14', label: 'Xác nhận kết quả & sản phẩm', path: 'output-confirmation' },
      { code: 'GV15', label: 'Kinh phí đề tài', path: 'budget' },
    ],
  },
  { label: 'Phản biện (GVPB)', to: '/giangvien/reviewer',
    tabs: [
      { code: 'GV07', label: 'Phản biện đề cương', path: 'outline-review' },
      { code: 'GV09', label: 'Chấm phản biện cuối kỳ', path: 'final-review-grading' },
    ],
  },
  { label: 'Hội đồng', to: '/giangvien/council',
    tabs: [
      { code: 'GV10', label: 'Nhập điểm', path: 'council-scoring' },
      { code: 'GV11', label: 'Chốt điểm', path: 'council-finalize' },
      { code: 'GV12', label: 'Biên bản & chỉnh sửa sau bảo vệ', path: 'defense-minutes' },
    ],
  },
  { label: 'Phúc khảo', to: '/giangvien/appeal-responses' },
  { label: 'Lịch rảnh & đổi lịch', to: '/giangvien/availability-schedule' },
  { label: 'Kho lưu trữ & tra cứu', to: '/giangvien/archive' },
]

export const svNavItems: NavItem[] = [
  { label: 'Dashboard SV', to: '/sinhvien/dashboard', end: true },
  { label: 'Nhóm & đề tài', to: '/sinhvien/group-topic',
    tabs: [
      { code: 'SV02', label: 'Nhóm của tôi', path: 'my-group' },
      { code: 'SV02A', label: 'Lời mời nhóm', path: 'invitations' },
      { code: 'SV03', label: 'Đề tài GV đăng', path: 'topics' },
      { code: 'SV04', label: 'Đề xuất đề tài mới', path: 'proposals' },
    ],
  },
  { label: 'Đề cương & xác nhận', to: '/sinhvien/outline',
    tabs: [
      { code: 'SV05', label: 'Nộp đề cương', path: 'submission' },
      { code: 'SV06', label: 'Xác nhận thực hiện', path: 'execution-confirmation' },
    ],
  },
  { label: 'Kanban', to: '/sinhvien/kanban' },
  { label: 'Kinh phí đề tài', to: '/sinhvien/budget' },
  { label: 'Báo cáo & tài liệu', to: '/sinhvien/reports',
    tabs: [
      { code: 'SV08', label: 'Báo cáo giữa kỳ', path: 'midterm-report' },
      { code: 'SV09', label: 'Tài liệu & báo cáo cuối kỳ', path: 'final-documents' },
    ],
  },
  { label: 'Bảo vệ & kết quả', to: '/sinhvien/defense',
    tabs: [
      { code: 'SV10', label: 'Lịch bảo vệ', path: 'schedule' },
      { code: 'SV11', label: 'Kết quả & bảng điểm', path: 'results' },
      { code: 'SV12', label: 'Chỉnh sửa sau bảo vệ', path: 'post-defense-edits' },
      { code: 'SV13', label: 'Gửi phúc khảo', path: 'appeals' },
    ],
  },
  { label: 'Hồ sơ lưu trữ', to: '/sinhvien/archive-outputs', title: 'Hồ sơ lưu trữ & sản phẩm đầu ra' },
  { label: 'Yêu cầu ngoại lệ', to: '/sinhvien/exception-requests' },
  { label: 'Kho lưu trữ & tra cứu', to: '/sinhvien/archive' },
]

export const khoaNavItems: NavItem[] = [
  { label: 'Dashboard Khoa', to: '/khoa/dashboard', end: true },
  { label: 'Duyệt đề tài & đề cương', to: '/khoa/approvals',
    tabs: [
      { code: 'K02', label: 'Duyệt đề tài', path: 'topic-approval' },
      { code: 'K03', label: 'Ngoại lệ & hạn chế đăng ký', path: 'registration-restrictions' },
      { code: 'K04', label: 'Phân công GVPB', path: 'reviewer-assignment' },
      { code: 'K05', label: 'Kết quả đề cương', path: 'outline-results' },
      { code: 'K06', label: 'Xác nhận thực hiện', path: 'execution-confirmations' },
    ],
  },
  { label: 'Tiến độ & điều kiện bảo vệ', to: '/khoa/progress',
    tabs: [
      { code: 'K07', label: 'Tiến độ & giữa kỳ', path: 'progress-midterm' },
      { code: 'K08', label: 'Điều kiện bảo vệ', path: 'defense-eligibility' },
    ],
  },
  { label: 'Hội đồng & lịch bảo vệ', to: '/khoa/defense',
    tabs: [
      { code: 'K09', label: 'Thành lập Hội đồng', path: 'council-formation' },
      { code: 'K09A', label: 'Phòng & khung giờ', path: 'rooms' },
      { code: 'K10', label: 'Lịch dự kiến & xếp lịch', path: 'scheduling' },
      { code: 'K11', label: 'Ngoại lệ lịch', path: 'schedule-exceptions' },
    ],
  },
  { label: 'Điểm & phúc khảo', to: '/khoa/scoring',
    tabs: [
      { code: 'K12', label: 'Tổng hợp điểm & công bố', path: 'score-publication' },
      { code: 'K13', label: 'Xử lý phúc khảo', path: 'appeals' },
    ],
  },
  { label: 'Hồ sơ & nghiệm thu', to: '/khoa/archive-acceptance' },
  { label: 'Kinh phí đề tài', to: '/khoa/budget' },
  { label: 'Cấu hình Đợt', to: '/khoa/round-config', title: 'Cấu hình Đợt',
    tabs: [
      { code: 'K15', label: 'Duyệt đề xuất sửa', path: 'config-requests' },
      { code: 'K16', label: 'Xem cấu hình Đợt', path: 'view' },
    ],
  },
  { label: 'Theo dõi nhóm & GVHD', to: '/khoa/groups-overview' },
  { label: 'Nhật ký audit', to: '/khoa/audit-logs', title: 'Nhật ký hệ thống' },
  { label: 'Kho lưu trữ & tra cứu', to: '/khoa/archive' },
]
