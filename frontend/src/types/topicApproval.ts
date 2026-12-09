import type {
  Capacity,
  Group,
  HistoryItem,
  ProposalVersion,
} from '../services/groupResearchService'

export interface TopicWorkspace {
  daKhoiTaoTaiLieu: boolean
  daKhoiTaoBinhLuan: boolean
  soTaiLieu: number
  soBinhLuan: number
  duongDanKhongGian: string | null
  ngayKhoiTao: string | null
}

export interface FacultyTopicSummary {
  maDeTai: number
  maDeTaiHienThi: string
  maDot: number
  tenDot: string
  maNhom: number
  maTruongNhom: number
  tenTruongNhom: string
  soThanhVien: number
  nguonDeXuat: string
  tenDeTai: string
  moTa: string | null
  mucTieu: string | null
  trangThai: string
  maGVHD: number
  tenGVHD: string
  khoaNhomVaGVHD: boolean
  khoaTenDeTai: boolean
  daLuuTru: boolean
  ngayLuuTru: string | null
  soPhienBan: number
  tyLeTrungLapCaoNhat: number | null
  giaiTrinhTrungLap: string | null
  lyDoGVChapNhan: string | null
  ghiChuXetDuyet: string | null
  daKhoiTaoTaiLieu: boolean
  daKhoiTaoBinhLuan: boolean
  ngayTao: string
  ngayCapNhat: string
}

export interface FacultyTopicDetail {
  deTai: FacultyTopicSummary
  nhom: Group
  taiGVHD: Capacity | null
  khongGianLamViec: TopicWorkspace
  phienBan: ProposalVersion[]
  lichSuXetDuyet: HistoryItem[]
}

export interface FacultyBatchApproveItemResult {
  maDeTai: number
  maDeTaiHienThi: string
  tenDeTai: string
  maNhom: number
  thanhCong: boolean
  trangThai: string
  khoaNhomVaGVHD: boolean
  khoaTenDeTai: boolean
  daKhoiTaoTaiLieu: boolean
  daKhoiTaoBinhLuan: boolean
  thongDiep: string
}

export interface FacultyBatchApproveResponse {
  tongSo: number
  soThanhCong: number
  soThatBai: number
  ketQua: FacultyBatchApproveItemResult[]
}
