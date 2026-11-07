import { useContext, useEffect, useId, useRef, useState } from 'react'
import { Link, useNavigate } from 'react-router-dom'
import { NotificationContext } from '../../hooks/useNotificationSession'
import { useAuthSession } from '../../hooks/useAuthSession'
import { VaiTroHeThong } from '../../types/auth'
import { getErrorMessage } from '../../utils/getErrorMessage'
import NotificationBell from '../notifications/NotificationBell'

const TEN_VAI_TRO: Record<string, string> = {
  [VaiTroHeThong.SinhVien]: 'Sinh viên',
  [VaiTroHeThong.GiangVien]: 'Giảng viên',
  [VaiTroHeThong.Khoa]: 'Khoa',
  [VaiTroHeThong.Admin]: 'Quản trị viên',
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

export default function Topbar({ title, roleLabel, onMenuClick }: TopbarProps) {
  const session = useContext(NotificationContext)
  const { user, signOut } = useAuthSession()
  const navigate = useNavigate()
  const [menuOpen, setMenuOpen] = useState(false)
  const [signingOut, setSigningOut] = useState(false)
  const [logoutError, setLogoutError] = useState('')
  const menuRef = useRef<HTMLDivElement>(null)
  const buttonRef = useRef<HTMLButtonElement>(null)
  const menuId = useId()

  useEffect(() => {
    if (!menuOpen) return

    const handlePointerDown = (event: PointerEvent) => {
      if (event.target instanceof Node && !menuRef.current?.contains(event.target)) {
        setMenuOpen(false)
      }
    }
    const handleKeyDown = (event: KeyboardEvent) => {
      if (event.key === 'Escape') {
        setMenuOpen(false)
        buttonRef.current?.focus()
      }
    }

    document.addEventListener('pointerdown', handlePointerDown)
    document.addEventListener('keydown', handleKeyDown)
    return () => {
      document.removeEventListener('pointerdown', handlePointerDown)
      document.removeEventListener('keydown', handleKeyDown)
    }
  }, [menuOpen])

  const handleLogout = async () => {
    setSigningOut(true)
    setLogoutError('')
    try {
      await signOut()
      navigate('/login', { replace: true })
    } catch (error) {
      setLogoutError(`Đăng xuất thất bại: ${getErrorMessage(error)}`)
    } finally {
      setSigningOut(false)
    }
  }

  const notificationUser = session?.user
  const displayName = user?.fullName ?? notificationUser?.hoTen
  const displayRole =
    (user && TEN_VAI_TRO[user.role]) ??
    roleLabel ??
    (notificationUser &&
      (TEN_VAI_TRO[notificationUser.vaiTro] ?? notificationUser.vaiTro)) ??
    ''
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
          {displayRole} ▾
        </span>
        <NotificationBell />
        <div ref={menuRef} className="relative">
          <button
            ref={buttonRef}
            type="button"
            title={displayName}
            aria-label="Menu tài khoản"
            aria-expanded={menuOpen}
            aria-controls={menuOpen ? menuId : undefined}
            onClick={() => setMenuOpen((open) => !open)}
            className="grid size-9 place-items-center rounded-full bg-primary-soft text-base font-bold text-primary transition-colors hover:bg-primary/20 active:bg-primary/30 aria-expanded:bg-primary/20 focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-primary"
          >
            {displayName?.trim().split(' ').at(-1)?.[0] ?? 'U'}
          </button>
          {menuOpen && (
            <div
              id={menuId}
              className="absolute right-0 z-50 mt-2 w-56 rounded-lg border border-gray-200 bg-white py-1 shadow-lg"
            >
              <Link
                to="/profile"
                onClick={() => setMenuOpen(false)}
                className="block px-4 py-2 text-sm text-ink hover:bg-page focus-visible:bg-page"
              >
                Thông tin cá nhân
              </Link>
              <button
                type="button"
                onClick={() => void handleLogout()}
                disabled={signingOut}
                className="block w-full px-4 py-2 text-left text-sm text-ink hover:bg-page focus-visible:bg-page disabled:cursor-wait disabled:opacity-60"
              >
                {signingOut ? 'Đang đăng xuất…' : 'Đăng xuất'}
              </button>
              {logoutError && (
                <p role="alert" className="px-4 py-2 text-sm text-red-600">
                  {logoutError}
                </p>
              )}
            </div>
          )}
        </div>
      </div>
    </header>
  )
}
