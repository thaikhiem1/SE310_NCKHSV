import { useEffect, useId, useRef, useState } from 'react'
import { Link, useNavigate } from 'react-router-dom'
import { useNotificationBadge } from '../../hooks/useNotificationBadge'
import { PATHS } from '../../routes/paths'
import type { NotificationItem } from '../../types/notification'
import { notificationTarget, relativeTime } from '../../utils/notificationDisplay'
import { BellIcon } from './NotificationParts'

/** Chuông thông báo: số đỏ chưa đọc, bấm mở danh sách mới nhất; bấm một thông báo là đọc luôn và đi tới nơi liên quan. */
export default function NotificationBell() {
  const badge = useNotificationBadge()
  const navigate = useNavigate()
  const [open, setOpen] = useState(false)
  const root = useRef<HTMLDivElement>(null)
  const button = useRef<HTMLButtonElement>(null)
  const panelId = useId()

  useEffect(() => {
    if (!open) return
    const onPointer = (event: PointerEvent) => {
      if (event.target instanceof Node && !root.current?.contains(event.target)) setOpen(false)
    }
    const onKey = (event: KeyboardEvent) => {
      if (event.key === 'Escape') { setOpen(false); button.current?.focus() }
    }
    document.addEventListener('pointerdown', onPointer)
    document.addEventListener('keydown', onKey)
    return () => {
      document.removeEventListener('pointerdown', onPointer)
      document.removeEventListener('keydown', onKey)
    }
  }, [open])

  // Không có phiên thông báo (ví dụ trang chưa đăng nhập): chuông chỉ là liên kết tới hộp thư.
  if (!badge) {
    return (
      <Link to={PATHS.notifications} aria-label="Mở thông báo"
        className="relative grid size-9 place-items-center rounded-full bg-primary-soft text-primary">
        <BellIcon />
      </Link>
    )
  }

  const { unread, recent, loaded } = badge
  const choose = (item: NotificationItem) => {
    void badge.markRead(item)
    setOpen(false)
    const target = notificationTarget(item)
    navigate(target ?? PATHS.notifications)
  }

  return (
    <div ref={root} className="relative">
      <button ref={button} type="button" aria-haspopup="true" aria-expanded={open} aria-controls={open ? panelId : undefined}
        aria-label={unread > 0 ? `Thông báo, ${unread} chưa đọc` : 'Thông báo'}
        onClick={() => { setOpen(value => !value); if (!open) void badge.refresh() }}
        className="relative grid size-9 place-items-center rounded-full bg-primary-soft text-primary hover:bg-primary/15 focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-primary">
        <BellIcon />
        {unread > 0 && (
          <span aria-hidden className="absolute -right-1.5 -top-1.5 grid min-w-5 place-items-center rounded-full border-2 border-white bg-danger px-1 text-xs font-bold leading-4 text-white">
            {unread > 99 ? '99+' : unread}
          </span>
        )}
      </button>

      {open && (
        <div id={panelId} role="region" aria-label="Thông báo mới nhất"
          className="absolute right-0 top-full z-50 mt-2 w-[min(24rem,calc(100vw-2rem))] overflow-hidden rounded-xl border border-slate-200 bg-white shadow-xl">
          <div className="flex items-center justify-between gap-3 border-b border-slate-100 px-4 py-3">
            <p className="text-base font-semibold">Thông báo{unread > 0 && <span className="ml-2 rounded-full bg-danger px-2 py-0.5 text-sm font-bold text-white">{unread}</span>}</p>
            <button type="button" disabled={unread === 0} onClick={() => void badge.markAllRead()}
              className="text-sm font-medium text-primary hover:underline disabled:cursor-not-allowed disabled:text-slate-400 disabled:no-underline">
              Đánh dấu tất cả đã đọc
            </button>
          </div>

          <div className="max-h-96 overflow-y-auto">
            {!loaded ? (
              <div className="space-y-2 p-4" aria-busy="true">{[1, 2, 3].map(i => <div key={i} className="h-12 animate-pulse rounded-lg bg-slate-200/70" />)}</div>
            ) : recent.length === 0 ? (
              <p className="p-8 text-center text-base text-slate-500">Bạn chưa có thông báo nào.</p>
            ) : (
              <ul>
                {recent.map(item => (
                  <li key={item.maThongBao}>
                    <button type="button" onClick={() => choose(item)}
                      className={`flex w-full items-start gap-3 border-b border-slate-100 px-4 py-3 text-left hover:bg-slate-50 focus-visible:bg-slate-50 focus-visible:outline-none ${item.daDoc ? '' : 'bg-primary-soft/40'}`}>
                      <span aria-hidden className={`mt-1.5 size-2.5 shrink-0 rounded-full ${item.daDoc ? 'bg-transparent' : 'bg-primary'}`} />
                      <span className="min-w-0 flex-1">
                        <span className={`block text-base leading-snug ${item.daDoc ? 'font-normal text-slate-700' : 'font-semibold text-ink'}`}>{item.tieuDe}</span>
                        <span className="mt-0.5 line-clamp-2 block text-sm text-slate-600">{item.noiDung}</span>
                        <span className="mt-1 block text-xs text-slate-500">{relativeTime(item.ngayTao)}{!item.daDoc && <span className="sr-only"> (chưa đọc)</span>}</span>
                      </span>
                    </button>
                  </li>
                ))}
              </ul>
            )}
          </div>

          <Link to={PATHS.notifications} onClick={() => setOpen(false)}
            className="block border-t border-slate-100 px-4 py-3 text-center text-base font-medium text-primary hover:bg-slate-50">
            Xem tất cả thông báo
          </Link>
        </div>
      )}
    </div>
  )
}
