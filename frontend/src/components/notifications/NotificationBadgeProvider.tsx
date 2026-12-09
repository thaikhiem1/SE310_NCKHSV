import { useCallback, useEffect, useMemo, useRef, useState } from 'react'
import type { ReactNode } from 'react'
import { NotificationBadgeContext, type NotificationBadge } from '../../hooks/useNotificationBadge'
import { notificationError, notificationService } from '../../services/notificationService'
import type { NotificationItem } from '../../types/notification'
import { toast } from '../../utils/toast'

const RECENT_COUNT = 8
const POLL_MS = 60_000

/**
 * Cấp số chưa đọc và danh sách thông báo mới nhất cho toàn khung đã đăng nhập, để chuông luôn có số đỏ
 * ở mọi trang (không chỉ trong trang thông báo). Tự làm mới mỗi phút và khi quay lại cửa sổ.
 */
export default function NotificationBadgeProvider({ children }: { children: ReactNode }) {
  const [unread, setUnread] = useState(0)
  const [recent, setRecent] = useState<NotificationItem[]>([])
  const [loaded, setLoaded] = useState(false)
  const alive = useRef(true)

  const refresh = useCallback(async () => {
    try {
      const [count, page] = await Promise.all([
        notificationService.unreadCount(),
        notificationService.list({ page: 1, pageSize: RECENT_COUNT }),
      ])
      if (!alive.current) return
      setUnread(count)
      setRecent(page.items)
      setLoaded(true)
    } catch {
      // Lỗi mạng đã có thông báo chung ở lớp gọi API; chuông giữ số cũ.
    }
  }, [])

  useEffect(() => {
    alive.current = true
    void refresh()
    const timer = setInterval(() => void refresh(), POLL_MS)
    const onVisible = () => { if (document.visibilityState === 'visible') void refresh() }
    document.addEventListener('visibilitychange', onVisible)
    return () => {
      alive.current = false
      clearInterval(timer)
      document.removeEventListener('visibilitychange', onVisible)
    }
  }, [refresh])

  const markRead = useCallback(async (item: NotificationItem) => {
    if (item.daDoc) return
    setRecent(list => list.map(x => x.maThongBao === item.maThongBao ? { ...x, daDoc: true } : x))
    setUnread(count => Math.max(0, count - 1))
    try {
      await notificationService.read(item.maThongBao)
    } catch (e) {
      toast.error(notificationError(e))
      await refresh()
    }
  }, [refresh])

  const markAllRead = useCallback(async () => {
    try {
      await notificationService.readAll()
      setRecent(list => list.map(x => ({ ...x, daDoc: true })))
      setUnread(0)
    } catch (e) {
      toast.error(notificationError(e))
      await refresh()
    }
  }, [refresh])

  const value = useMemo<NotificationBadge>(
    () => ({ unread, recent, loaded, refresh, markRead, markAllRead }),
    [unread, recent, loaded, refresh, markRead, markAllRead],
  )
  return <NotificationBadgeContext.Provider value={value}>{children}</NotificationBadgeContext.Provider>
}
