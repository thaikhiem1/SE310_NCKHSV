import type { DuplicateCheckRequest, DuplicateCheckResult } from '../types/duplicateCheck'

/**
 * Form có được phép gửi không: bị chặn thì không, đang ở mức cảnh báo mà chưa giải trình cũng không.
 * Backend vẫn kiểm tra lại khi gửi chính thức; đây chỉ để khóa nút và báo sớm cho người dùng.
 */
export function isDuplicateBlocking(result: DuplicateCheckResult | null, giaiTrinh: string): boolean {
  if (!result) return false
  if (!result.choPhepDiTiep) return true
  return result.canGiaiTrinh && giaiTrinh.trim().length === 0
}

/** Chỉ kiểm tra khi đã chọn đợt và nhập tên đề tài; tên trống thì không gọi API. */
export function toCheckRequest(
  fields: { maDot: number | null; tenDeTai: string; moTa?: string; mucTieu?: string; maDeTai?: number },
): DuplicateCheckRequest | null {
  const title = fields.tenDeTai.trim()
  if (fields.maDot === null || title.length === 0) return null
  return {
    maDot: fields.maDot,
    tenDeTai: title,
    moTa: fields.moTa?.trim() || undefined,
    mucTieu: fields.mucTieu?.trim() || undefined,
    maDeTai: fields.maDeTai,
  }
}

export function formatPercent(value: number): string {
  return `${Number.isInteger(value) ? value : value.toFixed(2).replace(/\.?0+$/, '')}%`
}
