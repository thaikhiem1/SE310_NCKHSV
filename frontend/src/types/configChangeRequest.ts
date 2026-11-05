// Đề xuất sửa cấu hình giữa Đợt (đợt đã khóa cấu hình). Dùng lại hình dạng wizard của UC04.
import type { RegistrationWizard } from './registrations'

export type ChangeStatus = 'ChoDuyet' | 'DaDuyet' | 'TuChoi'

export type ChangeGroup = 'mocThoiGian' | 'quyTac' | 'chamDiem' | 'module'

export const CHANGE_GROUPS: { key: ChangeGroup; label: string }[] = [
  { key: 'mocThoiGian', label: 'Mốc thời gian' },
  { key: 'quyTac', label: 'Quy định' },
  { key: 'chamDiem', label: 'Tiêu chí & trọng số' },
  { key: 'module', label: 'Hồ sơ & quy trình' },
]

export const CHANGE_STATUS_LABELS: Record<ChangeStatus, string> = {
  ChoDuyet: 'Chờ duyệt',
  DaDuyet: 'Đã duyệt',
  TuChoi: 'Từ chối',
}

/** Một dòng thay đổi để hiển thị; frontend tự tính từ cấu hình trước và đề xuất (diffWizard). */
export interface ChangeItem {
  nhom: ChangeGroup
  truong: string
  nhan: string
  giaTriHienTai: string
  giaTriDeXuat: string
}

// ----- Hợp đồng API: /api/config-change-requests -----

export interface ConfigChangeListItem {
  maYeuCau: number
  maDot: number
  tenDot: string
  tenNguoiGui: string
  trangThai: ChangeStatus
  soTruongThayDoi: number
  ngayGui: string
}

export interface ConfigChangeCounts {
  choDuyet: number
  daDuyet: number
  tuChoi: number
  tatCa: number
}

export interface ConfigChangeList {
  items: ConfigChangeListItem[]
  total: number
  page: number
  pageSize: number
  soLuong: ConfigChangeCounts
}

export interface ConfigChangeDetail {
  maYeuCau: number
  maDot: number
  tenDot: string
  tenNguoiGui: string
  trangThai: ChangeStatus
  lyDo: string
  cauHinhTruoc: RegistrationWizard
  cauHinhDeXuat: RegistrationWizard
  /** Tính từ dữ liệu thật khi xem; chỉ có với yêu cầu chờ duyệt. */
  tacDong: string[]
  /** Số phiên bản cấu hình (lichsucauhinhdot) tại thời điểm gửi; 0 = cấu hình gốc. */
  phienBanCoSo: number
  ngayGui: string
  ngayDuyet: string | null
  tenNguoiDuyet: string | null
  ghiChuDuyet: string | null
}

export interface CreateConfigChangePayload {
  maDot: number
  lyDo: string
  duLieuMoi: RegistrationWizard
}
