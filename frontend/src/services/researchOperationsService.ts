import axios from 'axios'
import { api } from './api'

export type RoundOption = { maDot: number; tenDot: string; trangThai: string }
export type ProgressItem = {
  maDeTai: number; tenDeTai: string; trangThai: string;
  tongCongViec: number; hoanThanh: number; treHan: number; coBaoCaoGiuaKy: boolean
}
export type ProgressResponse = { roundId: number; midtermEnabled: boolean; limited: boolean; items: ProgressItem[] }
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
  tenDeTai: string; phongBaoVe: string; maPhong?: number | null; thoiGianBatDau: string; thoiGianKetThuc: string;
  trangThaiLich: string; trangThai?: string; lanBaoVe?: number; phienBan: number }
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
export type StudentDefenseSchedule = { maLich: number; maHoiDong: number; tenHoiDong: string;
  maDeTai: number; tenDeTai: string; phongBaoVe: string; thoiGianBatDau: string;
  thoiGianKetThuc: string; lanBaoVe: number;
  thanhVien: { hoTen: string; maSo: string; vaiTro: string }[] }
export type CommitteeMemberInput = { maGiangVien: number; loaiVaiTro: string }
export type CommitteeInput = { maDot: number; tenHoiDong: string; thanhVien: CommitteeMemberInput[] }
export type CommitteeReadiness = { ready?: boolean; sanSang: boolean; viTriConThieu: string[]; message?: string }
export type DefenseRoom = { maPhong: number; tenPhong: string; sucChua: number | null;
  hoatDong: boolean; ghiChu: string | null }
export type RoomSlot = { maKhung: number; maDot: number; maPhong: number; tenPhong: string;
  batDau: string; ketThuc: string }
export type PagedResult<T> = { items: T[]; total: number; page: number; pageSize: number }
export type LecturerAvailability = { maLichRanh: number; maGiangVien: number; maDot: number;
  batDau: string; ketThuc: string; ghiChu: string | null; hoTen?: string; maSo?: string }
export type ScheduleConflict = { loai: 'GVHD_HOIDONG' | 'GV_TRUNG_GIO' | 'PHONG_TRUNG_GIO' |
  'THIEU_GV_RANH' | 'THIEU_VI_TRI'; maGiangVien?: number | null; maPhong?: number | null;
  maLich?: number | null; maDeTai?: number | null; thongDiep: string }
export type ScheduleDraftResult = { maLich?: number; items?: DefenseSchedule[]; errors?: ScheduleConflict[];
  message?: string }
export type AutoDraftResult = { created: DefenseSchedule[]; unresolved: ScheduleConflict[] }
export type ScheduleDecisionResult = { trangThai: 'DaDuyet' | 'TuChoi'; message: string;
  errors: ScheduleConflict[] }
export type NotificationFailure = { maThongBao: number; maNguoiDung: number; hoTen: string;
  tieuDe: string; soLanThu: number; loiGui: string | null; ngayTao: string }
export type ScheduleHistory = { maNhatKy: number; hanhDong: string; maNguoiDung: number | null;
  thoiGian: string; maThucThe: number | null; giaTriCu: string | null; giaTriMoi: string | null }
export type ScheduleHistoryPage = { items: ScheduleHistory[]; total: number; page: number; pageSize: number }
type ApiProblem = { message?: string; errors?: ScheduleConflict[] | Record<string, string[]> }

function normalizePage<T>(data: PagedResult<T> | T[], requestedPage: number,
  pageSize: number): PagedResult<T> {
  if (Array.isArray(data)) {
    const total = data.length
    const page = Math.min(requestedPage, Math.max(1, Math.ceil(total / pageSize)))
    const start = (page - 1) * pageSize
    return { items: data.slice(start, start + pageSize), total, page, pageSize }
  }
  if (!data || !Array.isArray(data.items))
    throw new Error('Dữ liệu phân trang phòng hoặc khung giờ không hợp lệ.')
  return data
}

export function scheduleConflicts(error: unknown): ScheduleConflict[] {
  if (!axios.isAxiosError<ApiProblem>(error)) return []
  const errors = error.response?.data?.errors
  return Array.isArray(errors) ? errors : []
}

export function isScheduleVersionConflict(error: unknown): boolean {
  return axios.isAxiosError(error) && error.response?.status === 409
}

const ROOT = '/research-operations'
export const researchOperationsService = {
  rounds: async () => (await api.get<RoundOption[]>(`${ROOT}/rounds`)).data,
  progress: async (roundId: number) => (await api.get<ProgressResponse>(`${ROOT}/faculty/progress`, { params: { roundId } })).data,
  acceptance: async (roundId: number) => (await api.get<AcceptanceResponse>(`${ROOT}/faculty/acceptance`, { params: { roundId } })).data,
  lecturers: async () => (await api.get<LecturerOption[]>(`${ROOT}/faculty/lecturers`)).data,
  defenseSettings: async (roundId: number) => (await api.get<{ minimumMembers: number; hasConfiguration: boolean }>(`${ROOT}/defense/settings`, { params: { roundId } })).data,
  committees: async (roundId: number) => (await api.get<Committee[]>(`${ROOT}/defense/committees`, { params: { roundId } })).data,
  schedules: async (roundId: number) => (await api.get<DefenseSchedule[]>(`${ROOT}/defense/schedules`, { params: { roundId } })).data,
  candidates: async (roundId: number) => (await api.get<DefenseCandidate[]>(`${ROOT}/defense/candidates`, { params: { roundId } })).data,
  createCommittee: async (payload: CommitteeInput) =>
    (await api.post(`${ROOT}/defense/committees`, payload)).data,
  updateCommittee: async (id: number, payload: { tenHoiDong: string; thanhVien: CommitteeMemberInput[] }) =>
    (await api.put(`${ROOT}/defense/committees/${id}`, payload)).data,
  deleteCommittee: async (id: number) => (await api.delete(`${ROOT}/defense/committees/${id}`)).data,
  committeeReadiness: async (id: number) =>
    (await api.get<CommitteeReadiness>(`${ROOT}/defense/committees/${id}/readiness`)).data,
  rooms: async () => (await api.get<DefenseRoom[]>(`${ROOT}/defense/rooms`)).data,
  roomPage: async (page: number) => normalizePage(
    (await api.get<PagedResult<DefenseRoom> | DefenseRoom[]>(
      `${ROOT}/defense/rooms`, { params: { page } })).data, page, 10),
  createRoom: async (payload: { tenPhong: string; sucChua: number | null; ghiChu: string | null }) =>
    (await api.post(`${ROOT}/defense/rooms`, payload)).data,
  updateRoom: async (id: number, payload: { tenPhong: string; sucChua: number | null; hoatDong: boolean; ghiChu: string | null }) =>
    (await api.put(`${ROOT}/defense/rooms/${id}`, payload)).data,
  roomSlots: async (roundId: number) => (await api.get<RoomSlot[]>(`${ROOT}/defense/rooms/slots`, { params: { roundId } })).data,
  roomSlotPage: async (roundId: number, page: number) => normalizePage(
    (await api.get<PagedResult<RoomSlot> | RoomSlot[]>(
      `${ROOT}/defense/rooms/slots`, { params: { roundId, page } })).data, page, 20),
  createRoomSlot: async (payload: { maDot: number; maPhong: number; batDau: string; ketThuc: string }) =>
    (await api.post(`${ROOT}/defense/rooms/slots`, payload)).data,
  deleteRoomSlot: async (id: number) => (await api.delete(`${ROOT}/defense/rooms/slots/${id}`)).data,
  lecturerAvailability: async (roundId: number) =>
    (await api.get<LecturerAvailability[]>(`${ROOT}/lecturer/availability`, { params: { roundId } })).data,
  createAvailability: async (payload: { maDot: number; batDau: string; ketThuc: string; ghiChu: string | null }) =>
    (await api.post(`${ROOT}/lecturer/availability`, payload)).data,
  deleteAvailability: async (id: number) => (await api.delete(`${ROOT}/lecturer/availability/${id}`)).data,
  facultyLecturerAvailability: async (roundId: number) =>
    (await api.get<LecturerAvailability[]>(`${ROOT}/faculty/lecturers/availability`, { params: { roundId } })).data,
  draftSchedule: async (payload: { maHoiDong: number; maDeTai: number; phongBaoVe: string;
    maPhong?: number; thoiGianBatDau: string; thoiGianKetThuc: string }) =>
    (await api.post<ScheduleDraftResult>(`${ROOT}/defense/schedules/drafts`, payload)).data,
  autoDraftSchedules: async (maDot: number) =>
    (await api.post<AutoDraftResult>(`${ROOT}/defense/schedules/auto-drafts`, { maDot })).data,
  updateSchedule: async (id: number, payload: { maPhong: number | null; phongBaoVe: string;
    thoiGianBatDau: string; thoiGianKetThuc: string; phienBan: number }) =>
    (await api.put<DefenseSchedule>(`${ROOT}/defense/schedules/${id}`, payload)).data,
  deleteDraftSchedule: async (id: number): Promise<void> => {
    await api.delete(`${ROOT}/defense/schedules/${id}`)
  },
  approveSchedules: async (roundId: number) =>
    (await api.post<{ message?: string }>(`${ROOT}/defense/schedules/approve`, { maDot: roundId })).data,
  notificationFailures: async (roundId: number) =>
    (await api.get<NotificationFailure[]>(`${ROOT}/defense/notifications/failures`, { params: { roundId } })).data,
  scheduleHistory: async (roundId: number, page: number): Promise<ScheduleHistoryPage> => {
    const data = (await api.get<ScheduleHistoryPage | ScheduleHistory[]>(
      `${ROOT}/defense/schedules/history`, { params: { roundId, page } })).data
    if (Array.isArray(data)) {
      const start = (page - 1) * 30
      return { items: data.slice(start, start + 30), total: data.length, page, pageSize: 30 }
    }
    if (!Array.isArray(data.items)) throw new Error('Dữ liệu lịch sử xếp lịch không hợp lệ.')
    return data
  },
  facultyRequests: async (roundId: number) => (await api.get<ScheduleRequest[]>(`${ROOT}/defense/schedule-requests`, { params: { roundId } })).data,
  decideRequest: async (id: number, chapNhan: boolean, ghiChu: string) =>
    (await api.post<ScheduleDecisionResult>(`${ROOT}/defense/schedule-requests/${id}/decide`, { chapNhan, ghiChu })).data,
  lecturerCommittees: async () => (await api.get<LecturerCouncilResponse>(`${ROOT}/lecturer/committees`)).data,
  studentArchiveOutputs: async () => (await api.get<StudentArchiveResponse>(`${ROOT}/student/archive-outputs`)).data,
  studentDefenseSchedules: async () =>
    (await api.get<StudentDefenseSchedule[]>(`${ROOT}/student/defense-schedules`)).data,
  lecturerSchedules: async () => (await api.get<DefenseSchedule[]>(`${ROOT}/lecturer/schedules`)).data,
  lecturerRequests: async () => (await api.get<ScheduleRequest[]>(`${ROOT}/lecturer/schedule-requests`)).data,
  requestScheduleChange: async (payload: { maLich: number; lyDo: string; maPhong?: number | null; phongBaoVe: string;
    thoiGianBatDau: string; thoiGianKetThuc: string }) =>
    (await api.post(`${ROOT}/lecturer/schedule-requests`, payload)).data,
  archive: async (params: { roundId?: number; keyword?: string; field?: string; page: number; pageSize: number }) =>
    (await api.get<ArchiveResult>(`${ROOT}/archive`, { params })).data,
}
