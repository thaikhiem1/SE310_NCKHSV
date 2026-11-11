import { useEffect, useMemo, useState } from 'react'
import Pagination from '../../components/common/Pagination'
import TopicDetailPanel from '../../components/topics/TopicDetailPanel'
import TopicFilters, { type CatalogueFilterValues } from '../../components/topics/TopicFilters'
import TopicTable from '../../components/topics/TopicTable'
import { topicApiError, topicService } from '../../services/topicService'
import type { TopicDetail, TopicPage, TopicPeriodOption, TopicSupervisor } from '../../types/topic'

const PAGE_SIZE_OPTIONS = [10, 20, 50]
const emptyFilters: CatalogueFilterValues = { keyword: '', maDot: null, maGiangVien: null, trangThai: null }

/** SV03: danh sách đề tài giảng viên đăng (đã duyệt), tìm kiếm, lọc và xem chi tiết. */
export default function TopicCataloguePage() {
  const [periods, setPeriods] = useState<TopicPeriodOption[]>([])
  const [lecturers, setLecturers] = useState<TopicSupervisor[]>([])
  const [filters, setFilters] = useState(emptyFilters)
  const [page, setPage] = useState(1)
  const [pageSize, setPageSize] = useState(20)
  const [reload, setReload] = useState(0)
  const [done, setDone] = useState<{ key: string; data: TopicPage | null; error: string | null } | null>(null)
  const [detail, setDetail] = useState<TopicDetail | null>(null)
  const [detailError, setDetailError] = useState<string | null>(null)

  const requestKey = `${JSON.stringify(filters)}|${page}|${pageSize}|${reload}`

  useEffect(() => {
    let cancelled = false
    topicService.periods().then(data => { if (!cancelled) setPeriods(data) }).catch(() => undefined)
    topicService.catalogueLecturers().then(data => { if (!cancelled) setLecturers(data) }).catch(() => undefined)
    return () => { cancelled = true }
  }, [])

  useEffect(() => {
    let cancelled = false
    topicService.catalogue({
      keyword: filters.keyword.trim() || undefined,
      maDot: filters.maDot ?? undefined,
      maGiangVien: filters.maGiangVien ?? undefined,
      trangThai: filters.trangThai ?? undefined,
      page,
      pageSize,
    })
      .then(data => { if (!cancelled) setDone({ key: requestKey, data, error: null }) })
      .catch((e: unknown) => {
        if (!cancelled) setDone(prev => ({ key: requestKey, data: prev?.data ?? null, error: topicApiError(e).message }))
      })
    return () => { cancelled = true }
  }, [requestKey, filters, page, pageSize])

  const periodNames = useMemo(
    () => Object.fromEntries(periods.map(p => [p.maDot, p.tenDot])) as Record<number, string>,
    [periods],
  )
  const result = done?.data ?? null
  const loading = done?.key !== requestKey
  const error = done?.key === requestKey ? done.error : null

  const handleSelect = async (id: number) => {
    setDetailError(null)
    try { setDetail(await topicService.catalogueDetail(id)) } catch (e) { setDetailError(topicApiError(e).message) }
  }

  return (
    <div className="space-y-4">
      <section className="space-y-5 rounded-2xl border border-gray-200 bg-white p-4 shadow-sm sm:p-6 lg:p-8">
        <div>
          <h3 className="text-xl font-bold">Đề tài giảng viên đăng</h3>
          <p className="mt-1 text-base text-pending">Tìm đề tài đã được Khoa duyệt để chọn hướng nghiên cứu.</p>
        </div>

        <TopicFilters
          periods={periods}
          lecturers={lecturers}
          value={filters}
          onApply={next => { setPage(1); setFilters(next) }}
        />

        {detailError && <p role="alert" className="rounded-lg bg-danger/10 px-4 py-3 text-base text-danger">{detailError}</p>}
        {loading && !result && <div className="h-12 animate-pulse rounded-lg bg-page" aria-busy="true" />}
        {error && (
          <div role="alert" className="flex flex-wrap items-center justify-between gap-3 rounded-lg bg-danger/10 px-4 py-3 text-base text-danger">
            <span>{error}</span>
            <button type="button" onClick={() => setReload(n => n + 1)} className="rounded-lg border border-danger px-3 py-1.5 font-semibold">
              Thử lại
            </button>
          </div>
        )}

        {result && !error && (
          <div className={loading ? 'opacity-60 transition-opacity' : 'transition-opacity'}>
            {result.items.length === 0
              ? <p className="py-10 text-center text-pending">Không có đề tài phù hợp</p>
              : <TopicTable items={result.items} periodNames={periodNames} onSelect={id => void handleSelect(id)} />}
          </div>
        )}

        {result && !error && result.totalItems > 0 && (
          <Pagination
            page={result.page}
            pageSize={result.pageSize}
            totalItems={result.totalItems}
            totalPages={Math.max(1, result.totalPages)}
            pageSizeOptions={PAGE_SIZE_OPTIONS}
            onPageChange={setPage}
            onPageSizeChange={size => { setPageSize(size); setPage(1) }}
          />
        )}
      </section>

      {detail && (
        <TopicDetailPanel
          topic={detail}
          periodName={periodNames[detail.maDot]}
          onClose={() => setDetail(null)}
          footer={(
            // Đăng ký đề tài thuộc ISS-22; nút này chỉ giữ chỗ và chưa gọi API.
            <button type="button" disabled title="Chức năng đăng ký sẽ được nối ở ISS-22"
              className="rounded-lg bg-primary px-5 py-2 text-base font-semibold text-white opacity-50">
              Đăng ký đề tài
            </button>
          )}
        />
      )}
    </div>
  )
}
