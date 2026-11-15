import type {
  Capacity,
  Group,
  GroupMember,
  HistoryItem,
} from '../services/groupResearchService'
import type { FacultyTopicSummary } from './topicApproval'

export type TopicExceptionKind =
  | 'RutNhom'
  | 'RutDeTai'
  | 'DoiGVHD'
  | 'DoiThanhVien'
  | 'DoiChuNhiem'
  | 'DoiTenDeTai'

export type MemberChangeAction =
  | 'ThemThanhVien'
  | 'BoThanhVien'
  | 'ThayTheThanhVien'

export interface CreateTopicExceptionPayload {
  maDeTai: number
  loaiNgoaiLe: TopicExceptionKind
  lyDo: string
  maGVHDMoi?: number | null
  loaiThayDoiThanhVien?: MemberChangeAction | null
  maSinhVienCu?: number | null
  maSinhVienMoi?: number | null
  maSoSinhVienMoi?: string | null
  maChuNhiemMoi?: number | null
  tenDeTaiMoi?: string | null
  moTaMoi?: string | null
  mucTieuMoi?: string | null
  giaiTrinhTrungLap?: string | null
}

export interface TopicExceptionComparisonField {
  truong: string
  nhanHienThi: string
  giaTriTruoc: string
  giaTriSau: string
}

export interface TopicExceptionItem {
  maYeuCau: number
  maYeuCauHienThi: string
  maDot: number
  tenDot: string
  maDeTai: number
  maDeTaiHienThi: string
  tenDeTai: string
  trangThaiDeTai: string
  maNhom: number
  maTruongNhom: number
  tenTruongNhom: string
  maGVHD: number
  tenGVHD: string
  loaiNgoaiLe: TopicExceptionKind | string
  tenLoaiNgoaiLe: string
  phamViMoKhoa: string
  maNguoiGui: number
  tenNguoiGui: string
  maSoNguoiGui: string
  vaiTroNguoiGui: string
  lyDo: string
  trangThai: 'ChoDuyet' | 'DaDuyet' | 'TuChoi' | 'DaHuy' | string
  tomTatTruoc: string
  tomTatSau: string
  giaTriTruocJson: string | null
  giaTriSauJson: string | null
  soSanhTruocSau: TopicExceptionComparisonField[]
  khoaNhomVaGVHD: boolean
  khoaTenDeTai: boolean
  daMoKhoaTamThoi: boolean
  daKhoaLaiSauDuyet: boolean
  khongPhatSinhLenhCam: boolean
  maNguoiDuyet: number | null
  tenNguoiDuyet: string | null
  ghiChuDuyet: string | null
  ngayGui: string
  ngayDuyet: string | null
}

export interface TopicExceptionDetail {
  yeuCau: TopicExceptionItem
  deTai: FacultyTopicSummary
  nhom: Group
  lichSuNhatKy: HistoryItem[]
}

export interface EligibleExceptionTopic {
  maDeTai: number
  maDeTaiHienThi: string
  maDot: number
  tenDot: string
  maNhom: number
  maTruongNhom: number
  tenTruongNhom: string
  tenDeTai: string
  moTa: string | null
  mucTieu: string | null
  trangThai: string
  maGVHD: number
  tenGVHD: string
  khoaNhomVaGVHD: boolean
  khoaTenDeTai: boolean
  laTruongNhom: boolean
  laGVHD: boolean
  thanhVien: GroupMember[]
  giangVienHuongDan: Capacity[]
}
