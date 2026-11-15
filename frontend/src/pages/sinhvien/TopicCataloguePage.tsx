import { useEffect, useMemo, useState } from 'react'
import Pagination from '../../components/common/Pagination'
import TopicDetailPanel from '../../components/topics/TopicDetailPanel'
import TopicFilters, { type CatalogueFilterValues } from '../../components/topics/TopicFilters'
import TopicRegistrationDialog from '../../components/topics/TopicRegistrationDialog'
import TopicTable from '../../components/topics/TopicTable'
import { studentGroupService } from '../../services/studentGroupService'
import { topicRegistrationService } from '../../services/topicRegistrationService'
import { topicApiError, topicService } from '../../services/topicService'
import type { StudentLeaderGroup } from '../../types/studentTopic'
import type { TopicDetail, TopicPage, TopicPeriodOption, TopicSupervisor } from '../../types/topic'
import { resolveRegistrationGroup } from '../../utils/topicRegistrationGroup'

const PAGE_SIZE_OPTIONS = [10, 20, 50]
const emptyFilters: CatalogueFilterValues = { keyword: '', maDot: null, maGiangVien: null, trangThai: null }

/** SV03: danh sách đề tài giảng viên đăng, tìm kiếm, lọc và xem chi tiết. */
export default function TopicCataloguePage() {
  const [periods, setPeriods] = useState<TopicPeriodOption[]>([])
  const [lecturers, setLecturers] = useState<TopicSupervisor[]>([])
  const [filters, setFilters] = useState(emptyFilters)
  const [page, setPage] = useState(1)
  const [pageSize, setPageSize] = useState(20)
  const [reload, setReload] = useState(0)
  const [groupResult, setGroupResult] = useState<{ key: number; groups: StudentLeaderGroup[]; error: string | null } | null>(null)
  const [groupReload, setGroupReload] = useState(0)
  const [registrationOpen, setRegistrationOpen] = useState(false)
  const [registrationSuccess, setRegistrationSuccess] = useState<string | null>(null)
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
    studentGroupService.getLeaderGroups()
      .then(data => {
        if (cancelled) return
        setGroupResult({ key: groupReload, groups: data, error: null })
      })
      .catch(error => {
        if (!cancelled) setGroupResult({ key: groupReload, groups: [], error: topicApiError(error).message })
      })
    return () => { cancelled = true }
  }, [groupReload])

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
  const groupsLoading = groupResult?.key !== groupReload
  const groupError = !groupsLoading ? groupResult?.error : null
  const groupResolution = detail && !groupsLoading && !groupError && groupResult
    ? resolveRegistrationGroup(groupResult.groups, detail.maDot)
    : null
  const registrationGroup = groupResolution?.kind === 'ready' ? groupResolution.group : null

  const handleSelect = async (id: number, quickRegister = false) => {
    setDetailError(null)
    setRegistrationSuccess(null)
    setRegistrationOpen(false)
    try {
      const topic = await topicService.catalogueDetail(id)
      setDetail(topic)
      // Open the detail panel even when the student is ineligible, so the
      // reason is visible rather than making the quick action appear inert.
      if (quickRegister && !topic.coNhom && !topic.daHuy && topic.trangThai === 'GVDang') {
        const currentGroup = groupResult?.key === groupReload && !groupResult.error
          ? resolveRegistrationGroup(groupResult.groups, topic.maDot) : null
        if (currentGroup?.kind === 'ready') setRegistrationOpen(true)
      }
    } catch (e) { setDetailError(topicApiError(e).message) }
  }

  const topicAvailable = detail && !detail.coNhom && !detail.daHuy && detail.trangThai === 'GVDang'

  return (
    <div className="space-y-4">
      <section className="space-y-5 rounded-2xl border border-gray-200 bg-white p-4 shadow-sm sm:p-6 lg:p-8">
        <div>
          <h3 className="text-xl font-bold">Đề tài giảng viên đăng</h3>
          <p className="mt-1 text-base text-pending">Tìm đề tài giảng viên đăng để chọn hướng nghiên cứu.</p>
        </div>

        <TopicFilters
          periods={periods}
          lecturers={lecturers}
          value={filters}
          onApply={next => { setPage(1); setFilters(next) }}
        />

        {detailError && <p role="alert" className="rounded-lg bg-danger/10 px-4 py-3 text-base text-danger">{detailError}</p>}
        {registrationSuccess && <p role="status" className="rounded-lg bg-page px-4 py-3">{registrationSuccess}</p>}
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
              : <TopicTable items={result.items} periodNames={periodNames} onSelect={id => void handleSelect(id)}
                actions={item => item.coNhom || item.trangThai !== 'GVDang' || item.daHuy
                  ? <span className="text-sm text-pending">Đã có nhóm / ngừng nhận</span>
                  : <button type="button" onClick={() => void handleSelect(item.maDeTai, true)}
                      className="rounded-lg bg-primary px-3 py-1.5 text-sm font-semibold text-white disabled:opacity-50">
                      Đăng ký nhanh
                    </button>} />}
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
          onClose={() => { setRegistrationOpen(false); setDetail(null) }}
          footer={(
            <div className="mt-4 flex flex-wrap items-center justify-between gap-3">
              {detail.coNhom && <p className="text-pending">Đề tài này đã được một nhóm đăng ký.</p>}
              {!detail.coNhom && !topicAvailable && <p className="text-pending">Đề tài này không còn nhận đăng ký.</p>}
              {topicAvailable && groupsLoading && <p aria-live="polite" className="text-pending">Đang kiểm tra nhóm của bạn…</p>}
              {topicAvailable && groupError && (
                <div role="alert" className="space-y-2 text-danger">
                  <p>{groupError}</p>
                  <button type="button" onClick={() => setGroupReload(value => value + 1)}
                    className="rounded-lg border border-danger px-3 py-1.5 font-semibold">Thử lại</button>
                </div>
              )}
              {topicAvailable && groupResolution?.kind === 'missing' && (
                <p role="status" className="text-pending">Bạn chưa là Chủ nhiệm của nhóm nào trong đợt này. Hãy tạo nhóm hoặc đăng nhập bằng tài khoản chủ nhiệm để đăng ký.</p>
              )}
              {topicAvailable && groupResolution?.kind === 'ambiguous' && (
                <p role="alert" className="text-danger">Bạn là Chủ nhiệm của nhiều nhóm trong đợt này. Vui lòng liên hệ quản trị viên để kiểm tra.</p>
              )}
              {topicAvailable && groupResolution?.kind === 'ineligible' && (
                <div className="text-danger">
                  <p>Nhóm của bạn chưa đủ điều kiện đăng ký.</p>
                  <ul className="list-disc pl-5">{groupResolution.reasons.map(reason => <li key={reason}>{reason}</li>)}</ul>
                </div>
              )}
              {topicAvailable && registrationGroup && (
                <button type="button" onClick={() => setRegistrationOpen(true)}
                      className="rounded-lg bg-primary px-5 py-2 text-base font-semibold text-white">
                  Đăng ký đề tài
                </button>
              )}
            </div>
          )}
        />
      )}
      {/* A sibling modal is required: nested HTML dialogs can hide the confirmation. */}
      {registrationOpen && detail && topicAvailable && registrationGroup && (
        <TopicRegistrationDialog
          topic={detail}
          group={registrationGroup}
          open
          onClose={() => setRegistrationOpen(false)}
          onConfirm={async () => {
            await topicRegistrationService.register(registrationGroup.maNhom, { maDeTai: detail.maDeTai })
            setRegistrationSuccess('Đăng ký thành công. Đề tài đang chờ giảng viên duyệt.')
            setDetail(null)
            setRegistrationOpen(false)
            setReload(value => value + 1)
            setGroupReload(value => value + 1)
          }}
        />
      )}
    </div>
  )
}
