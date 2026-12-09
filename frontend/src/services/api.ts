import axios from 'axios'
import { clearAuthUser, getAuthUser } from '../utils/authStorage'
import { toast } from '../utils/toast'

export const api = axios.create({
  baseURL: import.meta.env.VITE_API_BASE_URL ||
    (import.meta.env.DEV ? 'http://localhost:5000/api' : '/api'),
  headers: { 'Content-Type': 'application/json' },
})

api.interceptors.request.use((config) => {
  const user = getAuthUser()
  if (user?.accessToken) {
    config.headers.Authorization = `Bearer ${user.accessToken}`
  }
  return config
})

api.interceptors.response.use(
  (response) => response,
  (error: unknown) => {
    if (
      axios.isAxiosError(error) &&
      error.response?.status === 401 &&
      !error.config?.url?.endsWith('/auth/login')
    ) {
      clearAuthUser()
      if (window.location.pathname !== '/login') {
        window.location.assign('/login')
      }
    }
    // Mất kết nối máy chủ hoặc cơ sở dữ liệu: báo một lần dùng chung (cùng khóa nên không chồng thông báo).
    // Yêu cầu bị hủy chủ động (đổi bộ lọc, rời trang, StrictMode chạy hai lần) không phải mất kết nối.
    if (axios.isCancel(error)) return Promise.reject(error)
    if (axios.isAxiosError(error) && (!error.response || error.response.status === 503)) {
      toast.error(
        error.response ? 'Hệ thống tạm thời không truy cập được dữ liệu. Vui lòng thử lại sau.' : 'Không kết nối được máy chủ. Vui lòng kiểm tra mạng và thử lại.',
        { key: 'connection-lost' },
      )
    }
    return Promise.reject(error)
  },
)
