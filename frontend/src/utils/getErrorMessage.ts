import axios from 'axios'

/** Lấy thông báo lỗi dễ đọc từ lỗi axios / ASP.NET (message, title, errors). */
export function getErrorMessage(error: unknown): string {
  if (axios.isAxiosError(error)) {
    if (!error.response) return 'Không kết nối được máy chủ.'

    const data = error.response.data as
      | { message?: string; title?: string; errors?: Record<string, string[]> |
          { thongDiep?: string; thongdiep?: string }[] }
      | undefined

    if (data?.message) return data.message
    if (Array.isArray(data?.errors)) {
      const first = data.errors[0]
      if (first?.thongDiep || first?.thongdiep) return first.thongDiep || first.thongdiep || 'Lịch vi phạm ràng buộc.'
    } else if (data?.errors) {
      const first = Object.values(data.errors).flat()[0]
      if (first) return first
    }
    if (data?.title) return data.title
    return `Yêu cầu thất bại (${error.response.status}).`
  }

  return error instanceof Error ? error.message : 'Đã xảy ra lỗi không xác định.'
}
