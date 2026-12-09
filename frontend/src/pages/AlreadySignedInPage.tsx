import { useState } from 'react'
import { Link } from 'react-router-dom'
import { useAuthSession } from '../hooks/useAuthSession'
import { getErrorMessage } from '../utils/getErrorMessage'
import { getHomePathByRole } from '../utils/roleRoutes'

/** Hiện khi người đã đăng nhập mở lại /login: chọn quay lại hệ thống hoặc đăng xuất. */
export default function AlreadySignedInPage() {
  const { user, signOut } = useAuthSession()
  const [signingOut, setSigningOut] = useState(false)
  const [error, setError] = useState('')

  if (!user) return null

  const handleSignOut = async () => {
    setSigningOut(true)
    setError('')
    try {
      // Sau khi đăng xuất, trang /login tự hiện lại form đăng nhập.
      await signOut()
    } catch (err) {
      setError(`Đăng xuất thất bại: ${getErrorMessage(err)}`)
      setSigningOut(false)
    }
  }

  return (
    <main className="grid min-h-dvh place-items-center bg-page p-6 text-ink">
      <div className="w-full max-w-lg rounded-2xl border border-gray-200 bg-white shadow-sm">
        <h1 className="border-b border-gray-200 px-6 py-5 text-2xl font-bold">Đăng xuất?</h1>
        <p className="px-6 py-5 text-lg">
          Bạn đã đăng nhập với tên <strong>{user.fullName}</strong>, cần đăng xuất trước khi đăng
          nhập làm người dùng khác.
        </p>
        {error && (
          <p role="alert" className="px-6 pb-4 text-base text-danger">
            {error}
          </p>
        )}
        <div className="flex flex-wrap justify-end gap-3 border-t border-gray-200 px-6 py-5">
          <Link
            to={getHomePathByRole(user.role)}
            className="rounded-lg border border-gray-300 px-5 py-2.5 text-base font-medium transition-colors hover:bg-page"
          >
            Quay lại hệ thống
          </Link>
          <button
            type="button"
            onClick={() => void handleSignOut()}
            disabled={signingOut}
            className="rounded-lg bg-primary px-5 py-2.5 text-base font-medium text-white transition-colors hover:bg-primary-dark disabled:cursor-wait disabled:opacity-60"
          >
            {signingOut ? 'Đang đăng xuất…' : 'Đăng xuất'}
          </button>
        </div>
      </div>
    </main>
  )
}
