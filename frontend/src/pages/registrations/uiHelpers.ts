import axios from 'axios'

export function localInputValue(iso: string | null): string {
  if (!iso) return ''
  const date = new Date(iso)
  return new Date(date.getTime() - date.getTimezoneOffset() * 60_000).toISOString().slice(0, 16)
}

export function toIso(value: string): string {
  if (!value) throw new Error('Cần nhập ngày và giờ.')
  const date = new Date(value)
  if (Number.isNaN(date.getTime())) throw new Error('Ngày giờ không hợp lệ.')
  return date.toISOString()
}

export function errorMessage(error: unknown): string {
  if (axios.isAxiosError(error)) {
    if (!error.response) {
      return 'Không thể kết nối đến máy chủ. Vui lòng kiểm tra kết nối mạng và thử lại.'
    }
    const status = error.response.status
    const body = error.response.data as
      | { message?: string; title?: string; errors?: Record<string, string[]>; code?: string }
      | undefined

    if (status === 401) return 'Không xác thực được quyền quản trị. Kiểm tra tài khoản Admin trong cơ sở dữ liệu và cấu hình xác thực trên backend.'
    if (status === 403) return 'Tài khoản hiện tại không có quyền truy cập chức năng này.'
    if (status === 503 && body?.code === 'REGISTRATION_SCHEMA_NOT_READY')
      return 'Dữ liệu hệ thống chưa sẵn sàng. Vui lòng liên hệ quản trị viên để kiểm tra cơ sở dữ liệu.'
    if (status === 503 && body?.code === 'REGISTRATION_DATABASE_UNAVAILABLE')
      return 'Không thể kết nối dữ liệu đợt nghiên cứu. Vui lòng thử lại sau.'
    if (status === 503) return 'Dịch vụ hiện chưa sẵn sàng. Vui lòng thử lại sau.'
    if (body && typeof body === 'object') {
      if (typeof body.message === 'string' && body.message) return body.message
      if (body.errors && typeof body.errors === 'object') {
        const messages = Object.values(body.errors).filter(Array.isArray).flat()
        if (messages.length) return messages.join(' · ')
      }
      if (typeof body.title === 'string' && body.title) return body.title
    }
    return `Không thể hoàn tất yêu cầu (HTTP ${status}). Vui lòng thử lại.`
  }
  return error instanceof Error ? error.message : 'Có lỗi xảy ra. Vui lòng thử lại.'
}
