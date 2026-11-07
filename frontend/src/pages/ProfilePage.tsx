import { useState, type FormEvent } from 'react'
import { isAxiosError } from 'axios'
import { Navigate } from 'react-router-dom'
import { useAuthSession } from '../hooks/useAuthSession'
import { updateProfileEmail } from '../services/profileService'
import { TEN_VAI_TRO } from '../utils/roleLabels'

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

  const attributes = [
    { property: 'Họ tên', value: user.fullName || 'Chưa có thông tin' },
    { property: 'Email', value: user.email || 'Chưa có thông tin' },
    { property: 'Đơn vị', value: 'Chưa có thông tin' },
    { property: 'Vai trò', value: TEN_VAI_TRO[user.role] ?? 'Không xác định' },
  ]

  return (
    <div className="min-h-screen bg-slate-50 p-6 font-sans">
      <div className="mb-4 text-sm text-gray-500">
        Xem thông tin cá nhân
      </div>

      <div className="bg-white rounded-xl border border-gray-200 shadow-sm p-8 max-w-6xl">
        <h1 className="text-xl font-bold text-gray-900 mb-8">
          Thông tin cá nhân
        </h1>

        <div className="w-full">
          <div className="grid grid-cols-3 bg-slate-50 text-sm font-semibold text-gray-600 px-6 py-4 rounded-lg mb-2">
            <div>Thuộc tính</div>
            <div>Giá trị</div>
            <div>Quyền sửa</div>
          </div>

          <div className="flex flex-col">
            {attributes.map((attr, index) => (
              <div
                key={attr.property}
                className={`grid grid-cols-3 px-6 py-5 text-sm text-gray-800 ${
                  index !== attributes.length - 1 ? 'border-b border-gray-100' : ''
                }`}
              >
                <div className="font-normal">{attr.property}</div>
                <div>
                  {attr.property === 'Email' && editingEmail ? (
                    <form id="profile-email-form" onSubmit={saveEmail}>
                      <input
                        aria-label="Email"
                        aria-describedby={emailError ? 'profile-email-error' : undefined}
                        aria-invalid={Boolean(emailError)}
                        autoFocus
                        className="w-11/12 rounded border border-gray-300 px-2 py-1"
                        type="email"
                        maxLength={254}
                        required
                        value={email}
                        disabled={savingEmail}
                        onChange={(event) => setEmail(event.target.value)}
                      />
                      {emailError && <p id="profile-email-error" role="alert" className="mt-1 text-red-600">{emailError}</p>}
                    </form>
                  ) : (
                    <>
                      {attr.value}
                      {attr.property === 'Email' && emailMessage && (
                        <p role="status" className="mt-1 text-green-700">{emailMessage}</p>
                      )}
                    </>
                  )}
                </div>
                <div className="text-gray-600">
                  {attr.property !== 'Email' ? 'Chỉ đọc' : editingEmail ? (
                    <div className="flex gap-3">
                      <button type="submit" form="profile-email-form" disabled={savingEmail} className="text-blue-700 disabled:opacity-50">
                        {savingEmail ? 'Đang lưu...' : 'Lưu'}
                      </button>
                      <button type="button" onClick={cancelEditingEmail} disabled={savingEmail} className="disabled:opacity-50">
                        Hủy
                      </button>
                    </div>
                  ) : (
                    <button type="button" onClick={startEditingEmail} className="text-blue-700 hover:underline">
                      Được sửa
                    </button>
                  )}
                </div>
              </div>
            ))}
          </div>
        </div>
      </div>
    </div>
  )
}
