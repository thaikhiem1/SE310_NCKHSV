import { api } from './api'
import type {
  AuditLogDetail,
  AuditLogFilters,
  AuditLogListItem,
  PagedResult,
} from '../types/auditLog'

/** datetime-local (giờ máy người dùng) -> ISO 8601 có timezone. */
function toIso(value: string): string | undefined {
  if (!value) return undefined
  const date = new Date(value)
  return Number.isNaN(date.getTime()) ? undefined : date.toISOString()
}

export async function getAuditLogs(
  filters: AuditLogFilters,
  page: number,
  pageSize: number,
  signal?: AbortSignal,
): Promise<PagedResult<AuditLogListItem>> {
  const params = {
    page,
    pageSize,
    maNguoiDung: filters.maNguoiDung || undefined,
    maDeTai: filters.maDeTai || undefined,
    hanhDong: filters.hanhDong.trim() || undefined,
    loaiThucThe: filters.loaiThucThe.trim() || undefined,
    maThucThe: filters.maThucThe || undefined,
    tuNgay: toIso(filters.tuNgay),
    denNgay: toIso(filters.denNgay),
  }

  const response = await api.get<PagedResult<AuditLogListItem>>('/v1/audit-logs', {
    params,
    signal,
  })
  return response.data
}

export async function getAuditLogById(
  id: number,
  signal?: AbortSignal,
): Promise<AuditLogDetail> {
  const response = await api.get<AuditLogDetail>(`/v1/audit-logs/${id}`, { signal })
  return response.data
}
