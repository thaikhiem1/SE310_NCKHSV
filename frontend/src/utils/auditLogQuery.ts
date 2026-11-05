import type { AuditLogFilters } from '../types/auditLog'

export const DEFAULT_PAGE_SIZE = 20
export const PAGE_SIZE_OPTIONS = [10, 20, 50, 100]

export const emptyFilters: AuditLogFilters = {
  maNguoiDung: '',
  maDeTai: '',
  hanhDong: '',
  loaiThucThe: '',
  maThucThe: '',
  tuNgay: '',
  denNgay: '',
}

const filterKeys = Object.keys(emptyFilters) as (keyof AuditLogFilters)[]

function toPositiveInt(value: string | null, fallback: number): number {
  const n = Number(value)
  return Number.isInteger(n) && n >= 1 ? n : fallback
}

export function readQuery(searchParams: URLSearchParams) {
  const filters = { ...emptyFilters }
  for (const key of filterKeys) filters[key] = searchParams.get(key) ?? ''

  const pageSize = toPositiveInt(searchParams.get('pageSize'), DEFAULT_PAGE_SIZE)
  return {
    filters,
    page: toPositiveInt(searchParams.get('page'), 1),
    pageSize: PAGE_SIZE_OPTIONS.includes(pageSize) ? pageSize : DEFAULT_PAGE_SIZE,
    selectedId: toPositiveInt(searchParams.get('id'), 0) || null,
  }
}

/** Ghi bộ lọc/phân trang/dòng đang xem vào URL; bỏ các giá trị mặc định cho URL gọn. */
export function writeQuery(
  filters: AuditLogFilters,
  page: number,
  pageSize: number,
  selectedId: number | null,
): URLSearchParams {
  const params = new URLSearchParams()
  for (const key of filterKeys) if (filters[key]) params.set(key, filters[key])
  if (page > 1) params.set('page', String(page))
  if (pageSize !== DEFAULT_PAGE_SIZE) params.set('pageSize', String(pageSize))
  if (selectedId) params.set('id', String(selectedId))
  return params
}
