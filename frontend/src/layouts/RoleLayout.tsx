import { useEffect, useState } from 'react'
import { Outlet, useLocation } from 'react-router-dom'
import Sidebar from '../components/layout/Sidebar'
import Topbar from '../components/layout/Topbar'
import NotificationBadgeProvider from '../components/notifications/NotificationBadgeProvider'
import PageMeta from '../components/common/PageMeta'
import { roleLayoutConfig } from '../components/layout/roleLayoutConfig'
import type { VaiTroHeThong } from '../types/auth'
import { PATHS } from '../routes/paths'

const pageMetaByPath: Record<string, { title: string; description: string }> = {
  '/admin/rounds': {
    title: 'Quản lý đợt nghiên cứu',
    description: 'Quản lý danh sách và thời gian các đợt nghiên cứu.',
  },
  '/admin/round-config': {
    title: 'Cấu hình đợt nghiên cứu',
    description: 'Thiết lập mốc thời gian, quy định và tiêu chí đánh giá cho từng đợt nghiên cứu.',
  },
  '/admin/config-requests': {
    title: 'Đề xuất sửa cấu hình giữa Đợt',
    description: 'Gửi yêu cầu sửa cấu hình đợt đã khóa và theo dõi trạng thái xử lý của Khoa.',
  },
  '/admin/config-requests/new': {
    title: 'Gửi yêu cầu sửa cấu hình giữa Đợt',
    description: 'Soạn thay đổi cho đợt đã khóa cấu hình để Khoa xem xét và phê duyệt.',
  },
  '/admin/audit-logs': {
    title: 'Nhật ký audit',
    description: 'Tra cứu các hoạt động và thay đổi đã ghi nhận trong hệ thống.',
  },
  '/khoa/round-config/config-requests': {
    title: 'Duyệt đề xuất sửa cấu hình giữa Đợt',
    description: 'Xem yêu cầu của Admin và duyệt hoặc từ chối kèm lý do.',
  },
  '/khoa/round-config/view': {
    title: 'Xem cấu hình đợt nghiên cứu',
    description: 'Tra cứu mốc thời gian, quy định và trọng số của từng đợt nghiên cứu.',
  },
  '/khoa/audit-logs': {
    title: 'Nhật ký audit',
    description: 'Tra cứu các hoạt động và thay đổi đã ghi nhận trong hệ thống.',
  },
  '/giangvien/reviewer/final-review-grading': {
    title: 'Chấm phản biện báo cáo cuối kỳ',
    description: 'Đọc báo cáo cuối kỳ đã được GVHD duyệt và gửi điểm phản biện kèm nhận xét.',
  },
  '/giangvien/supervisor/midterm-approval': {
    title: 'Duyệt báo cáo giữa kỳ',
    description: 'Xem các lần nộp của nhóm hướng dẫn và duyệt hoặc yêu cầu chỉnh sửa báo cáo.',
  },
  '/giangvien/supervisor/outline-check': {
    title: 'Kiểm tra đề cương',
    description: 'Kiểm tra đề cương nhóm đã nộp và chuyển đề cương đạt sang Khoa phân công phản biện.',
  },
  '/giangvien/reviewer/outline-review': {
    title: 'Phản biện đề cương',
    description: 'Đánh giá đề cương, gửi kết quả phản biện và biên bản theo quy trình.',
  },
  '/giangvien/supervisor/process-grading': {
    title: 'Duyệt báo cáo cuối kỳ & chấm quá trình',
    description: 'Duyệt báo cáo cuối kỳ của nhóm hướng dẫn và thực hiện chấm điểm quá trình.',
  },
  '/giangvien/supervisor/progress': {
    title: 'Tiến độ nhóm hướng dẫn',
    description: 'Theo dõi tiến độ Kanban, các mốc công việc và nội dung đang chờ duyệt của từng nhóm.',
  },
  '/giangvien/supervisor/execution-confirmation': {
    title: 'Xác nhận thực hiện đề tài',
    description: 'Xác nhận đề tài bắt đầu thực hiện sau khi đề cương được Khoa thông qua.',
  },
  '/khoa/approvals/execution-confirmations': {
    title: 'Theo dõi xác nhận thực hiện',
    description: 'Theo dõi việc xác nhận của chủ nhiệm và GVHD, đồng thời nhắc các bên còn thiếu.',
  },
  '/khoa/approvals/outline-results': {
    title: 'Xác nhận kết quả đề cương',
    description: 'Xem kết quả phản biện và xác nhận quyết định cuối cùng của Khoa đối với đề cương.',
  },
  '/khoa/approvals/reviewer-assignment': {
    title: 'Phân công giảng viên phản biện',
    description: 'Phân công phản biện đề cương và xác nhận giảng viên chấm báo cáo cuối kỳ.',
  },
  '/khoa/progress/progress-midterm': {
    title: 'Theo dõi tiến độ nhóm',
    description: 'Tổng hợp tiến độ Kanban, tình trạng sprint và các công việc quá hạn theo nhóm.',
  },
  '/sinhvien/kanban': {
    title: 'Tiến độ Kanban đề tài',
    description: 'Theo dõi sprint, công việc và tiến độ thực hiện đề tài của nhóm.',
  },
  '/sinhvien/reports/midterm-report': {
    title: 'Báo cáo giữa kỳ',
    description: 'Nộp báo cáo tiến độ giữa kỳ và theo dõi nhận xét từ giảng viên hướng dẫn.',
  },
  '/sinhvien/reports/final-documents': {
    title: 'Tài liệu & báo cáo cuối kỳ',
    description: 'Nộp các phiên bản báo cáo cuối kỳ và theo dõi trạng thái duyệt của GVHD.',
  },
  '/sinhvien/outline/submission': {
    title: 'Nộp đề cương nghiên cứu',
    description: 'Nộp và theo dõi các phiên bản đề cương của nhóm trong đợt nghiên cứu.',
  },
  '/sinhvien/outline/execution-confirmation': {
    title: 'Xác nhận thực hiện đề tài',
    description: 'Xác nhận đề tài bắt đầu thực hiện sau khi đề cương được Khoa thông qua.',
  },
}

/** Khung chung cho mọi vai trò: sidebar theo menu của vai trò, topbar, vùng nội dung. */
export default function RoleLayout({ role }: { role: VaiTroHeThong }) {
  const { navItems, roleLabel, defaultTitle } = roleLayoutConfig[role]
  const [menuOpen, setMenuOpen] = useState(false)
  const { pathname } = useLocation()

  const sharedTitles: Record<string, string> = {
    [PATHS.notifications]: 'Thông báo',
    [PATHS.profile]: 'Thông tin cá nhân',
    [PATHS.forbidden]: 'Không có quyền truy cập',
  }
  const current = navItems.find(
    (item) => pathname === item.to || pathname.startsWith(`${item.to}/`),
  )
  const pageMeta = pageMetaByPath[pathname] ?? (pathname.startsWith('/topics/')
    ? {
      title: 'Chi tiết đề tài nghiên cứu',
      description: 'Theo dõi thông tin, tiến độ, thành viên và hồ sơ liên quan đến đề tài.',
    }
    : undefined)

  // Đóng menu mobile bằng phím Esc.
  useEffect(() => {
    if (!menuOpen) return
    const handleKeyDown = (event: KeyboardEvent) => {
      if (event.key === 'Escape') setMenuOpen(false)
    }
    window.addEventListener('keydown', handleKeyDown)
    return () => window.removeEventListener('keydown', handleKeyDown)
  }, [menuOpen])

  return (
    <NotificationBadgeProvider>
      <div className="flex min-h-screen bg-page text-ink">
        <Sidebar
          open={menuOpen}
          onClose={() => setMenuOpen(false)}
          navItems={navItems}
          roleLabel={roleLabel}
        />

        <div className="flex min-w-0 flex-1 flex-col">
          <Topbar
            title={current?.title ?? current?.label ?? sharedTitles[pathname] ??
              (pathname.startsWith('/topics/') ? 'Chi tiết đề tài nghiên cứu' : defaultTitle)}
            onMenuClick={() => setMenuOpen(true)}
          />
          <main className="flex-1 p-4 sm:p-6">
            {pageMeta ? (
              <div className="space-y-5">
                <PageMeta {...pageMeta} />
                <Outlet />
              </div>
            ) : <Outlet />}
          </main>
        </div>
      </div>
    </NotificationBadgeProvider>
  )
}
