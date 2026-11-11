export type ApprovalStatus = 'ChoDuyet' | 'DaDuyet' | 'TuChoi'

export type TopicSupervisor = { ma: number; hoTen: string }

export type TopicListItem = {
  maDeTai: number
  maDot: number
  tenDeTai: string
  giangVien: TopicSupervisor | null
  trangThaiDuyet: ApprovalStatus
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
  trangThaiDuyet?: ApprovalStatus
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

export const APPROVAL_LABELS: Record<ApprovalStatus, string> = {
  ChoDuyet: 'Chờ duyệt',
  DaDuyet: 'Đã duyệt',
  TuChoi: 'Từ chối',
}
