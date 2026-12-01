import { api } from './api'

export type RoundOption = { maDot: number; tenDot: string; trangThai: string }
export type ProgressItem = {
  maDeTai: number; tenDeTai: string; trangThai: string;
  tongCongViec: number; hoanThanh: number; treHan: number; coBaoCaoGiuaKy: boolean
}
export type ProgressResponse = { roundId: number; midtermEnabled: boolean; limited: boolean; items: ProgressItem[] }
export type EligibilityItem = { maDeTai: number; tenDeTai: string; trangThai: string;
  coBaoCaoCuoiKy: boolean; soTaiLieu: number; dieuKien: string }
export type EligibilityResponse = { roundId: number; scoringConnected: boolean;
  explanation: string; limited: boolean; items: EligibilityItem[] }
export type AcceptanceItem = { maDeTai: number; tenDeTai: string; trangThai: string; daLuuTru: boolean;
  ngayLuuTru: string | null; soTaiLieu: number; soLanNghiemThu: number; ketQuaGanNhat: string | null }
export type AcceptanceResponse = { roundId: number; limited: boolean;
  dossierWorkflowReady: boolean; explanation: string; items: AcceptanceItem[] }
export type CommitteeMember = { maHoiDong: number; maGiangVien: number; hoTen: string; maSo: string; vaiTro: string }
export type Committee = { maHoiDong: number; maDot: number; tenHoiDong: string; trangThai: string;
  ngayTao: string; thanhVien: CommitteeMember[] }
export type LecturerOption = { maNguoiDung: number; maSo: string; hoTen: string }
export type DefenseCandidate = { maDeTai: number; tenDeTai: string }
export type DefenseSchedule = { maLich: number; maHoiDong: number; tenHoiDong: string; maDeTai: number;
  tenDeTai: string; phongBaoVe: string; thoiGianBatDau: string; thoiGianKetThuc: string;
  trangThaiLich: string; trangThai?: string; lanBaoVe?: number }
export type ScheduleRequest = { maYeuCau: number; maLichBaoVe: number; lyDo: string; hoTen?: string;
  trangThai: string; ngayGui: string; noiDungDeXuat: string | null; ghiChuDuyet: string | null }
export type ArchiveTopic = { maDeTai: number; maDot: number; tenDeTai: string;
  trangThai: string; ngayLuuTru: string | null; soTaiLieu: number; tenDot: string; linhVuc: string | null; tuKhoa: string | null; canViewDetail: boolean }
export type ArchiveResult = { items: ArchiveTopic[]; total: number; page: number; pageSize: number; readonlyArchive: boolean }

export type LecturerCouncilSchedule = { maLich: number; maDeTai: number; tenDeTai: string;
  phongBaoVe: string; thoiGianBatDau: string; thoiGianKetThuc: string;
  trangThaiLich: string; lanBaoVe: number; ngayChotDiem: string | null;
  ketLuan: string | null; ngayXacNhanChinhSua: string | null }
export type LecturerCouncil = { maHoiDong: number; maDot: number; tenHoiDong: string; trangThai: string;
  vaiTroCuaToi: string; thanhVien: { hoTen: string; maSo: string; vaiTro: string }[];
  lich: LecturerCouncilSchedule[] }
export type LecturerCouncilResponse = { items: LecturerCouncil[]; limited: boolean;
  scoringWorkflowReady: boolean; explanation: string }
export type StudentArchiveDocument = { maTaiLieu: number; loaiTaiLieu: string;
  phienBan: number; trangThai: string; ngayNop: string; kieuNguon: string }
export type StudentArchiveItem = { maNhom: number; maDot: number; maDeTai: number;
  tenDeTai: string; trangThai: string; daLuuTru: boolean;
  hasConfiguration: boolean; configurationValid: boolean;
  danhMucHoSoBatBuoc: string[]; taiLieu: StudentArchiveDocument[] }
export type StudentArchiveResponse = { items: StudentArchiveItem[]; limited: boolean;
  dossierWorkflowReady: boolean; productsWorkflowReady: boolean; explanation: string }

const ROOT = '/research-operations'
export const researchOperationsService = {
  rounds: async () => (await api.get<RoundOption[]>(`${ROOT}/rounds`)).data,
  progress: async (roundId: number) => (await api.get<ProgressResponse>(`${ROOT}/faculty/progress`, { params: { roundId } })).data,
  eligibility: async (roundId: number) => (await api.get<EligibilityResponse>(`${ROOT}/faculty/eligibility`, { params: { roundId } })).data,
  acceptance: async (roundId: number) => (await api.get<AcceptanceResponse>(`${ROOT}/faculty/acceptance`, { params: { roundId } })).data,
  lecturers: async () => (await api.get<LecturerOption[]>(`${ROOT}/faculty/lecturers`)).data,
  defenseSettings: async (roundId: number) => (await api.get<{ minimumMembers: number; hasConfiguration: boolean }>(`${ROOT}/defense/settings`, { params: { roundId } })).data,
  committees: async (roundId: number) => (await api.get<Committee[]>(`${ROOT}/defense/committees`, { params: { roundId } })).data,
  schedules: async (roundId: number) => (await api.get<DefenseSchedule[]>(`${ROOT}/defense/schedules`, { params: { roundId } })).data,
  candidates: async (roundId: number) => (await api.get<DefenseCandidate[]>(`${ROOT}/defense/candidates`, { params: { roundId } })).data,
  createCommittee: async (payload: { maDot: number; tenHoiDong: string; thanhVien: { maGiangVien: number; loaiVaiTro: string }[] }) =>
    (await api.post(`${ROOT}/defense/committees`, payload)).data,
  draftSchedule: async (payload: { maHoiDong: number; maDeTai: number; phongBaoVe: string;
    thoiGianBatDau: string; thoiGianKetThuc: string }) => (await api.post(`${ROOT}/defense/schedules/drafts`, payload)).data,
  facultyRequests: async (roundId: number) => (await api.get<ScheduleRequest[]>(`${ROOT}/defense/schedule-requests`, { params: { roundId } })).data,
  decideRequest: async (id: number, chapNhan: boolean, ghiChu: string) =>
    (await api.post(`${ROOT}/defense/schedule-requests/${id}/decide`, { chapNhan, ghiChu })).data,
  lecturerCommittees: async () => (await api.get<LecturerCouncilResponse>(`${ROOT}/lecturer/committees`)).data,
  studentArchiveOutputs: async () => (await api.get<StudentArchiveResponse>(`${ROOT}/student/archive-outputs`)).data,
  lecturerSchedules: async () => (await api.get<DefenseSchedule[]>(`${ROOT}/lecturer/schedules`)).data,
  lecturerRequests: async () => (await api.get<ScheduleRequest[]>(`${ROOT}/lecturer/schedule-requests`)).data,
  requestScheduleChange: async (payload: { maLich: number; lyDo: string; phongBaoVe: string;
    thoiGianBatDau: string; thoiGianKetThuc: string }) =>
    (await api.post(`${ROOT}/lecturer/schedule-requests`, payload)).data,
  archive: async (params: { roundId?: number; keyword?: string; field?: string; page: number; pageSize: number }) =>
    (await api.get<ArchiveResult>(`${ROOT}/archive`, { params })).data,
}
