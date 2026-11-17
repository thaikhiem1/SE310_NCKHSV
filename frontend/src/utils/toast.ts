/**
 * Kho thông báo nổi (toast) dùng chung cho toàn ứng dụng.
 * Là kho ngoài React nên gọi được từ cả component lẫn mã không phải component (ví dụ lớp gọi API):
 *   toast.success('Đã lưu.')   toast.error('Không lưu được.', { action: { label: 'Thử lại', onClick } })
 * Hiển thị do <ToastViewport /> đảm nhiệm, đặt một lần ở App.
 */

export type ToastKind = 'success' | 'error' | 'warning' | 'info'

export type ToastAction = { label: string; onClick: () => void }

export type ToastItem = {
  id: number
  kind: ToastKind
  message: string
  /** Khóa chống trùng: cùng khóa đang hiện thì chỉ làm mới thời gian thay vì chồng thêm một thông báo. */
  key: string
  /** Số lần thông báo này đã lặp lại khi còn hiện. */
  count: number
  durationMs: number
  action?: ToastAction
}

export type ToastOptions = {
  /** Mặc định theo loại: thành công 4 giây, thông tin 5 giây, cảnh báo 7 giây, lỗi 8 giây. 0 = giữ đến khi người dùng đóng. */
  durationMs?: number
  key?: string
  action?: ToastAction
}

export const MAX_VISIBLE_TOASTS = 4

const DEFAULT_DURATION: Record<ToastKind, number> = { success: 4000, info: 5000, warning: 7000, error: 8000 }

let nextId = 1
let items: ToastItem[] = []
const listeners = new Set<() => void>()

const emit = () => listeners.forEach(listener => listener())

export function subscribeToasts(listener: () => void) {
  listeners.add(listener)
  return () => { listeners.delete(listener) }
}

export const getToasts = () => items

/** Thêm một thông báo. Trả về id để đóng sớm bằng <code>toast.dismiss(id)</code>. */
export function showToast(kind: ToastKind, message: string, options: ToastOptions = {}): number {
  const text = message.trim()
  if (!text) return -1
  const key = options.key ?? `${kind}:${text}`
  const existing = items.find(item => item.key === key)
  if (existing) {
    // Cùng nội dung đang hiện: tăng bộ đếm và tạo lại đối tượng để hẹn giờ đóng được tính lại.
    items = items.map(item => item.id === existing.id
      ? { ...item, message: text, count: item.count + 1, action: options.action ?? item.action }
      : item)
    emit()
    return existing.id
  }
  const created: ToastItem = {
    id: nextId++, kind, message: text, key, count: 1,
    durationMs: options.durationMs ?? DEFAULT_DURATION[kind], action: options.action,
  }
  // Quá giới hạn thì bỏ thông báo cũ nhất.
  items = [...items, created].slice(-MAX_VISIBLE_TOASTS)
  emit()
  return created.id
}

export function dismissToast(id: number) {
  const next = items.filter(item => item.id !== id)
  if (next.length === items.length) return
  items = next
  emit()
}

export function clearToasts() {
  if (items.length === 0) return
  items = []
  emit()
}

export const toast = {
  success: (message: string, options?: ToastOptions) => showToast('success', message, options),
  error: (message: string, options?: ToastOptions) => showToast('error', message, options),
  warning: (message: string, options?: ToastOptions) => showToast('warning', message, options),
  info: (message: string, options?: ToastOptions) => showToast('info', message, options),
  dismiss: dismissToast,
  clear: clearToasts,
}
