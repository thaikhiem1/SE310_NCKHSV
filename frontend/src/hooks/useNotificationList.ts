import { useEffect, useState } from 'react'
import type { PagedResult, NotificationQuery } from '../types/notification'
import { notificationError } from '../services/notificationService'

// Gắn kết quả với query để không hiển thị dữ liệu cũ trong lúc đổi bộ lọc.
export function useNotificationList<T>(
  load: (q: NotificationQuery, signal?: AbortSignal) => Promise<PagedResult<T>>,
  query: NotificationQuery,
  revision: number,
  enabled = true,
  onPageChange?: (page: number) => void,
) {
  const queryKey = JSON.stringify(query)
  const key = `${queryKey}:${revision}`
  const [result, setResult] = useState<{
    key: string
    data: PagedResult<T> | null
    error: string
  }>({ key: '', data: null, error: '' })
  useEffect(() => {
    if (!enabled) return
    const abort = new AbortController()
    load(JSON.parse(queryKey) as NotificationQuery, abort.signal)
      .then((data) => {
        if (abort.signal.aborted) return
        const lastPage = Math.max(1, data.totalPages)
        // Số kết quả có thể giảm sau khi đọc/xóa; tải trang hợp lệ trước khi hiển thị.
        if (onPageChange && data.page > lastPage) {
          onPageChange(lastPage)
          return
        }
        setResult({ key, data, error: '' })
      })
      .catch((e) => {
        if (!abort.signal.aborted)
          setResult({ key, data: null, error: notificationError(e) })
      })
    return () => abort.abort()
  }, [load, queryKey, key, enabled, onPageChange])
  return {
    data: result.key === key ? result.data : null,
    error: result.key === key ? result.error : '',
    loading: enabled && result.key !== key,
  }
}
