import { createContext, useContext } from 'react'
import type { NotificationItem } from '../types/notification'

/** Số thông báo chưa đọc và vài thông báo mới nhất, dùng chung cho chuông ở thanh trên cùng và hộp thư. */
export type NotificationBadge = {
  unread: number
  recent: NotificationItem[]
  loaded: boolean
  refresh: () => Promise<void>
  /** Đọc luôn khi mở: cập nhật ngay trên màn hình, gửi máy chủ ở nền, lỗi thì hoàn lại. */
  markRead: (item: NotificationItem) => Promise<void>
  markAllRead: () => Promise<void>
}

export const NotificationBadgeContext = createContext<NotificationBadge | null>(null)

export const useNotificationBadge = () => useContext(NotificationBadgeContext)
