import { toast } from '../../utils/toast'
import { useCallback, useEffect, useMemo, useState } from 'react'
import Pagination from '../../components/common/Pagination'
import TopicDetailPanel from '../../components/topics/TopicDetailPanel'
import TopicForm from '../../components/topics/TopicForm'
import TopicTable from '../../components/topics/TopicTable'
import { topicApiError, topicService, type TopicApiError } from '../../services/topicService'
import type { TopicDetail, TopicListItem, TopicPage, TopicPayload, TopicPeriodOption } from '../../types/topic'

const PAGE_SIZE_OPTIONS = [10, 20, 50]

type FormState = { mode: 'create' } | { mode: 'edit'; topic: TopicDetail } | null
type Filters = { keyword: string; lifecycle: string; trangThai: '' | 'active' | 'cancelled' }

const noError: TopicApiError = { message: '', fieldErrors: {} }
const inputClass = 'rounded-lg border border-gray-200 bg-white px-3 py-2 text-base'

/** GV02: đăng, sửa, hủy đề tài hướng dẫn và danh sách đề tài của tôi. */
export default function PostedTopicsPage() {
  const [periods, setPeriods] = useState<TopicPeriodOption[]>([])
  const [filters, setFilters] = useState<Filters>({ keyword: '', lifecycle: '', trangThai: '' })
  const [applied, setApplied] = useState<Filters>(filters)
  const [page, setPage] = useState(1)
  const [pageSize, setPageSize] = useState(20)
  const [reload, setReload] = useState(0)
  const [done, setDone] = useState<{ key: string; data: TopicPage | null; error: string | null } | null>(null)
  const [form, setForm] = useState<FormState>(null)
  const [formError, setFormError] = useState<TopicApiError>(noError)
  const [submitting, setSubmitting] = useState(false)
  const [detail, setDetail] = useState<TopicDetail | null>(null)
  const [notice, setNotice] = useState<string | null>(null)
  const [actionError, setActionError] = useState<string | null>(null)

  const requestKey = `${JSON.stringify(applied)}|${page}|${pageSize}|${reload}`

  useEffect(() => {
    let cancelled = false
    topicService.periods().then(data => { if (!cancelled) setPeriods(data) }).catch(() => undefined)
    return () => { cancelled = true }
  }, [])

  useEffect(() => {
    let cancelled = false
    topicService.listMine({
      keyword: applied.keyword.trim() || undefined,
      trangThai: applied.lifecycle || undefined,
      daHuy: applied.trangThai === '' ? undefined : applied.trangThai === 'cancelled',
      page,
      pageSize,
    })
      .then(data => { if (!cancelled) setDone({ key: requestKey, data, error: null }) })
      .catch((e: unknown) => {
        if (!cancelled) setDone(prev => ({ key: requestKey, data: prev?.data ?? null, error: topicApiError(e).message }))
      })
    return () => { cancelled = true }
  }, [requestKey, applied, page, pageSize])

  const periodNames = useMemo(
    () => Object.fromEntries(periods.map(p => [p.maDot, p.tenDot])) as Record<number, string>,
    [periods],
  )
  const result = done?.data ?? null
  const loading = done?.key !== requestKey
  const error = done?.key === requestKey ? done.error : null
  const refresh = useCallback(() => setReload(n => n + 1), [])

  const openEdit = async (item: TopicListItem) => {
    setActionError(null)
    try {
      setFormError(noError)
      setForm({ mode: 'edit', topic: await topicService.getMine(item.maDeTai) })
    } catch (e) {
      setActionError(topicApiError(e).message)
    }
  }

  const handleSubmit = async (payload: TopicPayload & { maDot: number }) => {
    setSubmitting(true)
    setFormError(noError)
    try {
      if (form?.mode === 'edit') await topicService.update(form.topic.maDeTai, payload)
      else await topicService.create(payload)
      setNotice(form?.mode === 'edit' ? 'Đã cập nhật đề tài.' : 'Đã đăng đề tài.')
      setForm(null)
      refresh()
    } catch (e) {
      setFormError(topicApiError(e))
    } finally {
      setSubmitting(false)
    }
  }

  const handleCancelTopic = async (item: TopicListItem) => {
    if (!await toast.confirm(`Hủy đề tài "${item.tenDeTai}"? Thao tác này không thể hoàn tác.`, { danger: true, confirmLabel: 'Hủy đề tài', cancelLabel: 'Giữ lại' })) return
    setActionError(null)
    try {
      await topicService.cancel(item.maDeTai)
      setNotice('Đã hủy đề tài.')
      refresh()
    } catch (e) {
      setActionError(topicApiError(e).message)
    }
  }

  const handleSelect = async (id: number) => {
    setActionError(null)
    try { setDetail(await topicService.getMine(id)) } catch (e) { setActionError(topicApiError(e).message) }
  }

  const applyFilters = () => { setPage(1); setApplied(filters) }

  return (
    <div className="space-y-4">
      <section className="space-y-5 rounded-2xl border border-gray-200 bg-white p-4 shadow-sm sm:p-6 lg:p-8">
        <div className="flex flex-wrap items-start justify-between gap-3">
          <div>
            <h3 className="text-xl font-bold">Đề tài tôi đăng</h3>
            <p className="mt-1 text-base text-pending">Đăng đề tài có nhu cầu hướng dẫn, sửa hoặc hủy khi chưa có nhóm đăng ký.</p>
          </div>
          <button
            type="button"
            onClick={() => { setFormError(noError); setNotice(null); setForm({ mode: 'create' }) }}
            className="rounded-lg bg-primary px-5 py-2.5 text-base font-semibold text-white hover:bg-primary-dark"
          >
            Đăng đề tài mới
          </button>
        </div>

        {notice && <p role="status" className="rounded-lg border border-success/40 bg-success/10 px-4 py-3 text-base">{notice}</p>}
        {actionError && <p role="alert" className="rounded-lg bg-danger/10 px-4 py-3 text-base text-danger">{actionError}</p>}

        {form && (
          <div className="rounded-xl border border-gray-200 p-4">
            <h4 className="mb-3 text-lg font-bold">{form.mode === 'edit' ? 'Sửa đề tài' : 'Đăng đề tài mới'}</h4>
            <TopicForm
              key={form.mode === 'edit' ? form.topic.maDeTai : 'new'}
              topic={form.mode === 'edit' ? form.topic : null}
              periods={periods}
              submitting={submitting}
              error={formError.message || null}
              fieldErrors={formError.fieldErrors}
              onSubmit={payload => void handleSubmit(payload)}
              onCancel={() => setForm(null)}
            />
          </div>
        )}

        <form
          className="flex flex-wrap items-end gap-3"
          onSubmit={e => { e.preventDefault(); applyFilters() }}
          role="search"
        >
          <label className="flex min-w-56 flex-1 flex-col text-sm font-semibold">
            Từ khóa
            <input className={inputClass} value={filters.keyword} onChange={e => setFilters({ ...filters, keyword: e.target.value })} />
          </label>
          <label className="flex flex-col text-sm font-semibold">
            Trạng thái đề tài
            <select
              className={inputClass}
              value={filters.lifecycle}
              onChange={e => setFilters({ ...filters, lifecycle: e.target.value })}
            >
              <option value="">Tất cả</option>
              <option value="GVDang">Giảng viên đăng</option>
              <option value="ChoGVHD">Chờ GVHD duyệt</option>
              <option value="ChoKhoa">Chờ Khoa duyệt</option>
              <option value="ChoNopDeCuong">Chờ nộp đề cương</option>
              <option value="BiTuChoi">Bị từ chối</option>
            </select>
          </label>
          <label className="flex flex-col text-sm font-semibold">
            Hiệu lực
            <select
              className={inputClass}
              value={filters.trangThai}
              onChange={e => setFilters({ ...filters, trangThai: e.target.value as Filters['trangThai'] })}
            >
              <option value="">Tất cả</option>
              <option value="active">Đang hiệu lực</option>
              <option value="cancelled">Đã hủy</option>
            </select>
          </label>
          <button type="submit" className="rounded-lg border border-primary px-5 py-2 text-base font-semibold text-primary hover:bg-primary/10">
            Lọc
          </button>
        </form>

        {loading && !result && <div className="h-12 animate-pulse rounded-lg bg-page" aria-busy="true" />}
        {error && (
          <div role="alert" className="flex flex-wrap items-center justify-between gap-3 rounded-lg bg-danger/10 px-4 py-3 text-base text-danger">
            <span>{error}</span>
            <button type="button" onClick={refresh} className="rounded-lg border border-danger px-3 py-1.5 font-semibold">Thử lại</button>
          </div>
        )}

        {result && !error && (
          <div className={loading ? 'opacity-60 transition-opacity' : 'transition-opacity'}>
            {result.items.length === 0
              ? <p className="py-10 text-center text-pending">Bạn chưa có đề tài nào phù hợp</p>
              : (
                <TopicTable
                  items={result.items}
                  periodNames={periodNames}
                  onSelect={id => void handleSelect(id)}
                  actions={item => {
                    const locked = item.coNhom || item.daHuy
                    const hint = item.daHuy ? 'Đề tài đã hủy' : item.coNhom ? 'Đã có nhóm đăng ký' : undefined
                    return (
                      <span className="flex gap-2">
                        <button type="button" disabled={locked} title={hint} onClick={() => void openEdit(item)}
                          className="rounded-lg border border-gray-200 px-3 py-1 hover:bg-page disabled:opacity-40">Sửa</button>
                        <button type="button" disabled={locked} title={hint} onClick={() => void handleCancelTopic(item)}
                          className="rounded-lg border border-danger px-3 py-1 text-danger hover:bg-danger/10 disabled:opacity-40">Hủy</button>
                      </span>
                    )
                  }}
                />
              )}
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

      {detail && <TopicDetailPanel topic={detail} periodName={periodNames[detail.maDot]} onClose={() => setDetail(null)} />}
    </div>
  )
}
