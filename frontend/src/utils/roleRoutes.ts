import { VaiTroHeThong } from '../types/auth'

export const ROLE_HOME_PATHS: Record<VaiTroHeThong, string> = {
  [VaiTroHeThong.SinhVien]: '/SinhVien',
  [VaiTroHeThong.GiangVien]: '/GiangVien',
  [VaiTroHeThong.Khoa]: '/Khoa',
  [VaiTroHeThong.Admin]: '/Admin',
}

export function getHomePathByRole(role: VaiTroHeThong): string {
  return ROLE_HOME_PATHS[role] ?? '/login'
}
