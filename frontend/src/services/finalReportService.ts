import { api } from './api'

// ===== Báo cáo cuối kỳ =====

export type FinalReportStatus = 'ChuaNop' | 'ChoGVHDDuyet' | 'CanSua' | 'DaDuyet'

export const FINAL_REPORT_STATUS: Record<FinalReportStatus, { label: string; chip: string }> = {
  ChuaNop: { label: 'Chưa nộp', chip: 'bg-slate-200 text-slate-800' },
  ChoGVHDDuyet: { label: 'Chờ GVHD duyệt', chip: 'bg-amber-100 text-amber-900' },
  CanSua: { label: 'Cần nộp lại', chip: 'bg-rose-100 text-rose-800' },
  DaDuyet: { label: 'GVHD đã duyệt', chip: 'bg-emerald-100 text-emerald-800' },
}

export type FinalFileInfo = { tenFile: string; kichThuoc: number }
export type FinalLink = { url: string; nhan: string | null }

export type FinalVersion = {
  phienBan: number
  maBaoCao: number
  maSourceCode: number | null
  baoCao: FinalFileInfo
  coBanGoc: boolean
  sourceZip: FinalFileInfo | null
  lienKet: FinalLink[]
  moTaLienKet: string | null
  ngayNop: string
  nguoiNop: string
  nopMuon: boolean
  duyetGVHD: { ketQua: 'Duyet' | 'YeuCauSua'; nhanXet: string | null; nguoiDuyet: string; thoiGian: string } | null
}

export type FinalReportView = {
  tinhHuong: 'NoGroup' | 'NoTopic' | 'Ready'
  maDeTai: number | null
  tenDeTai: string | null
  trangThaiDeTai: string
  trangThai: FinalReportStatus
  laNhomTruong: boolean
  coTheNop: boolean
  lyDoKhongNop: string | null
  moNop: string | null
  hanNop: string | null
  daGiaHanNop: boolean
  soLanDaNop: number
  soLanToiDa: number
  coTheDuyet: boolean
  coTheYeuCauNopLai: boolean
  phienBans: FinalVersion[]
}

export const FINAL_MAX_REPORT_BYTES = 20 * 1024 * 1024
export const FINAL_MAX_ZIP_BYTES = 50 * 1024 * 1024
export const FINAL_MAX_PROJECT_BYTES = 25 * 1024 * 1024
export const FINAL_MAX_LINKS = 5
export const FINAL_MAX_NOTE = 1000
export const FINAL_MAX_COMMENT = 2000
export const FINAL_MAX_REVIEW = 4000

// ===== Tài liệu dự án =====

export type ProjectDocument = {
  maTaiLieu: number
  phienBan: number
  tieuDe: string
  moTa: string | null
  laTep: boolean
  tep: FinalFileInfo | null
  lienKet: FinalLink[]
  moTaLienKet: string | null
  ngayNop: string
  nguoiNop: string
  soBinhLuan: number
}

export type ProjectDocumentsView = {
  maDeTai: number
  tenDeTai: string
  trangThaiDeTai: string
  coTheNop: boolean
  lyDoKhongNop: string | null
  taiLieus: ProjectDocument[]
}

// ===== Bình luận =====

export type DocumentComment = {
  maBinhLuan: number
  maBinhLuanCha: number | null
  maNguoiViet: number
  nguoiViet: string
  noiDung: string
  ngayTao: string
  daAn: boolean
  lyDoAn: string | null
}

export type DocumentCommentsView = {
  maTaiLieu: number
  loaiTaiLieu: string
  phienBan: number
  coTheBinhLuan: boolean
  coTheAn: boolean
  binhLuans: DocumentComment[]
}

// ===== Chấm điểm =====

export type ScoreView = {
  loai: string
  diemSo: number | null
  nhanXet: string | null
  daChot: boolean
  thoiGianNhap: string | null
  thoiGianChot: string | null
  nguoiCham: string | null
}

export type GradingView = {
  maDeTai: number
  tenDeTai: string
  trangThaiDeTai: string
  trangThaiBaoCao: FinalReportStatus
  vai: 'GVHD' | 'GVPB' | 'Khoa' | 'Admin'
  coTheCham: boolean
  lyDoKhongCham: string | null
  hanCham: string | null
  daGiaHanCham: boolean
  gvhdDaChot: boolean
  gvpbDaChot: boolean
  gvhd: string | null
  gvpb: string | null
  diemCuaToi: ScoreView | null
  diemGVHD: ScoreView | null
  diemGVPB: ScoreView | null
}

export type GradingListItem = {
  maDeTai: number
  tenDeTai: string
  truongNhom: string
  trangThaiDeTai: string
  trangThaiBaoCao: FinalReportStatus
  hanCham: string | null
  daGiaHan: boolean
  trangThaiDiem: 'ChuaCham' | 'LuuNhap' | 'DaChot'
  diemCuaToi: number | null
  gvhdDaChot: boolean
  gvpbDaChot: boolean
  coTheCham: boolean
}

export const SCORE_STATE: Record<GradingListItem['trangThaiDiem'], { label: string; chip: string }> = {
  ChuaCham: { label: 'Chưa chấm', chip: 'bg-slate-200 text-slate-800' },
  LuuNhap: { label: 'Đã lưu nháp', chip: 'bg-amber-100 text-amber-900' },
  DaChot: { label: 'Đã chốt', chip: 'bg-emerald-100 text-emerald-800' },
}

// ===== Khoa =====

export type FinalReviewerItem = {
  maDeTai: number
  tenDeTai: string
  trangThaiDeTai: string
  truongNhom: string
  gvhd: string
  maGVHD: number
  maGVPB: number | null
  gvpb: string | null
  giaiDoanGVPB: 'PhanBienDeCuong' | 'ChamBaoCao' | null
  diemGVPBDaChot: boolean
  coTheDoi: boolean
}

export type EligibilityItem = {
  maDeTai: number
  tenDeTai: string
  truongNhom: string
  gvhd: string
  gvpb: string | null
  trangThaiDeTai: string
  trangThaiBaoCao: FinalReportStatus
  soLanNop: number
  soLanToiDa: number
  nopMuon: boolean
  hanNop: string | null
  giaHanNop: boolean
  hanChamGVHD: string | null
  giaHanChamGVHD: boolean
  hanChamGVPB: string | null
  giaHanChamGVPB: boolean
  trangThaiDiemGVHD: 'ChuaCham' | 'LuuNhap' | 'DaChot'
  trangThaiDiemGVPB: 'ChuaCham' | 'LuuNhap' | 'DaChot'
  diemGVHD: number | null
  diemGVPB: number | null
  quaHanNop: boolean
  quaHanCham: boolean
  coTheGiaHan: boolean
  coTheKhongDuDieuKien: boolean
  duDieuKien: boolean
  /** Đã đủ hai điểm chốt, đề tài chờ Khoa duyệt cho bảo vệ (không tự chuyển). */
  choKhoaDuyet: boolean
  /** |điểm GVHD − điểm GVPB|; chỉ Khoa thấy, chỉ có khi đã đủ hai điểm. */
  doLech: number | null
  /** Độ lệch lớn hơn ngưỡng của đợt. */
  vuotNguong: boolean
  /** Đối chiếu hai điểm với điểm đạt và ngưỡng lệch của đợt; chỉ Khoa thấy, chỉ khi đã đủ hai điểm. */
  ketLuan: FinalVerdict | null
  /** Khoa phải ghi lý do khi duyệt (bất đồng kết luận hoặc lệch lớn). */
  canLyDo: boolean
  /** false khi cùng không đạt: chỉ còn mở khóa chấm lại hoặc không đủ điều kiện. */
  coTheDuyet: boolean
  coTheMoKhoa: boolean
}

export type FinalVerdict = 'DongThuan' | 'LechLon' | 'BatDongKetLuan' | 'CungKhongDat'

export const FINAL_VERDICT: Record<FinalVerdict, { label: string; hint: string; chip: string }> = {
  DongThuan: { label: 'Đồng thuận', hint: 'Cả hai điểm đạt và lệch trong ngưỡng.', chip: 'bg-emerald-100 text-emerald-800' },
  LechLon: { label: 'Lệch lớn', hint: 'Cả hai điểm đạt nhưng lệch vượt ngưỡng: duyệt cần lý do.', chip: 'bg-amber-100 text-amber-900' },
  BatDongKetLuan: { label: 'Bất đồng kết luận', hint: 'Một người đạt, một người không đạt: duyệt cần lý do.', chip: 'bg-amber-100 text-amber-900' },
  CungKhongDat: { label: 'Cùng không đạt', hint: 'Cả hai điểm dưới điểm đạt: không duyệt được, chỉ mở khóa chấm lại hoặc xác định không đủ điều kiện.', chip: 'bg-rose-100 text-rose-800' },
}

export type EligibilityPage = {
  maDot: number
  nguongChenhLech: number
  diemDat: number
  tongHop: { tong: number; chuaNop: number; choDuyet: number; choCham: number; choKhoaDuyet: number; duDieuKien: number; khongDuDieuKien: number; quaHan: number }
  items: EligibilityItem[]
}

export type ScoreType = 'DiemGVHD' | 'DiemGVPB'

export type ExtendMilestone = 'BaoCaoCuoiKy' | 'ChamGVHD' | 'ChamGVPB'

type DownloadKind = 'bao-cao' | 'ban-goc'

const ROOT = '/final-reports'

/** Mở file qua API (cần token): PDF mở ở tab mới, file khác lưu về máy. */
async function openFile(documentId: number, fileName: string, kind?: DownloadKind) {
  const response = await api.get<Blob>(`${ROOT}/documents/${documentId}/file`, { params: { kind }, responseType: 'blob' })
  const url = URL.createObjectURL(response.data)
  if (/\.pdf$/i.test(fileName) && kind !== 'ban-goc') window.open(url, '_blank', 'noopener')
  else {
    const link = document.createElement('a')
    link.href = url
    link.download = fileName
    link.click()
  }
  setTimeout(() => URL.revokeObjectURL(url), 60_000)
}

export const finalReportService = {
  // Báo cáo cuối kỳ
  mine: async () => (await api.get<FinalReportView>(`${ROOT}/mine`)).data,
  view: async (topicId: number) => (await api.get<FinalReportView>(`${ROOT}/topics/${topicId}`)).data,
  submit: async (topicId: number, report: File, sourceZip: File | null, links: FinalLink[], linkSnapshot: string) => {
    const form = new FormData()
    form.append('file', report)
    if (sourceZip) form.append('sourceCode', sourceZip)
    if (links.length > 0) {
      form.append('links', JSON.stringify(links))
      form.append('linkSnapshot', linkSnapshot)
    }
    return (await api.post<FinalReportView>(`${ROOT}/topics/${topicId}/submit`, form, { headers: { 'Content-Type': 'multipart/form-data' } })).data
  },
  review: async (topicId: number, ketQua: 'Duyet' | 'YeuCauSua', nhanXet: string) =>
    (await api.post<{ maDeTai: number; trangThaiBaoCao: FinalReportStatus; trangThaiDeTai: string }>(`${ROOT}/topics/${topicId}/review`, { ketQua, nhanXet })).data,
  openReport: (version: FinalVersion, kind: DownloadKind) =>
    openFile(version.maBaoCao, kind === 'ban-goc' ? version.baoCao.tenFile.replace(/\.pdf$/i, '.docx') : version.baoCao.tenFile, kind),
  openSourceZip: (version: FinalVersion) =>
    version.maSourceCode && version.sourceZip ? openFile(version.maSourceCode, version.sourceZip.tenFile) : Promise.resolve(),

  // Tài liệu dự án
  projectDocuments: async (topicId: number) => (await api.get<ProjectDocumentsView>(`${ROOT}/topics/${topicId}/project-documents`)).data,
  addProjectDocument: async (
    topicId: number, input: { tieuDe: string; moTa: string; tep: File | null; lienKet: FinalLink[]; moTaLienKet: string },
  ) => {
    const form = new FormData()
    form.append('title', input.tieuDe)
    if (input.moTa) form.append('description', input.moTa)
    if (input.tep) form.append('file', input.tep)
    if (input.lienKet.length > 0) {
      form.append('links', JSON.stringify(input.lienKet))
      form.append('linkSnapshot', input.moTaLienKet)
    }
    return (await api.post<ProjectDocumentsView>(`${ROOT}/topics/${topicId}/project-documents`, form, { headers: { 'Content-Type': 'multipart/form-data' } })).data
  },
  openProjectDocument: (doc: ProjectDocument) => (doc.tep ? openFile(doc.maTaiLieu, doc.tep.tenFile) : Promise.resolve()),

  // Bình luận
  comments: async (documentId: number) => (await api.get<DocumentCommentsView>(`${ROOT}/documents/${documentId}/comments`)).data,
  addComment: async (documentId: number, noiDung: string, maBinhLuanCha: number | null) =>
    (await api.post<DocumentCommentsView>(`${ROOT}/documents/${documentId}/comments`, { noiDung, maBinhLuanCha })).data,
  hideComment: async (commentId: number, lyDo: string) =>
    (await api.post<DocumentCommentsView>(`${ROOT}/comments/${commentId}/hide`, { lyDo })).data,

  // Chấm điểm
  supervisorList: async () => (await api.get<GradingListItem[]>(`${ROOT}/grading/supervisor`)).data,
  reviewerList: async () => (await api.get<GradingListItem[]>(`${ROOT}/grading/reviewer`)).data,
  grading: async (topicId: number) => (await api.get<GradingView>(`${ROOT}/topics/${topicId}/grading`)).data,
  saveScore: async (topicId: number, diemSo: number, nhanXet: string, chot: boolean) =>
    (await api.put<{ view: GradingView; choKhoaDuyet: boolean }>(`${ROOT}/topics/${topicId}/grading`, { diemSo, nhanXet, chot })).data,

  // Khoa
  reviewerAssignments: async (roundId?: number) =>
    (await api.get<FinalReviewerItem[]>(`${ROOT}/faculty/reviewer-assignments`, { params: { roundId } })).data,
  assignReviewer: async (topicId: number, maGiangVien: number, lyDo: string) =>
    (await api.post(`${ROOT}/faculty/topics/${topicId}/assign-reviewer`, { maGiangVien, lyDo })).data,
  eligibility: async (roundId: number) => (await api.get<EligibilityPage>(`${ROOT}/faculty/eligibility`, { params: { roundId } })).data,
  extend: async (topicId: number, moc: ExtendMilestone, hanMoi: string, lyDo: string) =>
    (await api.post(`${ROOT}/faculty/topics/${topicId}/extend`, { moc, hanMoi, lyDo })).data,
  declareIneligible: async (topicId: number, lyDo: string) =>
    (await api.post(`${ROOT}/faculty/topics/${topicId}/declare-ineligible`, { lyDo })).data,
  approveDefense: async (topicId: number, lyDo: string) =>
    (await api.post(`${ROOT}/faculty/topics/${topicId}/approve-defense`, { lyDo })).data,
  reopenScore: async (topicId: number, loai: ScoreType, lyDo: string) =>
    (await api.post<{ canGradeNow: boolean; message: string }>(`${ROOT}/faculty/topics/${topicId}/reopen-score`, { loai, lyDo })).data,
}
