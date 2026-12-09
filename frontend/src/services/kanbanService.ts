import { api } from './api'

export type TaskColumn = 'CanLam' | 'DangLam' | 'ChoDuyet' | 'HoanThanh'

export const COLUMNS: { key: TaskColumn; label: string; tone: string }[] = [
  { key: 'CanLam', label: 'Cần làm', tone: 'bg-slate-100' },
  { key: 'DangLam', label: 'Đang làm', tone: 'bg-blue-50' },
  { key: 'ChoDuyet', label: 'Chờ duyệt', tone: 'bg-amber-50' },
  { key: 'HoanThanh', label: 'Hoàn thành', tone: 'bg-emerald-50' },
]

export type KanbanMember = { maNguoiDung: number; maSo: string; hoTen: string; laNhomTruong: boolean }

export type KanbanMilestone = {
  maGiaiDoan: number; ten: string; ngayBatDau: string; ngayKetThuc: string; trangThai: 'Mo' | 'DaChot'
  soSprint: number; tongTask: number; taskXong: number; tienDo: number
}

export type KanbanSprint = {
  maGiaiDoan: number; ten: string; ngayBatDau: string; ngayKetThuc: string
  trangThai: 'ChuaBatDau' | 'DangChay' | 'DaKetThuc'
  maMilestone: number | null; tongTask: number; taskXong: number; tienDo: number
}

export type KanbanTask = {
  maCongViec: number; maSprint: number; tieuDe: string; moTa: string | null; trangThai: TaskColumn
  maNguoiNhan: number | null; nguoiNhan: string | null; hanChot: string | null
  maNguoiTao: number; nguoiTao: string; ngayTao: string; soBinhLuan: number
  chuyenDuoc: TaskColumn[]; coTheSua: boolean; coTheXoa: boolean
}

export type KanbanBoard = {
  maDeTai: number; tenDeTai: string; trangThaiDeTai: string; bangMo: boolean; lyDoDong: string | null
  /** Khoa: xem và bình luận; XemChiDoc: Admin. */
  vaiTro: 'NhomTruong' | 'ThanhVien' | 'GVHD' | 'Khoa' | 'XemChiDoc'
  coTheQuanLyMilestone: boolean; coTheQuanLySprint: boolean; coTheTaoTask: boolean; coTheGiaoNguoiKhac: boolean
  choPhepBoQuaBuoc: boolean
  /** Được viết bình luận trên task (nhóm, GVHD, Khoa khi bảng còn mở). */
  coTheBinhLuan: boolean
  /** Được đưa task từ Chờ duyệt sang Hoàn thành (chủ nhiệm, GVHD). */
  coTheDuyetTask: boolean
  thanhVien: KanbanMember[]; milestones: KanbanMilestone[]; sprints: KanbanSprint[]; tasks: KanbanTask[]
}

export type KanbanTopic = {
  maDeTai: number; tenDeTai: string; truongNhom: string; tongTask: number; taskXong: number; tienDo: number; choDuyet: number
  trangThaiDeTai: string
  /** true: đang thực hiện, sửa được; false: đã qua giai đoạn thực hiện, chỉ xem. */
  bangMo: boolean
}

export type KanbanSummarySprint = {
  maGiaiDoan: number; ten: string; trangThai: KanbanSprint['trangThai']; ngayBatDau: string; ngayKetThuc: string
  tongTask: number; taskXong: number; tienDo: number; quaHan: number
}
export type KanbanSummaryMember = {
  maNguoiDung: number; maSo: string; hoTen: string; laNhomTruong: boolean
  duocGiao: number; hoanThanh: number; tienDo: number; quaHan: number; soLanTraVe: number
}
/** Tóm tắt Kanban của đề tài: căn cứ chấm điểm quá trình của GVHD. */
export type KanbanSummary = {
  maDeTai: number; tenDeTai: string; trangThaiDeTai: string; bangMo: boolean
  tongTask: number; taskXong: number; choDuyet: number; quaHan: number; tienDo: number; soLanTraVe: number
  soSprint: number; sprintDaKetThuc: number; capNhatGanNhat: string | null
  sprints: KanbanSummarySprint[]; thanhVien: KanbanSummaryMember[]
}

export type KanbanComment = {
  maBinhLuan: number; maNguoiViet: number; nguoiViet: string; noiDung: string; ngayTao: string; daAn: boolean; lyDoAn: string | null
}

export type MilestoneInput = { ten: string; ngayBatDau: string; ngayKetThuc: string }
export type SprintInput = MilestoneInput & { maMilestone: number | null }
export type TaskInput = { tieuDe: string; moTa: string; maNguoiNhan: number | null; hanChot: string | null }

export type KanbanProgressItem = {
  maDeTai: number; tenDeTai: string; maDot: number; tenDot: string; truongNhom: string; soThanhVien: number; gvhd: string
  tongTask: number; taskXong: number; choDuyet: number; quaHan: number; tienDo: number
  sprintDangChay: string | null; hanSprint: string | null; milestoneGanNhat: string | null; hanMilestone: string | null
  giuaKy: 'ChuaNop' | 'ChoDuyet' | 'CanSua' | 'DaDuyet' | 'KhongYeuCau'
}
export type KanbanProgressQuery = {
  maDot?: number; maGiangVien?: number; maDeTai?: number; tuKhoa?: string
  chiQuaHan?: boolean; chuaCoSprint?: boolean; sapXep?: 'quaHan' | 'tienDo' | 'ten'; page?: number; pageSize?: number
}
export type KanbanProgressPage = {
  items: KanbanProgressItem[]; total: number; page: number; pageSize: number
  tongHop: { soNhom: number; nhomQuaHan: number; nhomChuaCoSprint: number; tongTaskQuaHan: number }
}
export type KanbanFilterOption = { ma: number; ten: string }
export type KanbanProgressFilters = { dots: KanbanFilterOption[]; giangViens: KanbanFilterOption[] }

const board = async <T,>(request: Promise<{ data: T }>) => (await request).data

/** Mọi thao tác ghi trả về bảng đã cập nhật để giao diện thay thế trọn vẹn, tránh lệch dữ liệu. */
export const kanbanService = {
  topics: async () => (await api.get<KanbanTopic[]>('/kanban/topics')).data,
  board: (topicId: number) => board(api.get<KanbanBoard>(`/kanban/topics/${topicId}/board`)),
  summary: async (topicId: number) => (await api.get<KanbanSummary>(`/kanban/topics/${topicId}/summary`)).data,

  createMilestone: (topicId: number, input: MilestoneInput) => board(api.post<KanbanBoard>(`/kanban/topics/${topicId}/milestones`, input)),
  updateMilestone: (id: number, input: MilestoneInput) => board(api.put<KanbanBoard>(`/kanban/milestones/${id}`, input)),
  deleteMilestone: (id: number) => board(api.delete<KanbanBoard>(`/kanban/milestones/${id}`)),
  closeMilestone: (id: number) => board(api.post<KanbanBoard>(`/kanban/milestones/${id}/close`)),

  createSprint: (topicId: number, input: SprintInput) => board(api.post<KanbanBoard>(`/kanban/topics/${topicId}/sprints`, input)),
  updateSprint: (id: number, input: SprintInput) => board(api.put<KanbanBoard>(`/kanban/sprints/${id}`, input)),
  startSprint: (id: number) => board(api.post<KanbanBoard>(`/kanban/sprints/${id}/start`)),
  /** Kết thúc sprint; có `maSprintTiepTheo` thì các task chưa xong chuyển sang sprint đó. */
  endSprint: (id: number, maSprintTiepTheo: number | null = null) =>
    board(api.post<KanbanBoard>(`/kanban/sprints/${id}/end`, { maSprintTiepTheo })),
  deleteSprint: (id: number) => board(api.delete<KanbanBoard>(`/kanban/sprints/${id}`)),

  createTask: (sprintId: number, input: TaskInput) => board(api.post<KanbanBoard>(`/kanban/sprints/${sprintId}/tasks`, input)),
  updateTask: (id: number, input: TaskInput) => board(api.put<KanbanBoard>(`/kanban/tasks/${id}`, input)),
  moveTask: (id: number, trangThai: TaskColumn, lyDo?: string) =>
    board(api.post<KanbanBoard>(`/kanban/tasks/${id}/move`, { trangThai, lyDo })),
  deleteTask: (id: number) => board(api.delete<KanbanBoard>(`/kanban/tasks/${id}`)),

  comments: async (taskId: number) => (await api.get<KanbanComment[]>(`/kanban/tasks/${taskId}/comments`)).data,
  addComment: async (taskId: number, noiDung: string) =>
    (await api.post<KanbanComment[]>(`/kanban/tasks/${taskId}/comments`, { noiDung })).data,
  hideComment: async (commentId: number, lyDo: string) =>
    (await api.post<KanbanComment[]>(`/kanban/comments/${commentId}/hide`, { lyDo })).data,

  // ----- Khoa theo dõi tiến độ (chỉ đọc) -----
  progressFilters: async () => (await api.get<KanbanProgressFilters>('/kanban/progress/filters')).data,
  progress: async (query: KanbanProgressQuery) => (await api.get<KanbanProgressPage>('/kanban/progress', { params: query })).data,
  /** Tải file Excel qua API (cần token) rồi lưu về máy. */
  exportProgress: async (query: KanbanProgressQuery) => {
    const response = await api.get<Blob>('/kanban/progress/export', { params: query, responseType: 'blob' })
    const disposition = String(response.headers['content-disposition'] ?? '')
    const name = /filename\*?=(?:UTF-8'')?"?([^";]+)"?/i.exec(disposition)?.[1] ?? 'tien-do-kanban.xlsx'
    const url = URL.createObjectURL(response.data)
    const link = document.createElement('a')
    link.href = url
    link.download = decodeURIComponent(name)
    document.body.append(link)
    link.click()
    link.remove()
    URL.revokeObjectURL(url)
  },
}
