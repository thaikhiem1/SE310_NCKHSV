import { useState, type FormEvent } from 'react'
import { isAxiosError } from 'axios'
import { Link, useNavigate } from 'react-router-dom'

import { useAuthSession } from '../hooks/useAuthSession'
import { login } from '../services/authService'
import { PATHS } from '../routes/paths'
import { getHomePathByRole } from '../utils/roleRoutes'

const DEFAULT_MESSAGE = 'Lịch sử đăng nhập sẽ được ghi nhận.'

function getErrorMessage(error: unknown): string {
  if (isAxiosError<{ message?: string }>(error)) {
    if (!error.response) return 'Không kết nối được máy chủ, vui lòng thử lại sau.'
    if (error.response.data?.message) return error.response.data.message
  }
  return 'Đăng nhập thất bại, vui lòng thử lại.'
}

const inputClass =
  'mt-2 block w-full rounded-lg border border-gray-300 bg-white px-4 py-3 text-base text-ink outline-none placeholder:text-pending focus:border-primary focus:ring-2 focus:ring-primary/20'

export default function Login() {
  const navigate = useNavigate()
  const { signIn } = useAuthSession()
  const [idNumber, setIdNumber] = useState('')
  const [password, setPassword] = useState('')
  const [isSubmitting, setIsSubmitting] = useState(false)
  const [message, setMessage] = useState(DEFAULT_MESSAGE)
  const [isError, setIsError] = useState(false)

  const handleSubmit = async (event: FormEvent<HTMLFormElement>) => {
    event.preventDefault()
    setIsSubmitting(true)
    setIsError(false)
    setMessage('Đang kết nối đến hệ thống...')

    try {
      const user = await login({ idNumber: idNumber.trim(), password })
      signIn(user)
      navigate(user.phaiDoiMatKhau ? PATHS.changePassword : getHomePathByRole(user.role), { replace: true })
    } catch (error) {
      setIsError(true)
      setMessage(getErrorMessage(error))
    } finally {
      setIsSubmitting(false)
    }
  }

  return (
    <main className="grid min-h-dvh bg-page text-ink md:grid-cols-[45%_55%]">
      <section className="flex min-h-56 flex-col justify-center bg-primary-dark px-8 py-12 text-white sm:px-12 md:min-h-dvh md:px-16">
        <h1 className="text-3xl font-bold uppercase leading-tight lg:text-4xl">
          Quản lý đề tài nghiên cứu khoa học sinh viên
        </h1>
        <p className="mt-4 text-lg text-white/80">
          Một cổng truy cập cho mọi vai trò học thuật
        </p>
      </section>

      <section className="flex items-center justify-center px-6 py-12 sm:px-10">
        <div className="w-full max-w-md rounded-2xl border border-gray-200 bg-white p-8 shadow-sm">
          <h2 className="text-3xl font-bold">Đăng nhập</h2>
          <p className="mt-2 text-base text-pending">
            Sử dụng tài khoản do nhà trường cấp
          </p>

          <form className="mt-8 space-y-5" onSubmit={handleSubmit}>
            <label className="block text-base font-medium">
              Mã số
              <input
                autoComplete="username"
                className={inputClass}
                name="idNumber"
                onChange={(event) => setIdNumber(event.target.value)}
                placeholder="Nhập mã số"
                required
                type="text"
                value={idNumber}
              />
            </label>

            <label className="block text-base font-medium">
              Mật khẩu
              <input
                autoComplete="current-password"
                className={inputClass}
                name="password"
                onChange={(event) => setPassword(event.target.value)}
                placeholder="Nhập mật khẩu"
                required
                type="password"
                value={password}
              />
            </label>

            <button
              className="block w-full rounded-lg bg-primary px-6 py-3.5 text-lg font-medium text-white transition-colors hover:bg-primary-dark focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-primary disabled:cursor-wait disabled:opacity-70"
              disabled={isSubmitting}
              type="submit"
            >
              {isSubmitting ? 'Đang kết nối...' : 'Đăng nhập'}
            </button>

            <p
              aria-live="polite"
              className={`text-base ${isError ? 'text-danger' : 'text-pending'}`}
            >
              {message}
            </p>
          </form>

          <Link
            to="/"
            className="mt-6 inline-block text-base font-medium text-primary hover:underline"
          >
            ← Về trang giới thiệu
          </Link>
        </div>
      </section>
    </main>
  )
}
