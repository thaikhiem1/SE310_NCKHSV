export type DiffStatus = 'same' | 'added' | 'removed' | 'changed'

export type DiffEntry = {
  key: string
  value: unknown
  status: DiffStatus
}

function isPlainObject(value: unknown): value is Record<string, unknown> {
  return typeof value === 'object' && value !== null && !Array.isArray(value)
}

/**
 * So sánh theo khóa cấp 1 giữa giá trị cũ và mới.
 * Trả về null nếu một trong hai bên không phải object (khi đó hiển thị JSON nguyên khối).
 */
export function diffJson(
  oldValue: unknown,
  newValue: unknown,
): { oldEntries: DiffEntry[]; newEntries: DiffEntry[] } | null {
  const oldObj = oldValue ?? {}
  const newObj = newValue ?? {}
  if (!isPlainObject(oldObj) || !isPlainObject(newObj)) return null

  const same = (a: unknown, b: unknown) => JSON.stringify(a) === JSON.stringify(b)

  const oldEntries = Object.entries(oldObj).map<DiffEntry>(([key, value]) => ({
    key,
    value,
    status: !(key in newObj) ? 'removed' : same(value, newObj[key]) ? 'same' : 'changed',
  }))
  const newEntries = Object.entries(newObj).map<DiffEntry>(([key, value]) => ({
    key,
    value,
    status: !(key in oldObj) ? 'added' : same(oldObj[key], value) ? 'same' : 'changed',
  }))

  return { oldEntries, newEntries }
}
