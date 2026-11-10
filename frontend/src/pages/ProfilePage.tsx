import { useState, type FormEvent } from 'react'
import { isAxiosError } from 'axios'
import { Navigate } from 'react-router-dom'
import { useAuthSession } from '../hooks/useAuthSession'
import { updateProfileEmail } from '../services/profileService'
import { TEN_VAI_TRO } from '../utils/roleLabels'

const NO_INFO = 'Chưa có thông tin'

function formatExpiry(value: string): string {
  const date = new Date(value)
  return Number.isNaN(date.getTime()) ? NO_INFO : date.toLocaleString('vi-VN')
}

function Field({
  label,
  children,
  note,
}: {
  label: string
  children: React.ReactNode
  note?: string
}) {
  return (
    <div className="grid gap-1 border-b border-gray-100 py-5 last:border-b-0 sm:grid-cols-[200px_1fr] sm:gap-6">
      <dt className="text-base font-medium text-pending">{label}</dt>
      <dd className="min-w-0 text-lg text-ink">
        {children}
        {note && <p className="mt-1 text-sm text-pending">{note}</p>}
      </dd>
    </div>
  )
}

export default function ProfilePage() {
  const { user, signIn } = useAuthSession()
  const [editingEmail, setEditingEmail] = useState(false)
  const [email, setEmail] = useState('')
  const [savingEmail, setSavingEmail] = useState(false)
  const [emailMessage, setEmailMessage] = useState('')
  const [emailError, setEmailError] = useState('')

  if (!user) {
    return <Navigate to="/login" replace />
  }

  const startEditingEmail = () => {
    setEmail(user.email)
    setEmailMessage('')
    setEmailError('')
    setEditingEmail(true)
  }

  const cancelEditingEmail = () => {
    setEditingEmail(false)
    setEmailError('')
  }

  const saveEmail = async (event: FormEvent<HTMLFormElement>) => {
    event.preventDefault()
    setEmailError('')
    setSavingEmail(true)
    try {
      const savedEmail = await updateProfileEmail(email.trim())
      signIn({ ...user, email: savedEmail })
      setEditingEmail(false)
      setEmailMessage('Đã cập nhật email.')
    } catch (error) {
      if (isAxiosError<{ message?: string }>(error) && !error.response) {
        setEmailError('Không kết nối được máy chủ, vui lòng thử lại sau.')
      } else if (isAxiosError<{ message?: string }>(error) && error.response?.data?.message) {
        setEmailError(error.response.data.message)
      } else {
        setEmailError('Không thể cập nhật email, vui lòng thử lại.')
      }
    } finally {
      setSavingEmail(false)
    }
  }

  const roleName = TEN_VAI_TRO[user.role] ?? 'Không xác định'
  const initial = user.fullName?.trim().split(' ').at(-1)?.[0]?.toUpperCase() ?? 'U'

  return (
    <div className="mx-auto max-w-4xl space-y-6">
      {/* Phần đầu: ảnh đại diện chữ cái, họ tên, vai trò */}
      <section className="flex flex-col items-center gap-5 rounded-2xl border border-gray-200 bg-white p-6 text-center shadow-sm sm:flex-row sm:p-8 sm:text-left">
        <div
          className="grid size-20 shrink-0 place-items-center rounded-full bg-primary-soft text-3xl font-bold text-primary"
          aria-hidden="true"
        >
          {initial}
        </div>
        <div className="min-w-0">
          <h1 className="truncate text-2xl font-bold sm:text-3xl">
            {user.fullName || NO_INFO}
          </h1>
          <div className="mt-2 flex flex-wrap items-center justify-center gap-2 sm:justify-start">
            <span className="rounded-full bg-primary-soft px-3 py-1 text-sm font-semibold text-primary">
              {roleName}
            </span>
            {user.khoa && <span className="text-base text-pending">{user.khoa}</span>}
          </div>
        </div>
      </section>

      {/* Thông tin tài khoản */}
      <section className="rounded-2xl border border-gray-200 bg-white p-6 shadow-sm sm:p-8">
        <h2 className="text-xl font-bold">Thông tin tài khoản</h2>
        <p className="mt-1 text-base text-pending">
          Thông tin do nhà trường quản lý. Bạn chỉ có thể cập nhật email liên hệ.
        </p>

        <dl className="mt-4">
          <Field label="Họ tên" note="Chỉ đọc">
            {user.fullName || NO_INFO}
          </Field>

          <Field label="Email">
            {editingEmail ? (
              <form onSubmit={saveEmail} className="space-y-3">
                <input
                  aria-label="Email"
                  aria-describedby={emailError ? 'profile-email-error' : undefined}
                  aria-invalid={Boolean(emailError)}
                  autoFocus
                  className="block w-full max-w-md rounded-lg border border-gray-300 bg-white px-4 py-2.5 text-base outline-none focus:border-primary focus:ring-2 focus:ring-primary/20 disabled:opacity-60"
                  type="email"
                  maxLength={254}
                  required
                  value={email}
                  disabled={savingEmail}
                  onChange={(event) => setEmail(event.target.value)}
                />
                {emailError && (
                  <p id="profile-email-error" role="alert" className="text-base text-danger">
                    {emailError}
                  </p>
                )}
                <div className="flex gap-3">
                  <button
                    type="submit"
                    disabled={savingEmail}
                    className="rounded-lg bg-primary px-5 py-2.5 text-base font-medium text-white transition-colors hover:bg-primary-dark disabled:cursor-wait disabled:opacity-60"
                  >
                    {savingEmail ? 'Đang lưu...' : 'Lưu'}
                  </button>
                  <button
                    type="button"
                    onClick={cancelEditingEmail}
                    disabled={savingEmail}
                    className="rounded-lg border border-gray-300 px-5 py-2.5 text-base font-medium text-ink transition-colors hover:bg-page disabled:opacity-60"
                  >
                    Hủy
                  </button>
                </div>
              </form>
            ) : (
              <div className="flex flex-wrap items-center gap-x-4 gap-y-2">
                <span className="break-all">{user.email || NO_INFO}</span>
                <button
                  type="button"
                  onClick={startEditingEmail}
                  className="rounded-lg border border-gray-300 px-4 py-1.5 text-base font-medium text-primary transition-colors hover:bg-primary-soft"
                >
                  Sửa
                </button>
                {emailMessage && (
                  <p role="status" className="basis-full text-base text-success">
                    {emailMessage}
                  </p>
                )}
              </div>
            )}
          </Field>

          <Field label="Khoa" note="Chỉ đọc">
            {user.khoa || NO_INFO}
          </Field>

          <Field label="Vai trò" note="Chỉ đọc">
            {roleName}
          </Field>

          <Field label="Phiên đăng nhập hết hạn">{formatExpiry(user.expiresAt)}</Field>
        </dl>
      </section>
    </div>
  )
}
