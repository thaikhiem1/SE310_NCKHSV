import { api } from './api'

export type Account = { maNguoiDung: number; maSo: string; hoTen: string; email: string; khoa: string | null; vaiTroHeThong: string; daKhoa: boolean; ngayTao: string }
export type AccountPayload = { maSo?: string; hoTen: string; email: string; khoa: string | null; vaiTroHeThong: number; daKhoa?: boolean; password?: string }
export type AssignmentData = {
  lecturer: { maVaiTro: number; maDeTai: number; maDot: number; tenDeTai: string; maGiangVien: number; hoTen: string; role: string; stage: string; ngayPhanCong: string; ngayKetThuc: string | null }[]
  councils: { maHoiDong: number; maDot: number; maGiangVien: number; hoTen: string; role: string; tenHoiDong: string }[]
}

export const adminAccountsService = {
  async list(search: string, role: string, page: number) {
    const { data } = await api.get<{ items: Account[]; total: number; page: number; pageSize: number }>('/admin/accounts', { params: { search, role, page, pageSize: 20 } })
    return data
  },
  async create(payload: AccountPayload) { await api.post('/admin/accounts', payload) },
  async update(id: number, payload: AccountPayload) { await api.put(`/admin/accounts/${id}`, payload) },
  async resetPassword(id: number, password: string) { await api.post(`/admin/accounts/${id}/reset-password`, { password }) },
  async remove(id: number) { await api.delete(`/admin/accounts/${id}`) },
  async assignments(roundId?: number) {
    const { data } = await api.get<AssignmentData>('/admin/business-assignments', { params: roundId ? { roundId } : {} })
    return data
  },
}
