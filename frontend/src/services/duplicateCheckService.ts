import { api } from './api'
import type {
  DuplicateCheckRequest,
  DuplicateCheckResult,
  StoredDuplicateResult,
} from '../types/duplicateCheck'

const path = '/v1/duplicate-checks'

/** Kiểm tra thử khi đang nhập: chỉ tính và trả kết quả, không ghi gì vào database. */
export async function checkDuplicate(
  request: DuplicateCheckRequest,
  signal?: AbortSignal,
): Promise<DuplicateCheckResult> {
  const response = await api.post<DuplicateCheckResult>(path, request, { signal })
  return response.data
}

/** Xem kết quả kiểm tra trùng đã lưu của một phiên bản đề tài. */
export async function getStoredDuplicateResult(
  maPhienBan: number,
  signal?: AbortSignal,
): Promise<StoredDuplicateResult> {
  const response = await api.get<StoredDuplicateResult>(`${path}/versions/${maPhienBan}`, { signal })
  return response.data
}
