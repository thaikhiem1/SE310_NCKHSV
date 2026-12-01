import { api } from './api'

export type CompletionTopic = { maDeTai: number; maDot: number; tenDeTai: string; trangThai: string; daLuuTru: boolean }
export type CompletionDocument = { maTaiLieu: number; loaiTaiLieu: string; phienBan: number; ngayNop: string }
export type DossierDocument = { maTaiLieu: number; loaiHoSo: string; trangThaiKiemTra: string; phienBan: number; ngayNop: string; snapshot: string | null }
export type Output = { maSanPham: number; tenSanPham: string; loaiSanPham: string; moTa: string | null; maTaiLieu: number | null; ngayKhaiBao: string; minhChung: string | null }
export type Dossier = { maHoSo: number; lanNop: number; trangThai: string; hanNop: string; hanNopMoi: string | null; soLanGiaHan: number; tomTatKetQua: string | null; ghiChu: string | null; ngayXacNhanGVHD: string | null; ngayKiemTraKhoa: string | null; ngayTao: string; taiLieu: DossierDocument[]; sanPham: Output[] }
export type CompletionDetail = Omit<CompletionTopic, 'maDot'> & {
  required: string[]; history: Dossier[] | null; documents: CompletionDocument[] | null; missing: string[]; score: number | null;
  acceptance: { maNghiemThu: number; ketQua: string; lyDoKhongDat: string | null; nhanXet: string | null; ngayChot: string | null; maBienBan: number | null }[];
  certificates: { soHieu: string; ngayCap: string; maTaiLieu: number | null }[] | null;
  gate: { finalResult: string | null; scoreLocked: boolean; appealPending: boolean; appealDeadline: string | null; correctionPending: boolean };
  archiveInfo: Record<string, Record<string, string | number | boolean | null>[]> | null;
  actions: { returnForSupplement: boolean; failOverdue: boolean; submit: boolean; supervisor: boolean; review: boolean; extend: boolean; accept: boolean; complete: boolean };
}
export type Ban = { maCam: number; maSinhVien: number; hoTen: string; maSo: string; maDeTai: number; tenDeTai: string; dotPhatSinh: string; dotBatDau: string | null; soDotBiCam: number; trangThai: string; lyDoMienTru: string | null; ngayMienTru: string | null }
export type ArchiveIndex = { linhVuc: string; tuKhoa: string; ngayCapNhat: string }
export function outputEvidence(value: string | null): { loaiHoSo?: string; maTaiLieu?: number } {
  try { const item = value ? JSON.parse(value) : null; return item && typeof item === 'object' ? item : {} } catch { return {} }
}
const root = '/completion'
async function getBlob(path: string) {
  try { return await api.get<Blob>(path, { responseType: 'blob' }) }
  catch (error: unknown) {
    const response = (error as { response?: { data?: unknown } })?.response
    if (response?.data instanceof Blob && response.data.type.includes('json')) {
      let message: string | undefined
      try { message = (JSON.parse(await response.data.text()) as { message?: string }).message } catch { /* retain original error */ }
      if (message) throw new Error(message)
    }
    throw error
  }
}
export const completionService = {
  archiveIndex: async (id: number) => (await api.get<{ metadata: ArchiveIndex | null }>(`${root}/archive-index/${id}`)).data.metadata,
  saveArchiveIndex: async (id: number, linhVuc: string, tuKhoa: string, lyDo: string) => { await api.put(`${root}/archive-index/${id}`, { linhVuc, tuKhoa, lyDo }) },
  deleteArchiveIndex: async (id: number, lyDo: string) => { await api.delete(`${root}/archive-index/${id}`, { params: { lyDo } }) },
  topics: async (roundId?: number) => (await api.get<CompletionTopic[]>(`${root}/topics`, { params: { roundId } })).data,
  archiveDetail: async (id: number) => (await api.get<CompletionDetail>(`${root}/archive/${id}/detail`)).data,
  detail: async (id: number) => (await api.get<CompletionDetail>(`${root}/topics/${id}`)).data,
  submit: async (id: number, form: FormData) => { await api.post(`${root}/topics/${id}/submit`, form, { headers: { 'Content-Type': 'multipart/form-data' } }) },
  decide: async (id: number, action: 'supervisor-review' | 'faculty-review' | 'accept' | 'return-for-supplement' | 'fail-overdue', maHoSo: number, chapNhan: boolean, lyDo: string) => { await api.post(`${root}/topics/${id}/${action}`, { maHoSo, chapNhan, lyDo }) },
  extend: async (id: number, maHoSo: number, hanMoi: string, lyDo: string) => { await api.post(`${root}/topics/${id}/extend`, { maHoSo, hanMoi, lyDo }) },
  complete: async (id: number) => { await api.post(`${root}/topics/${id}/complete`) },
  bans: async () => (await api.get<Ban[]>(`${root}/bans`)).data,
  exempt: async (id: number, lyDo: string) => { await api.post(`${root}/bans/${id}/exempt`, { lyDo }) },
  exportArchive: async (id: number) => {
    const response = await getBlob(`${root}/topics/${id}/export`)
    const url = URL.createObjectURL(response.data); const a = document.createElement('a'); a.href = url; a.download = `ho-so-${id}.zip`; a.click(); setTimeout(() => URL.revokeObjectURL(url), 1000)
  },
  download: async (id: number, doc: number) => {
    const response = await getBlob(`${root}/topics/${id}/documents/${doc}`)
    if (response.data.type.includes('application/json')) {
      const body = JSON.parse(await response.data.text()) as { url: string }
      const link = new URL(body.url)
      if (!['http:', 'https:'].includes(link.protocol)) throw new Error('Liên kết không hợp lệ.')
      const a = document.createElement('a'); a.href = link.href; a.target = '_blank'; a.rel = 'noopener noreferrer'; a.click(); return
    }
    const disposition = String(response.headers['content-disposition'] ?? '')
    const encoded = /filename\*=UTF-8''([^;]+)/i.exec(disposition)?.[1]
    const filename = encoded ? decodeURIComponent(encoded) : /filename="?([^";]+)/i.exec(disposition)?.[1] ?? `tai-lieu-${doc}`
    const url = URL.createObjectURL(response.data); const a = document.createElement('a'); a.href = url; a.download = filename; a.click(); setTimeout(() => URL.revokeObjectURL(url), 1000)
  },
}
