import axios from 'axios'
import { useCallback, useEffect, useState } from 'react'
import { getAuditLogs } from '../services/auditLogService'
import type { AuditLogFilters, AuditLogListItem, PagedResult } from '../types/auditLog'
import { getErrorMessage } from '../utils/getErrorMessage'

type Result = {
  /** Khóa của request đã hoàn tất; khác requestKey hiện tại nghĩa là đang tải. */
  key: string
  data: PagedResult<AuditLogListItem> | null
  error: string | null
}

export function useAuditLogs(filters: AuditLogFilters, page: number, pageSize: number) {
  const [result, setResult] = useState<Result | null>(null)
  const [reloadToken, setReloadToken] = useState(0)

  const requestKey = JSON.stringify([filters, page, pageSize, reloadToken])

  useEffect(() => {
    const controller = new AbortController()
    const [currentFilters, currentPage, currentPageSize] = JSON.parse(requestKey) as [
      AuditLogFilters,
      number,
      number,
    ]

    getAuditLogs(currentFilters, currentPage, currentPageSize, controller.signal)
      .then((data) => setResult({ key: requestKey, data, error: null }))
      .catch((error: unknown) => {
        if (axios.isCancel(error)) return
        setResult((prev) => ({
          key: requestKey,
          data: prev?.data ?? null,
          error: getErrorMessage(error),
        }))
      })

    return () => controller.abort()
  }, [requestKey])

  const reload = useCallback(() => setReloadToken((n) => n + 1), [])

  return {
    data: result?.data ?? null,
    error: result?.key === requestKey ? result.error : null,
    loading: result?.key !== requestKey,
    reload,
  }
}
