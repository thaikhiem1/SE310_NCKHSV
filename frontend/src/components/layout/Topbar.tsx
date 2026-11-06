import { useContext } from 'react'
import { NotificationContext } from '../../hooks/useNotificationSession'
import NotificationBell from '../notifications/NotificationBell'

const TEN_VAI_TRO: Record<string, string> = {
  SinhVien: 'Sinh viên',
  GiangVien: 'Giảng viên',
  Khoa: 'Khoa',
  Admin: 'Quản trị viên',
}

type TopbarProps = {
  title: string
  roleLabel?: string
  onMenuClick: () => void
}

export default function AdminTopbar({ title, roleLabel, onMenuClick }: TopbarProps) {
  const session = useContext(NotificationContext)
  return (
    <header className="flex items-center justify-between gap-3 border-b border-gray-200 bg-white px-4 py-3 sm:px-6">
      <div className="flex min-w-0 items-center gap-3">
        <button
          type="button"
          onClick={onMenuClick}
          className="rounded-lg p-2 text-ink hover:bg-page lg:hidden"
          aria-label="Mở menu"
        >
          <svg
            className="size-6"
            fill="none"
            stroke="currentColor"
            strokeWidth="2"
            viewBox="0 0 24 24"
          >
            <path strokeLinecap="round" d="M4 6h16M4 12h16M4 18h16" />
          </svg>
        </button>
        <h2 className="truncate text-xl font-bold sm:text-2xl">{title}</h2>
      </div>

      <div className="flex shrink-0 items-center gap-2 sm:gap-3">
        <span className="hidden rounded-lg border border-gray-200 bg-page px-4 py-2.5 text-sm font-medium uppercase sm:inline-block">
          {roleLabel ?? TEN_VAI_TRO[session?.user.vaiTro ?? ''] ?? session?.user.vaiTro ?? ''} ▾
        </span>
        <NotificationBell />
        <span
          title={session?.user.hoTen}
          className="grid size-9 place-items-center rounded-full bg-primary-soft text-base font-bold text-primary"
        >
          {session?.user.hoTen.trim().split(' ').at(-1)?.[0] ?? 'U'}
        </span>
      </div>
    </header>
  )
}
