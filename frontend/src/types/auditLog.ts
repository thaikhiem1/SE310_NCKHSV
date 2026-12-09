export type PagedResult<T> = {
  items: T[]
  page: number
  pageSize: number
  totalItems: number
  totalPages: number
}

export type AuditLogListItem = {
  maNhatKy: number
  maNguoiDung: number | null
  maDeTai: number | null
  hanhDong: string
  loaiThucThe: string
  maThucThe: number | null
  thoiGian: string
}

export type AuditLogDetail = AuditLogListItem & {
  giaTriCu: unknown
  giaTriMoi: unknown
  lyDo: string | null
  diaChiIP: string | null
}

/** Giá trị trên form lọc: luôn là chuỗi (chuỗi rỗng = không lọc). */
export type AuditLogFilters = {
  maNguoiDung: string
  maDeTai: string
  hanhDong: string
  loaiThucThe: string
  maThucThe: string
  /** datetime-local, ví dụ 2026-11-01T08:00 */
  tuNgay: string
  denNgay: string
}
