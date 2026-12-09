// Giá trị số khớp với enum VaiTroHeThong phía backend (chưa có JsonStringEnumConverter).
export const VaiTroHeThong = {
  SinhVien: 0,
  GiangVien: 1,
  Khoa: 2,
  Admin: 3,
} as const

export type VaiTroHeThong = (typeof VaiTroHeThong)[keyof typeof VaiTroHeThong]

export type LoginRequest = {
  idNumber: string
  password: string
}

export type LoginResponse = {
  userId: number
  fullName: string
  email: string
  khoa: string | null
  role: VaiTroHeThong
  redirectUrl: string
  accessToken: string
  expiresAt: string
  phaiDoiMatKhau?: boolean
}

export type ChangePasswordRequest = {
  matKhauHienTai: string
  matKhauMoi: string
}
