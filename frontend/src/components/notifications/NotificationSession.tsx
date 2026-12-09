import { useCallback, useEffect, useState } from 'react'
import type { ReactNode } from 'react'
import { Link, Outlet } from 'react-router-dom'
import type { NotificationUser } from '../../types/notification'
import {
  notificationError,
  notificationService,
} from '../../services/notificationService'

import {
  NotificationContext,
  useNotificationSession,
} from '../../hooks/useNotificationSession'
import { useNotificationBadge } from '../../hooks/useNotificationBadge'

export function NotificationSession({ children }: { children?: ReactNode }) {
  const [user, setUser] = useState<NotificationUser | null>(null)
  const [unread, setUnread] = useState(0)
  const [error, setError] = useState('')
  const [attempt, setAttempt] = useState(0)
  // Có khung chung thì dùng số chưa đọc của chuông để hộp thư và chuông luôn khớp nhau.
  const badge = useNotificationBadge()
  const refreshUnread = useCallback(async () => {
    setUnread(await notificationService.unreadCount())
  }, [])
  useEffect(() => {
    let active = true
    Promise.all([notificationService.me(), notificationService.unreadCount()])
      .then(([me, count]) => {
        if (active) {
          setUser(me)
          setUnread(count)
        }
      })
      .catch((e) => {
        if (active) setError(notificationError(e))
      })
    return () => {
      active = false
    }
  }, [attempt])
  useEffect(() => {
    if (!user) return
    const timer = setInterval(() => {
      void refreshUnread().catch(() => {})
    }, 60000)
    return () => clearInterval(timer)
  }, [user, refreshUnread])
  if (error)
    return (
      <div className="nf-access" role="alert">
        <h1>Chưa thể mở thông báo</h1>
        <p>{error}</p>
        <button
          className="nf-btn nf-primary"
          onClick={() => {
            setError('')
            setAttempt((x) => x + 1)
          }}
        >
          Thử lại
        </button>
        <a href="/">Về trang chủ</a>
      </div>
    )
  if (!user)
    return (
      <div className="nf-access" role="status">
        Đang tải thông tin tài khoản…
      </div>
    )
  return (
    <NotificationContext.Provider
      value={{ user, unread: badge?.unread ?? unread, refreshUnread: badge?.refresh ?? refreshUnread }}
    >
      {children ?? <Outlet />}
    </NotificationContext.Provider>
  )
}

export function NotificationAdminGuard() {
  const { user } = useNotificationSession()
  if (user.vaiTro === 'Admin') return <Outlet />
  return (
    <main className="mx-auto max-w-2xl space-y-4 p-6" role="alert">
      <h1 className="text-2xl font-bold">Không có quyền truy cập</h1>
      <p>Chức năng quản lý mẫu thông báo dành cho Admin.</p>
      <Link to="/notifications" className="text-primary hover:underline">
        Về hộp thông báo
      </Link>
    </main>
  )
}
