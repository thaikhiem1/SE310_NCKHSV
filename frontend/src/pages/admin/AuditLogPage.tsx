import { useCallback } from 'react'
import { useSearchParams } from 'react-router-dom'
import Pagination from '../../components/common/Pagination'
import AuditLogDetailDrawer from '../../components/auditLog/AuditLogDetailDrawer'
import AuditLogFilter from '../../components/auditLog/AuditLogFilter'
import AuditLogTable from '../../components/auditLog/AuditLogTable'
import { useAuditLogs } from '../../hooks/useAuditLogs'
import type { AuditLogFilters } from '../../types/auditLog'
import {
  emptyFilters,
  PAGE_SIZE_OPTIONS,
  readQuery,
  writeQuery,
} from '../../utils/auditLogQuery'

export default function AuditLogPage() {
  const [searchParams, setSearchParams] = useSearchParams()
  const { filters, page, pageSize, selectedId } = readQuery(searchParams)
  const { data, loading, error, reload } = useAuditLogs(filters, page, pageSize)

  const updateQuery = useCallback(
    (next: { filters?: AuditLogFilters; page?: number; pageSize?: number; selectedId?: number | null }) => {
      setSearchParams(
        writeQuery(
          next.filters ?? filters,
          next.page ?? page,
          next.pageSize ?? pageSize,
          next.selectedId === undefined ? selectedId : next.selectedId,
        ),
      )
    },
    [filters, page, pageSize, selectedId, setSearchParams],
  )

  const handleCloseDetail = useCallback(() => updateQuery({ selectedId: null }), [updateQuery])

  return (
    <div className="space-y-1">
      <p className="text-base text-pending">Toàn bộ log trước/sau</p>

      <section className="space-y-5 rounded-2xl border border-gray-200 bg-white p-4 shadow-sm sm:p-6 lg:p-8">
        <h3 className="text-xl font-bold">Nhật ký audit</h3>

        <AuditLogFilter
          key={searchParams.toString()}
          value={filters}
          onApply={(next) => updateQuery({ filters: next, page: 1, selectedId: null })}
          onReset={() => updateQuery({ filters: emptyFilters, page: 1, selectedId: null })}
        />

        {loading && !data && (
          <div className="space-y-2" aria-busy="true">
            {Array.from({ length: 5 }, (_, i) => (
              <div key={i} className="h-12 animate-pulse rounded-lg bg-page" />
            ))}
          </div>
        )}

        {error && (
          <div role="alert" className="flex flex-wrap items-center justify-between gap-3 rounded-lg bg-danger/10 px-4 py-3 text-base text-danger">
            <span>{error}</span>
            <button
              type="button"
              onClick={reload}
              className="rounded-lg border border-danger px-3 py-1.5 font-semibold hover:bg-danger/10"
            >
              Thử lại
            </button>
          </div>
        )}

        {data && !error && (
          <div className={loading ? 'opacity-60 transition-opacity' : 'transition-opacity'}>
            {data.items.length === 0 ? (
              <p className="py-10 text-center text-pending">Không có nhật ký phù hợp</p>
            ) : (
              <AuditLogTable
                items={data.items}
                onSelect={(id) => updateQuery({ selectedId: id })}
              />
            )}
          </div>
        )}

        {data && !error && data.totalItems > 0 && (
          <Pagination
            page={data.page}
            pageSize={data.pageSize}
            totalItems={data.totalItems}
            totalPages={data.totalPages}
            pageSizeOptions={PAGE_SIZE_OPTIONS}
            onPageChange={(next) => updateQuery({ page: next, selectedId: null })}
            onPageSizeChange={(size) => updateQuery({ pageSize: size, page: 1, selectedId: null })}
          />
        )}
      </section>

      <AuditLogDetailDrawer id={selectedId} onClose={handleCloseDetail} />
    </div>
  )
}
