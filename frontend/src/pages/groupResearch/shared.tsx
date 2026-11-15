import { isAxiosError } from 'axios'
import type { HistoryItem } from '../../services/groupResearchService'

export const field = 'mt-1 w-full rounded-lg border border-slate-300 bg-white px-3 py-2 text-sm outline-none focus:border-blue-600 focus:ring-2 focus:ring-blue-100'
export const primary = 'rounded-lg bg-primary px-4 py-2 text-sm font-semibold text-white hover:bg-primary-dark disabled:cursor-not-allowed disabled:opacity-50'
export const secondary = 'rounded-lg border border-slate-300 bg-white px-4 py-2 text-sm font-medium hover:bg-slate-50 disabled:opacity-50'
export const warning = 'rounded-lg border border-amber-300 bg-amber-50 px-4 py-2 text-sm font-medium text-amber-800 hover:bg-amber-100 disabled:opacity-50'
export const danger = 'rounded-lg border border-rose-200 bg-rose-50 px-4 py-2 text-sm font-medium text-rose-700 hover:bg-rose-100 disabled:opacity-50'
export const panel = 'rounded-xl border border-slate-200 bg-white p-5 shadow-sm'

export function statusLabel(status: string): string {
  switch (status) {
    case 'NhapDeXuat':
      return 'Bản nháp đề xuất'
    case 'ChoGVHDXacNhan':
      return 'Chờ GVHD xác nhận'
    case 'GVHDTuChoi':
      return 'GVHD từ chối'
    case 'ChoKhoaDuyet':
      return 'Chờ Khoa duyệt'
    case 'KhoaYeuCauSua':
      return 'Khoa yêu cầu chỉnh sửa'
    case 'DaDuyet':
      return 'Đã duyệt chính thức'
    case 'TuChoi':
      return 'Đã từ chối'
    case 'Rut':
      return 'Đã rút đề tài'
    case 'DaCongBo':
    case 'CongBo':
      return 'GV công bố'
    default:
      return status
  }
}

export function statusBadgeClass(status: string): string {
  switch (status) {
    case 'DaDuyet':
      return 'border-emerald-200 bg-emerald-50 text-emerald-700'
    case 'ChoKhoaDuyet':
    case 'ChoGVHDXacNhan':
      return 'border-blue-200 bg-blue-50 text-blue-700'
    case 'KhoaYeuCauSua':
      return 'border-amber-200 bg-amber-50 text-amber-800'
    case 'TuChoi':
    case 'GVHDTuChoi':
    case 'Rut':
      return 'border-rose-200 bg-rose-50 text-rose-700'
    default:
      return 'border-slate-200 bg-slate-100 text-slate-700'
  }
}

export function problem(error: unknown): string {
  if (isAxiosError<{ message?: string; title?: string }>(error)) {
    if (!error.response) return 'Không kết nối được API. Vui lòng thử lại.'
    return error.response.data?.message || error.response.data?.title || `Yêu cầu thất bại (HTTP ${error.response.status}).`
  }
  return error instanceof Error ? error.message : 'Có lỗi không xác định.'
}

export function formatDate(iso: string | null | undefined): string {
  return iso ? new Date(iso).toLocaleString('vi-VN', { hour12: false }) : '—'
}

export function History({ items }: { items: HistoryItem[] }) {
  if (items.length === 0) return <p className="text-sm text-pending">Chưa có hoạt động.</p>
  return <ul className="space-y-2">
    {items.map((item, idx) => <li key={`${item.thoiGian}-${idx}`} className="rounded-lg bg-slate-50 px-3 py-2 text-sm">
      <span className="font-semibold">{item.hanhDong}</span> <span className="text-pending">· {formatDate(item.thoiGian)}</span>
      {item.lyDo && <p className="mt-1 text-slate-600">{item.lyDo}</p>}
    </li>)}
  </ul>
}
