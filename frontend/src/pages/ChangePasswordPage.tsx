import { useState, type FormEvent } from 'react'
import { isAxiosError } from 'axios'
import { Navigate, useNavigate } from 'react-router-dom'
import { useAuthSession } from '../hooks/useAuthSession'
import { changePassword } from '../services/authService'
import { PATHS } from '../routes/paths'
import { getHomePathByRole } from '../utils/roleRoutes'

const inputClass =
  'mt-2 block w-full rounded-lg border border-gray-300 bg-white px-4 py-3 text-base text-ink outline-none placeholder:text-pending focus:border-primary focus:ring-2 focus:ring-primary/20'

export default function ChangePasswordPage() {
  const navigate = useNavigate()
  const { user, signIn, signOut } = useAuthSession()

  const [currentPassword, setCurrentPassword] = useState('')
  const [newPassword, setNewPassword] = useState('')
  const [confirmPassword, setConfirmPassword] = useState('')
  const [busy, setBusy] = useState(false)
  const [error, setError] = useState('')

  if (!user) return <Navigate to={PATHS.login} replace />

  const handleSubmit = async (e: FormEvent<HTMLFormElement>) => {
    e.preventDefault()
    setError('')

    if (newPassword.length < 8 || newPassword.length > 128) {
      setError('Mật khẩu mới phải từ 8 đến 128 ký tự.')
      return
    }
    if (newPassword !== confirmPassword) {
      setError('Xác nhận mật khẩu mới không khớp.')
      return
    }
    if (newPassword === currentPassword) {
      setError('Mật khẩu mới không được trùng với mật khẩu tạm hiện tại.')
      return
    }

    setBusy(true)
    try {
      const updatedSession = await changePassword({
        matKhauHienTai: currentPassword,
        matKhauMoi: newPassword,
      })
      signIn(updatedSession)
      navigate(getHomePathByRole(updatedSession.role), { replace: true })
    } catch (err) {
      if (isAxiosError<{ message?: string }>(err) && err.response?.data?.message) {
        setError(err.response.data.message)
      } else {
        setError('Đổi mật khẩu thất bại, vui lòng thử lại.')
      }
    } finally {
      setBusy(false)
    }
  }

  return (
    <main className="flex min-h-dvh items-center justify-center bg-page px-6 py-12 text-ink">
      <div className="w-full max-w-md rounded-2xl border border-gray-200 bg-white p-8 shadow-sm">
        <p className="text-xs font-semibold uppercase tracking-wider text-amber-700">Bảo mật tài khoản</p>
        <h1 className="mt-1 text-2xl font-bold">Đổi mật khẩu lần đầu</h1>
        <p className="mt-2 text-sm text-pending">
          Xin chào <b>{user.fullName}</b>. Tài khoản đang sử dụng mật khẩu tạm do quản trị viên cấp, vui lòng đổi sang mật khẩu riêng trước khi tiếp tục.
        </p>

        {error && (
          <p role="alert" className="mt-4 rounded-lg border border-red-200 bg-red-50 p-3 text-sm text-red-700">
            {error}
          </p>
        )}

        <form onSubmit={(e) => void handleSubmit(e)} className="mt-5 space-y-4">
          <label className="block text-sm font-semibold">
            Mật khẩu tạm / hiện tại *
            <input
              type="password"
              required
              autoComplete="current-password"
              className={inputClass}
              value={currentPassword}
              onChange={(e) => setCurrentPassword(e.target.value)}
            />
          </label>
          <label className="block text-sm font-semibold">
            Mật khẩu mới (8–128 ký tự) *
            <input
              type="password"
              required
              minLength={8}
              maxLength={128}
              autoComplete="new-password"
              className={inputClass}
              value={newPassword}
              onChange={(e) => setNewPassword(e.target.value)}
            />
          </label>
          <label className="block text-sm font-semibold">
            Xác nhận mật khẩu mới *
            <input
              type="password"
              required
              minLength={8}
              maxLength={128}
              autoComplete="new-password"
              className={inputClass}
              value={confirmPassword}
              onChange={(e) => setConfirmPassword(e.target.value)}
            />
          </label>

          <button
            type="submit"
            disabled={busy}
            className="w-full rounded-lg bg-primary px-4 py-3 text-base font-semibold text-white hover:bg-primary-dark disabled:opacity-50"
          >
            {busy ? 'Đang cập nhật...' : 'Xác nhận đổi mật khẩu'}
          </button>
          <button
            type="button"
            disabled={busy}
            onClick={() => void signOut()}
            className="w-full rounded-lg border border-gray-300 px-4 py-2.5 text-sm font-medium text-slate-700 hover:bg-slate-50"
          >
            Đăng xuất
          </button>
        </form>
      </div>
    </main>
  )
}
