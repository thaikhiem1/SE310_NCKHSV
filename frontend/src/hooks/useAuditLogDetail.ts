import axios from 'axios'
import { useEffect, useState } from 'react'
import { getAuditLogById } from '../services/auditLogService'
import type { AuditLogDetail } from '../types/auditLog'
import { getErrorMessage } from '../utils/getErrorMessage'

type Result = {
  id: number
  data: AuditLogDetail | null
  error: string | null
}

export function useAuditLogDetail(id: number | null) {
  const [result, setResult] = useState<Result | null>(null)

  useEffect(() => {
    if (id === null) return

    const controller = new AbortController()

    getAuditLogById(id, controller.signal)
      .then((data) => setResult({ id, data, error: null }))
      .catch((error: unknown) => {
        if (axios.isCancel(error)) return
        const message =
          axios.isAxiosError(error) && error.response?.status === 404
            ? 'Không tìm thấy nhật ký.'
            : getErrorMessage(error)
        setResult({ id, data: null, error: message })
      })

    return () => controller.abort()
  }, [id])

  // Kết quả của dòng khác (đã đóng/đổi dòng) bị bỏ qua.
  const current = result?.id === id ? result : null

  return {
    data: current?.data ?? null,
    error: current?.error ?? null,
    loading: id !== null && current === null,
  }
}
