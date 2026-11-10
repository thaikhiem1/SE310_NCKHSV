import { VaiTroHeThong } from '../../types/auth'
import { adminNavItems, gvNavItems, khoaNavItems, svNavItems } from './NavItems'
import type { NavItem } from './NavItems'

export type RoleLayoutConfig = {
  /** Nhãn hiển thị ở chân sidebar. */
  roleLabel: string
  /** Tiêu đề topbar khi chưa khớp mục menu nào. */
  defaultTitle: string
  navItems: NavItem[]
}

/** Cấu hình khung giao diện theo vai trò: thêm vai trò mới chỉ cần thêm một khối ở đây. */
export const roleLayoutConfig: Record<VaiTroHeThong, RoleLayoutConfig> = {
  [VaiTroHeThong.Admin]: { roleLabel: 'Admin', defaultTitle: 'Quản trị', navItems: adminNavItems },
  [VaiTroHeThong.Khoa]: { roleLabel: 'Khoa', defaultTitle: 'Khoa', navItems: khoaNavItems },
  [VaiTroHeThong.GiangVien]: { roleLabel: 'Giảng Viên', defaultTitle: 'Dashboard', navItems: gvNavItems },
  [VaiTroHeThong.SinhVien]: { roleLabel: 'Sinh Viên', defaultTitle: 'Dashboard', navItems: svNavItems },
}
