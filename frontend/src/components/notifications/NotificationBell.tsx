import { useContext } from 'react'
import { Link } from 'react-router-dom'
import { NotificationContext } from '../../hooks/useNotificationSession'
import { PATHS } from '../../routes/paths'
import { BellIcon } from './NotificationParts'

// Có thể đặt trong topbar chung; vẫn là link tới hộp thư nếu chưa có session UC48.
export default function NotificationBell() {
  const session = useContext(NotificationContext)
  const unread = session?.unread
  return (
    <Link
      to={PATHS.notifications}
      className="relative grid size-9 place-items-center rounded-full bg-primary-soft text-primary"
      aria-label={
        unread === undefined ? 'Mở thông báo' : `${unread} thông báo chưa đọc`
      }
    >
      <BellIcon />
      {unread !== undefined && unread > 0 && (
        <span className="absolute -right-1 -top-1 min-w-4 rounded-full bg-danger px-1 text-center text-xs font-bold text-white">
          {unread > 99 ? '99+' : unread}
        </span>
      )}
    </Link>
  )
}
