import { api } from './api'

export type OutlineVersion = {
  maTaiLieu: number
  phienBan: number
  tenFile: string
  kichThuoc: number
  loaiGoc: string
  coBanGoc: boolean
  ngayNop: string
  nguoiNop: string
  nopMuon: boolean
  lienKet?: string | null
}
export type OutlineReturn = { buoc: string; ketQua: string; nhanXet: string | null; thoiGian: string }
export type OutlineView = {
  tinhHuong: 'NoGroup' | 'NoTopic' | 'Ready'
  maDeTai: number | null
  tenDeTai: string | null
  trangThai: string | null
  laChuNhiem: boolean
  coTheNop: boolean
  lyDoKhongNop: string | null
  hanNop: string | null
  traVe: OutlineReturn | null
  phienBans: OutlineVersion[]
}

export type OutlinePending = {
  maDeTai: number
  tenDeTai: string
  truongNhom: string
  thanhVien: string[]
  phienBan: number
  ngayNop: string
  nopMuon: boolean
  lanNopLai: number
}
export type OutlineReviewResult = { maDeTai: number; trangThai: string }

export type OutlineAssignment = {
  maDeTai: number
  tenDeTai: string
  trangThai: string
  truongNhom: string
  gvhd: string
  maGVHD: number
  maGVPB: number | null
  gvpb: string | null
  phienBan: number
  ngayNop: string
}
export type ReviewerCandidate = { maGiangVien: number; maSo: string; hoTen: string; dangPhanBien: number }
export type ReviewerPending = {
  maDeTai: number
  tenDeTai: string
  truongNhom: string
  thanhVien: string[]
  phienBan: number
  ngayNop: string
  nopMuon: boolean
  soVongDaSua: number
  soVongToiDa: number
  daNopLai: boolean
}
export type FacultyReviewEntry = { soVong: number; ketQua: string; nhanXet: string | null; nguoiPhanBien: string; thoiGian: string }
export type FacultyOutlineItem = {
  maDeTai: number
  tenDeTai: string
  truongNhom: string
  gvhd: string
  gvpb: string | null
  ketQuaGVPB: string
  nhanXetGVPB: string | null
  ngayPhanBien: string
  soVongDaSua: number
  soVongToiDa: number
  bienBans: OutlineVersion[]
  lichSuPhanBien: FacultyReviewEntry[]
  daChoNopLaiMotLan: boolean
}
export type ExecutionItem = {
  maDeTai: number
  tenDeTai: string
  truongNhom: string
  gvhd: string
  ngayDeCuongDat: string | null
  ngayCNDTXacNhan: string | null
  ngayGVHDXacNhan: string | null
  moXacNhan: string | null
  hanXacNhan: string | null
  vaiTroCuaToi: 'ChuNhiem' | 'GVHD' | null
  coTheXacNhan: boolean
  lyDoKhongXacNhan: string | null
  trangThai: string
}
export type ReviewerResult = 'Dat' | 'YeuCauSua' | 'KhongDat'
export type FacultyDecision = ReviewerResult | 'NopLaiMotLan'
export type ReviewerReviewResult = { maDeTai: number; trangThai: string; biEpKhongDat: boolean }

export const OUTLINE_MAX_BYTES = 20 * 1024 * 1024
export const OUTLINE_MAX_COMMENT = 4000

export const outlineService = {
  mine: async () => (await api.get<OutlineView>('/outlines/mine')).data,
  view: async (topicId: number) => (await api.get<OutlineView>(`/outlines/topics/${topicId}`)).data,
  pending: async () => (await api.get<OutlinePending[]>('/outlines/supervisor/pending')).data,
  supervisorReview: async (topicId: number, dat: boolean, nhanXet: string) =>
    (await api.post<OutlineReviewResult>(`/outlines/topics/${topicId}/supervisor-review`, { dat, nhanXet })).data,
  assignments: async () => (await api.get<OutlineAssignment[]>('/outlines/faculty/assignments')).data,
  candidates: async (topicId: number) => (await api.get<ReviewerCandidate[]>(`/outlines/topics/${topicId}/reviewer-candidates`)).data,
  assign: async (topicId: number, maGiangVien: number, lyDo: string) => {
    await api.post(`/outlines/topics/${topicId}/assign-reviewer`, { maGiangVien, lyDo })
  },
  facultyResults: async () => (await api.get<FacultyOutlineItem[]>('/outlines/faculty/results')).data,
  facultyConfirm: async (topicId: number, ketQua: FacultyDecision, nhanXet: string) =>
    (await api.post<{ maDeTai: number; trangThai: string }>(`/outlines/topics/${topicId}/faculty-confirm`, { ketQua, nhanXet })).data,
  executionMine: async () => (await api.get<ExecutionItem[]>('/outlines/execution/mine')).data,
  executionSupervisor: async () => (await api.get<ExecutionItem[]>('/outlines/execution/supervisor')).data,
  facultyExecutions: async () => (await api.get<ExecutionItem[]>('/outlines/faculty/executions')).data,
  confirmExecution: async (topicId: number) =>
    (await api.post<{ maDeTai: number; trangThai: string; batDauThucHien: boolean }>(`/outlines/topics/${topicId}/confirm-execution`)).data,
  remindExecution: async (topicId: number) =>
    (await api.post<{ soNguoiDuocNhac: number }>(`/outlines/topics/${topicId}/remind-execution`)).data,
  reviewerPending: async () => (await api.get<ReviewerPending[]>('/outlines/reviewer/pending')).data,
  reviewerReview: async (topicId: number, ketQua: ReviewerResult, nhanXet: string, bienBan: File | null) => {
    const form = new FormData()
    form.append('ketQua', ketQua)
    form.append('nhanXet', nhanXet)
    if (bienBan) form.append('file', bienBan)
    return (await api.post<ReviewerReviewResult>(`/outlines/topics/${topicId}/reviewer-review`, form, {
      headers: { 'Content-Type': 'multipart/form-data' },
    })).data
  },
  submitLink: async (topicId: number, url: string) =>
    (await api.post<OutlineView>(`/outlines/topics/${topicId}/submit-link`, { url })).data,
  submit: async (topicId: number, file: File) => {
    const form = new FormData()
    form.append('file', file)
    return (await api.post<OutlineView>(`/outlines/topics/${topicId}/submit`, form, {
      headers: { 'Content-Type': 'multipart/form-data' },
    })).data
  },
  /** Tải file qua API (cần token), mở bản PDF ở tab mới hoặc lưu bản gốc về máy. */
  open: async (version: OutlineVersion, original: boolean) => {
    if (version.lienKet) {
      if (original) throw new Error('Liên kết bên ngoài không có file gốc lưu trên hệ thống.')
      const external = new URL(version.lienKet)
      if (external.protocol !== 'https:' || !['drive.google.com', 'docs.google.com', 'github.com', 'www.github.com',
        'gitlab.com', 'www.gitlab.com', 'bitbucket.org', 'www.bitbucket.org'].includes(external.hostname))
        throw new Error('Liên kết đề cương không hợp lệ.')
      window.open(external.href, '_blank', 'noopener,noreferrer')
      return
    }
    const response = await api.get<Blob>(`/outlines/documents/${version.maTaiLieu}/file`, {
      params: { original },
      responseType: 'blob',
    })
    const url = URL.createObjectURL(response.data)
    if (original) {
      const link = document.createElement('a')
      link.href = url
      link.download = version.tenFile
      link.click()
    } else window.open(url, '_blank', 'noopener')
    setTimeout(() => URL.revokeObjectURL(url), 60_000)
  },
}
