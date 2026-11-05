import { useCallback, useEffect, useState } from 'react'
import { Link, useSearchParams } from 'react-router-dom'
import Pagination from '../../components/common/Pagination'
import ConfigChangeDetailDrawer from '../../components/configChange/ConfigChangeDetailDrawer'
import ConfigChangeTable from '../../components/configChange/ConfigChangeTable'
import { configChangeService } from '../../services/configChangeService'
import {
  CHANGE_STATUS_LABELS, type ChangeStatus, type ConfigChangeList,
} from '../../types/configChangeRequest'
import { errorMessage } from '../registrations/uiHelpers'

type Filter = ChangeStatus | 'all'

const PAGE_SIZE_OPTIONS = [10, 20, 50]
const DEFAULT_PAGE_SIZE = 20

const filters: { value: Filter; label: string; count: keyof ConfigChangeList['soLuong'] }[] = [
  { value: 'ChoDuyet', label: CHANGE_STATUS_LABELS.ChoDuyet, count: 'choDuyet' },
  { value: 'DaDuyet', label: CHANGE_STATUS_LABELS.DaDuyet, count: 'daDuyet' },
  { value: 'TuChoi', label: CHANGE_STATUS_LABELS.TuChoi, count: 'tuChoi' },
  { value: 'all', label: 'Tất cả', count: 'tatCa' },
]

function toPositiveInt(value: string | null, fallback: number): number {
  const n = Number(value)
  return Number.isInteger(n) && n >= 1 ? n : fallback
}

type ConfigChangeListPageProps = {
  /** Admin: theo dõi và gửi yêu cầu mới (chỉ xem chi tiết). Khoa: duyệt hoặc từ chối. */
  role: 'Admin' | 'Khoa'
}

/** Danh sách đề xuất sửa cấu hình giữa Đợt, dùng chung cho giao diện Admin và giao diện Khoa. */
export default function ConfigChangeListPage({ role }: ConfigChangeListPageProps) {
  const isKhoa = role === 'Khoa'
  const defaultFilter: Filter = isKhoa ? 'ChoDuyet' : 'all'
  const [searchParams, setSearchParams] = useSearchParams()
  const [done, setDone] = useState<{ key: string; data: ConfigChangeList | null; error: string | null } | null>(null)
  const [reloadToken, setReloadToken] = useState(0)

  const filterParam = searchParams.get('trangThai')
  const filter: Filter =
    filterParam === 'ChoDuyet' || filterParam === 'DaDuyet' || filterParam === 'TuChoi' || filterParam === 'all'
      ? filterParam
      : defaultFilter
  const page = toPositiveInt(searchParams.get('page'), 1)
  const sizeParam = toPositiveInt(searchParams.get('pageSize'), DEFAULT_PAGE_SIZE)
  const pageSize = PAGE_SIZE_OPTIONS.includes(sizeParam) ? sizeParam : DEFAULT_PAGE_SIZE
  const selectedId = toPositiveInt(searchParams.get('id'), 0) || null
  const sentId = searchParams.get('sent')

  const requestKey = `${filter}|${page}|${pageSize}|${reloadToken}`

  useEffect(() => {
    let cancelled = false
    configChangeService.list({ trangThai: filter === 'all' ? undefined : filter, page, pageSize })
      .then(data => { if (!cancelled) setDone({ key: requestKey, data, error: null }) })
      .catch((e: unknown) => {
        if (!cancelled) setDone(prev => ({ key: requestKey, data: prev?.data ?? null, error: errorMessage(e) }))
      })
    return () => { cancelled = true }
  }, [requestKey, filter, page, pageSize])

  const load = useCallback(() => setReloadToken(n => n + 1), [])
  const result = done?.data ?? null
  const error = done?.key === requestKey ? done.error : null
  const loading = done?.key !== requestKey

  const update = (next: { trangThai?: Filter; page?: number; pageSize?: number; id?: number | null }) => {
    const params = new URLSearchParams()
    const status = next.trangThai ?? filter
    const nextPage = next.page ?? page
    const nextSize = next.pageSize ?? pageSize
    const id = next.id === undefined ? selectedId : next.id
    if (status !== defaultFilter) params.set('trangThai', status)
    if (nextPage > 1) params.set('page', String(nextPage))
    if (nextSize !== DEFAULT_PAGE_SIZE) params.set('pageSize', String(nextSize))
    if (id) params.set('id', String(id))
    setSearchParams(params)
  }

  return (
    <div className="space-y-4">
      {!isKhoa && sentId && (
        <p role="status" className="rounded-xl border border-success/40 bg-success/10 p-4 text-base">
          Đã gửi yêu cầu <strong>YC-{sentId}</strong>. Cấu hình đợt giữ nguyên cho tới khi Khoa duyệt.
        </p>
      )}

      <section className="space-y-5 rounded-2xl border border-gray-200 bg-white p-4 shadow-sm sm:p-6 lg:p-8">
        <div className="flex flex-wrap items-start justify-between gap-3">
          <div>
            <h3 className="text-xl font-bold">
              {isKhoa ? 'Duyệt đề xuất sửa cấu hình giữa Đợt' : 'Đề xuất sửa cấu hình giữa Đợt'}
            </h3>
            <p className="mt-1 text-base text-pending">
              {isKhoa
                ? 'Xem yêu cầu của Admin, xác nhận duyệt hoặc từ chối kèm lý do.'
                : 'Gửi yêu cầu sửa cấu hình đợt đã khóa và theo dõi trạng thái xử lý của Khoa.'}
            </p>
          </div>
          {!isKhoa && (
            <Link
              to="/admin/config-requests/new"
              className="rounded-lg bg-primary px-5 py-2.5 text-base font-semibold text-white transition-colors hover:bg-primary-dark"
            >
              Gửi yêu cầu mới
            </Link>
          )}
        </div>

        <div role="tablist" aria-label="Lọc theo trạng thái" className="flex flex-wrap gap-2">
          {filters.map(item => (
            <button
              key={item.value}
              type="button"
              role="tab"
              aria-selected={filter === item.value}
              onClick={() => update({ trangThai: item.value, page: 1, id: null })}
              className={`flex items-center gap-2 rounded-full border px-4 py-2 text-base font-semibold transition-colors ${
                filter === item.value ? 'border-primary bg-primary text-white' : 'border-gray-200 bg-white hover:border-primary'
              }`}
            >
              {item.label}
              <span className={`rounded-full px-2 text-sm ${filter === item.value ? 'bg-white text-primary' : 'bg-page text-pending'}`}>
                {result?.soLuong[item.count] ?? '–'}
              </span>
            </button>
          ))}
        </div>

        {loading && !result && (
          <div className="space-y-2" aria-busy="true">
            {Array.from({ length: 3 }, (_, i) => <div key={i} className="h-12 animate-pulse rounded-lg bg-page" />)}
          </div>
        )}

        {error && (
          <div role="alert" className="flex flex-wrap items-center justify-between gap-3 rounded-lg bg-danger/10 px-4 py-3 text-base text-danger">
            <span>{error}</span>
            <button type="button" onClick={load} className="rounded-lg border border-danger px-3 py-1.5 font-semibold hover:bg-danger/10">
              Thử lại
            </button>
          </div>
        )}

        {result && !error && (
          <div className={loading ? 'opacity-60 transition-opacity' : 'transition-opacity'}>
            {result.items.length === 0
              ? <p className="py-10 text-center text-pending">Không có yêu cầu trong mục này</p>
              : <ConfigChangeTable items={result.items} onSelect={id => update({ id })} />}
          </div>
        )}

        {result && !error && result.total > 0 && (
          <Pagination
            page={result.page}
            pageSize={result.pageSize}
            totalItems={result.total}
            totalPages={Math.max(1, Math.ceil(result.total / result.pageSize))}
            pageSizeOptions={PAGE_SIZE_OPTIONS}
            onPageChange={next => update({ page: next, id: null })}
            onPageSizeChange={size => update({ pageSize: size, page: 1, id: null })}
          />
        )}
      </section>

      <ConfigChangeDetailDrawer id={selectedId} canDecide={isKhoa} onClose={() => update({ id: null })} onDecided={load} />
    </div>
  )
}
