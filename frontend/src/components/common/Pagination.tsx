type PaginationProps = {
  page: number
  pageSize: number
  totalItems: number
  totalPages: number
  pageSizeOptions: number[]
  onPageChange: (page: number) => void
  onPageSizeChange: (pageSize: number) => void
}

/** Trả về danh sách số trang quanh trang hiện tại, null = dấu "…". */
function getPageWindow(page: number, totalPages: number): (number | null)[] {
  const pages = new Set([1, totalPages, page - 1, page, page + 1])
  const sorted = [...pages]
    .filter((p) => p >= 1 && p <= totalPages)
    .sort((a, b) => a - b)

  const result: (number | null)[] = []
  sorted.forEach((p, i) => {
    if (i > 0 && p - sorted[i - 1] > 1) result.push(null)
    result.push(p)
  })
  return result
}

const buttonBaseClass =
  'min-w-9 rounded-lg border px-3 py-1.5 text-base transition-colors disabled:cursor-not-allowed disabled:opacity-50'
const buttonClass = `${buttonBaseClass} border-gray-200 bg-white text-ink hover:bg-page`

export default function Pagination({
  page,
  pageSize,
  totalItems,
  totalPages,
  pageSizeOptions,
  onPageChange,
  onPageSizeChange,
}: PaginationProps) {
  const from = totalItems === 0 ? 0 : (page - 1) * pageSize + 1
  const to = Math.min(page * pageSize, totalItems)

  return (
    <div className="flex flex-col gap-3 lg:flex-row lg:items-center lg:justify-between">
      <p className="text-base text-pending">
        Hiển thị {from}–{to} / {totalItems}
      </p>

      <div className="flex flex-wrap items-center gap-3">
        <label className="flex items-center gap-2 text-base text-pending">
          Số dòng
          <select
            value={pageSize}
            onChange={(e) => onPageSizeChange(Number(e.target.value))}
            className="rounded-lg border border-gray-200 bg-white px-2 py-1.5 text-base text-ink"
          >
            {pageSizeOptions.map((size) => (
              <option key={size} value={size}>
                {size}
              </option>
            ))}
          </select>
        </label>

        <nav
          aria-label="Phân trang"
          className="flex flex-wrap items-center gap-1"
        >
          <button
            type="button"
            className={buttonClass}
            disabled={page <= 1}
            onClick={() => onPageChange(page - 1)}
          >
            Trước
          </button>
          {getPageWindow(page, totalPages).map((p, i) =>
            p === null ? (
              <span key={`gap-${i}`} className="px-1 text-pending">
                …
              </span>
            ) : (
              <button
                key={p}
                type="button"
                aria-current={p === page ? 'page' : undefined}
                className={`${buttonBaseClass} ${
                  p === page
                    ? 'border-primary bg-primary text-white hover:bg-primary'
                    : 'border-gray-200 bg-white text-ink hover:bg-page'
                }`}
                onClick={() => onPageChange(p)}
              >
                {p}
              </button>
            ),
          )}
          <button
            type="button"
            className={buttonClass}
            disabled={page >= totalPages}
            onClick={() => onPageChange(page + 1)}
          >
            Sau
          </button>
        </nav>
      </div>
    </div>
  )
}
