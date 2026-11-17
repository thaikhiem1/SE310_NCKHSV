import axios from 'axios'
import { useEffect, useState } from 'react'
import { checkDuplicate } from '../services/duplicateCheckService'
import type { DuplicateCheckRequest, DuplicateCheckResult } from '../types/duplicateCheck'
import { getErrorMessage } from '../utils/getErrorMessage'

type Done = {
  /** Khóa của request đã hoàn tất; khác khóa hiện tại nghĩa là đang tính. */
  key: string
  result: DuplicateCheckResult | null
  error: string | null
}

const DEBOUNCE_MS = 600

/**
 * Kiểm tra trùng lặp khi đang nhập, có debounce. `request` là null khi chưa đủ dữ liệu (chưa có đợt hoặc tên).
 * Kết quả chỉ để gợi ý; backend tính lại và áp quy tắc khi gửi chính thức.
 */
export function useDuplicateCheck(request: DuplicateCheckRequest | null) {
  const [done, setDone] = useState<Done | null>(null)
  const key = request ? JSON.stringify(request) : ''

  useEffect(() => {
    if (!key) return

    const controller = new AbortController()
    const timer = setTimeout(() => {
      checkDuplicate(JSON.parse(key) as DuplicateCheckRequest, controller.signal)
        .then((result) => setDone({ key, result, error: null }))
        .catch((error: unknown) => {
          if (axios.isCancel(error)) return
          setDone({ key, result: null, error: getErrorMessage(error) })
        })
    }, DEBOUNCE_MS)

    return () => {
      clearTimeout(timer)
      controller.abort()
    }
  }, [key])

  if (!key) return { result: null, loading: false, error: null }
  const current = done?.key === key ? done : null
  return {
    result: current?.result ?? null,
    loading: current === null,
    error: current?.error ?? null,
  }
}
