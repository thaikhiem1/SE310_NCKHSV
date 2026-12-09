export const channelLabels: Record<string, string> = {
  TrongHeThong: 'Trong hệ thống',
  Email: 'Email mock',
  ZaloZNS: 'Zalo ZNS mock',
}

export { formatDateTime as formatNotificationDate } from './formatDateTime'

/** "Vừa xong", "5 phút trước", "2 giờ trước", "3 ngày trước"; quá 7 ngày thì ghi ngày giờ đầy đủ. */
export function relativeTime(iso: string, now: number = Date.now()): string {
  const time = new Date(iso).getTime()
  if (Number.isNaN(time)) return iso
  const minutes = Math.floor((now - time) / 60_000)
  if (minutes < 1) return 'Vừa xong'
  if (minutes < 60) return `${minutes} phút trước`
  const hours = Math.floor(minutes / 60)
  if (hours < 24) return `${hours} giờ trước`
  const days = Math.floor(hours / 24)
  if (days <= 7) return `${days} ngày trước`
  return formatNotificationDateOnly(iso)
}

function formatNotificationDateOnly(iso: string) {
  return new Date(iso).toLocaleDateString('vi-VN', { timeZone: 'Asia/Ho_Chi_Minh' })
}

/** Trang liên quan của một thông báo (nếu có) để bấm vào là đến thẳng nơi cần xử lý. */
export function notificationTarget(item: { loaiDoiTuong: string | null; maDoiTuong: number | null }): string | null {
  if (item.loaiDoiTuong === 'DeTai' && item.maDoiTuong) return `/topics/${item.maDoiTuong}`
  if (item.loaiDoiTuong === 'NhomSinhVien') return '/sinhvien/group-topic/my-group'
  return null
}
