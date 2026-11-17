import { api } from './api'

export type MidtermStatus = 'ChuaNop' | 'ChoDuyet' | 'CanSua' | 'DaDuyet' | 'KhongYeuCau'

export const MIDTERM_STATUS: Record<MidtermStatus, { label: string; chip: string }> = {
  ChuaNop: { label: 'Chưa nộp', chip: 'bg-slate-200 text-slate-800' },
  ChoDuyet: { label: 'Chờ duyệt', chip: 'bg-amber-100 text-amber-900' },
  CanSua: { label: 'Cần sửa', chip: 'bg-rose-100 text-rose-800' },
  DaDuyet: { label: 'Đã duyệt', chip: 'bg-emerald-100 text-emerald-800' },
  KhongYeuCau: { label: 'Không yêu cầu', chip: 'bg-slate-100 text-slate-600' },
}

export type MidtermLink = { url: string; nhan: string | null }

export type MidtermVersion = {
  maTaiLieu: number
  phienBan: number
  baoCao: { tenFile: string; kichThuoc: number; loaiGoc: string; coBanGoc: boolean }
  sourceCode: { tenFile: string; kichThuoc: number } | null
  lienKet: MidtermLink[]
  ngayNop: string
  nguoiNop: string
  nopMuon: boolean
  duyetGVHD: { ketQua: 'Duyet' | 'YeuCauSua'; nhanXet: string | null; nguoiDuyet: string; thoiGian: string } | null
}

export type MidtermView = {
  tinhHuong: 'NoGroup' | 'NoTopic' | 'Ready'
  maDeTai: number | null
  tenDeTai: string | null
  daBat: boolean
  trangThai: MidtermStatus
  laNhomTruong: boolean
  coTheNop: boolean
  lyDoKhongNop: string | null
  moNop: string | null
  hanNop: string | null
  soLanDaNop: number
  soLanToiDa: number
  phienBans: MidtermVersion[]
}

export type MidtermSupervisorItem = {
  maDeTai: number
  tenDeTai: string
  truongNhom: string
  trangThai: MidtermStatus
  soLanNop: number
  ngayNopMoiNhat: string | null
  nopMuon: boolean
}

export const MIDTERM_MAX_REPORT_BYTES = 20 * 1024 * 1024
export const MIDTERM_MAX_ZIP_BYTES = 50 * 1024 * 1024
export const MIDTERM_MAX_LINKS = 5
export const MIDTERM_MAX_COMMENT = 4000

/** Kiểm tra liên kết giống backend: chỉ https, không kèm tài khoản, không dùng địa chỉ IP hay tên nội bộ. */
export function validateMidtermLink(value: string): string | null {
  const text = value.trim()
  if (!text) return 'Liên kết không được để trống.'
  if (text.length > 500) return 'Liên kết không quá 500 ký tự.'
  let url: URL
  try { url = new URL(text) } catch { return 'Liên kết không hợp lệ.' }
  if (url.protocol !== 'https:') return 'Chỉ nhận liên kết https.'
  if (url.username || url.password) return 'Liên kết không được kèm tên đăng nhập hoặc mật khẩu.'
  if (url.port) return 'Liên kết phải dùng cổng mặc định.'
  const host = url.hostname.toLowerCase().replace(/\.$/, '')
  if (/^\d+\.\d+\.\d+\.\d+$/.test(host) || host.includes(':') || host.startsWith('[')) return 'Liên kết không được dùng địa chỉ IP.'
  if (!host.includes('.') || host === 'localhost' || /\.(localhost|local|internal|lan|home)$/.test(host)) return 'Liên kết phải là tên miền công khai.'
  return null
}

type DownloadKind = 'bao-cao' | 'ban-goc' | 'source'

export const midtermService = {
  mine: async () => (await api.get<MidtermView>('/midterm/mine')).data,
  view: async (topicId: number) => (await api.get<MidtermView>(`/midterm/topics/${topicId}`)).data,
  supervisorTopics: async () => (await api.get<MidtermSupervisorItem[]>('/midterm/supervisor/topics')).data,
  submit: async (topicId: number, report: File, sourceCode: File | null, links: MidtermLink[]) => {
    const form = new FormData()
    form.append('file', report)
    if (sourceCode) form.append('sourceCode', sourceCode)
    if (links.length > 0) form.append('links', JSON.stringify(links))
    return (await api.post<MidtermView>(`/midterm/topics/${topicId}/submit`, form, {
      headers: { 'Content-Type': 'multipart/form-data' },
    })).data
  },
  review: async (topicId: number, ketQua: 'Duyet' | 'YeuCauSua', nhanXet: string) =>
    (await api.post<{ maDeTai: number; trangThai: MidtermStatus }>(`/midterm/topics/${topicId}/review`, { ketQua, nhanXet })).data,
  /** Tải file qua API (cần token): báo cáo PDF mở ở tab mới, bản gốc và source code lưu về máy. */
  open: async (version: MidtermVersion, kind: DownloadKind) => {
    const response = await api.get<Blob>(`/midterm/documents/${version.maTaiLieu}/file`, { params: { kind }, responseType: 'blob' })
    const url = URL.createObjectURL(response.data)
    if (kind === 'bao-cao') window.open(url, '_blank', 'noopener')
    else {
      const link = document.createElement('a')
      link.href = url
      link.download = kind === 'source' ? (version.sourceCode?.tenFile ?? 'source.zip') : version.baoCao.tenFile
      link.click()
    }
    setTimeout(() => URL.revokeObjectURL(url), 60_000)
  },
}
