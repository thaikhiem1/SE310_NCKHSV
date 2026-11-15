import { isAxiosError } from 'axios'
import type { HistoryItem } from '../../services/groupResearchService'
import { describeHistory, statusInfo, TONE_CLASS, topicStatusLabel } from '../../utils/topicDisplay'

export const field = 'mt-1 w-full rounded-lg border border-slate-300 bg-white px-3.5 py-2.5 text-base outline-none focus:border-blue-600 focus:ring-2 focus:ring-blue-100'
export const primary = 'rounded-lg bg-primary px-4 py-2.5 text-base font-semibold text-white hover:bg-primary-dark disabled:cursor-not-allowed disabled:opacity-50'
export const secondary = 'rounded-lg border border-slate-300 bg-white px-4 py-2.5 text-base font-medium hover:bg-slate-50 disabled:opacity-50'
export const warning = 'rounded-lg border border-amber-300 bg-amber-50 px-4 py-2.5 text-base font-medium text-amber-800 hover:bg-amber-100 disabled:opacity-50'
export const danger = 'rounded-lg border border-rose-200 bg-rose-50 px-4 py-2.5 text-base font-medium text-rose-700 hover:bg-rose-100 disabled:opacity-50'
export const panel = 'rounded-xl border border-slate-200 bg-white p-5 shadow-sm'

export function statusLabel(status: string): string {
  return topicStatusLabel(status)
}

export function statusBadgeClass(status: string): string {
  return TONE_CLASS[statusInfo(status).tone]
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
    {items.map((item, idx) => {
      const { title, reason } = describeHistory(item)
      return <li key={`${item.thoiGian}-${idx}`} className="rounded-lg bg-slate-50 px-4 py-3 text-base">
        <p className="font-semibold text-slate-900">{title}</p>
        <p className="mt-0.5 text-sm text-pending">
          {item.nguoiThucHien ? `${item.nguoiThucHien} · ` : ''}{formatDate(item.thoiGian)}
        </p>
        {reason && <p className="mt-1 text-slate-700"><span className="font-medium">Ghi chú:</span> {reason}</p>}
      </li>
    })}
  </ul>
}
