import { isAxiosError } from 'axios'
import type { HistoryItem } from '../../services/groupResearchService'

export const field = 'mt-1 w-full rounded-lg border border-slate-300 bg-white px-3 py-2 text-sm outline-none focus:border-blue-600 focus:ring-2 focus:ring-blue-100'
export const primary = 'rounded-lg bg-primary px-4 py-2 text-sm font-semibold text-white hover:bg-primary-dark disabled:cursor-not-allowed disabled:opacity-50'
export const secondary = 'rounded-lg border border-slate-300 bg-white px-4 py-2 text-sm font-medium hover:bg-slate-50 disabled:opacity-50'
export const danger = 'rounded-lg border border-rose-200 bg-rose-50 px-4 py-2 text-sm font-medium text-rose-700 hover:bg-rose-100 disabled:opacity-50'
export const panel = 'rounded-xl border border-slate-200 bg-white p-5 shadow-sm'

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
