import { VaiTroHeThong } from '../types/auth'

export const ROLE_HOME_PATHS: Record<VaiTroHeThong, string> = {
  [VaiTroHeThong.SinhVien]: '/sinhvien',
  [VaiTroHeThong.GiangVien]: '/giangvien',
  [VaiTroHeThong.Khoa]: '/khoa',
  [VaiTroHeThong.Admin]: '/admin',
}

export function getHomePathByRole(role: VaiTroHeThong): string {
  return ROLE_HOME_PATHS[role] ?? '/login'
}
