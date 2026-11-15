export type TopicSupervisor = { ma: number; hoTen: string }

export type TopicListItem = {
  maDeTai: number
  maDot: number
  tenDeTai: string
  giangVien: TopicSupervisor | null
  trangThai: string
  daHuy: boolean
  coNhom: boolean
}

export type TopicDetail = TopicListItem & {
  moTa: string | null
  mucTieu: string | null
  ngayTao: string
  ngayCapNhat: string
}

export type TopicPage = {
  items: TopicListItem[]
  page: number
  pageSize: number
  totalItems: number
  totalPages: number
}

export type TopicPeriodOption = { maDot: number; tenDot: string; dangKichHoat: boolean }

export type TopicPayload = { tenDeTai: string; moTa: string; mucTieu: string }
export type CreateTopicPayload = TopicPayload & { maDot: number }

export type MyTopicsParams = {
  maDot?: number
  keyword?: string
  trangThai?: string
  daHuy?: boolean
  coNhom?: boolean
  page?: number
  pageSize?: number
}

export type CatalogueGroupStatus = 'ChuaCoNhom' | 'DaCoNhom'

export type CatalogueParams = {
  maDot?: number
  maGiangVien?: number
  keyword?: string
  trangThai?: CatalogueGroupStatus
  page?: number
  pageSize?: number
}

export const TOPIC_STATUS_LABELS: Record<string, string> = {
  GVDang: 'Giảng viên đăng',
  ChoGVHD: 'Chờ GVHD duyệt',
  ChoKhoa: 'Chờ Khoa duyệt',
  ChoNopDeCuong: 'Chờ nộp đề cương',
  BiTuChoi: 'Bị từ chối',
}
