import { useCallback, useEffect, useState } from 'react'
import KanbanBoard from '../../components/kanban/KanbanBoard'
import KanbanSummaryPanel from '../../components/kanban/KanbanSummaryPanel'
import { formatDate, panel, primary, secondary } from './shared'
import {
  kanbanService, type KanbanProgressFilters, type KanbanProgressItem, type KanbanProgressPage, type KanbanProgressQuery,
} from '../../services/kanbanService'
import { MIDTERM_STATUS } from '../../services/midtermService'
import { getErrorMessage } from '../../utils/getErrorMessage'
import { toast } from '../../utils/toast'

const PAGE_SIZE = 20
const input = 'rounded-lg border border-slate-300 bg-white px-3 py-2 text-base outline-none focus:border-primary focus:ring-2 focus:ring-primary/20'

function Tile({ label, value, tone }: { label: string; value: number; tone: string }) {
  return (
    <div className={`rounded-2xl border p-4 shadow-sm ${tone}`}>
      <p className="text-sm font-medium opacity-80">{label}</p>
      <p className="mt-1 text-3xl font-bold">{value}</p>
    </div>
  )
}

const daysLeft = (iso: string | null) => (iso ? Math.ceil((Date.parse(iso) - Date.now()) / 86_400_000) : null)

function DueText({ iso }: { iso: string | null }) {
  const left = daysLeft(iso)
  if (!iso || left === null) return null
  const tone = left < 0 ? 'text-rose-700 font-semibold' : left <= 3 ? 'text-amber-700 font-semibold' : 'text-slate-500'
  return <span className={`block text-xs ${tone}`}>{left < 0 ? `Quá hạn ${-left} ngày` : left === 0 ? 'Hạn hôm nay' : `Còn ${left} ngày`}</span>
}

/** K07: Khoa theo dõi tiến độ Kanban của từng nhóm. Chỉ đọc, không thao tác được trên bảng. */
export default function KanbanProgressPage() {
  const [filters, setFilters] = useState<KanbanProgressFilters | null>(null)
  const [query, setQuery] = useState<KanbanProgressQuery>({ sapXep: 'quaHan', page: 1, pageSize: PAGE_SIZE })
  const [search, setSearch] = useState('')
  const [data, setData] = useState<KanbanProgressPage | null>(null)
  const [loading, setLoading] = useState(true)
  const [exporting, setExporting] = useState(false)
  const [selected, setSelected] = useState<KanbanProgressItem | null>(null)

  useEffect(() => { kanbanService.progressFilters().then(setFilters).catch(e => toast.error(getErrorMessage(e))) }, [])

  // Chờ một nhịp sau khi gõ tìm kiếm rồi mới gọi API.
  useEffect(() => {
    const handle = setTimeout(() => setQuery(q => (q.tuKhoa === (search || undefined) ? q : { ...q, tuKhoa: search || undefined, page: 1 })), 350)
    return () => clearTimeout(handle)
  }, [search])

  const load = useCallback(async () => {
    setLoading(true)
    try { setData(await kanbanService.progress(query)) }
    catch (e) { toast.error(getErrorMessage(e)) }
    finally { setLoading(false) }
  }, [query])
  useEffect(() => { void load() }, [load])

  const change = (patch: Partial<KanbanProgressQuery>) => setQuery(q => ({ ...q, ...patch, page: 1 }))

  const exportFile = async (extra: Partial<KanbanProgressQuery> = {}) => {
    setExporting(true)
    try {
      await kanbanService.exportProgress({ ...query, ...extra, page: undefined, pageSize: undefined })
      toast.success('Đã tải file Excel.')
    } catch (e) { toast.error(getErrorMessage(e)) }
    finally { setExporting(false) }
  }

  // ----- Chi tiết một nhóm (chỉ đọc) -----
  if (selected) {
    return (
      <div className="space-y-4">
        <div className="flex flex-wrap items-center justify-between gap-3 rounded-2xl border border-slate-300 bg-white p-4 shadow-sm">
          <div className="min-w-0">
            <button type="button" className="text-base font-medium text-primary hover:underline" onClick={() => setSelected(null)}>&larr; Quay lại danh sách</button>
            <h2 className="mt-1 text-xl font-bold leading-snug text-slate-900">{selected.tenDeTai}</h2>
            <p className="text-sm text-slate-600">Chủ nhiệm: {selected.truongNhom} · GVHD: {selected.gvhd || 'Chưa có'} · {selected.tenDot}</p>
          </div>
          <div className="flex items-center gap-2">
            <span className="rounded-full bg-slate-200 px-3 py-1 text-sm font-semibold text-slate-800">Chỉ xem, được bình luận trên task</span>
            <button className={secondary} disabled={exporting} onClick={() => void exportFile({ maDeTai: selected.maDeTai, maDot: undefined, maGiangVien: undefined, tuKhoa: undefined, chiQuaHan: false, chuaCoSprint: false })}>
              {exporting ? 'Đang xuất...' : 'Xuất Excel nhóm này'}
            </button>
          </div>
        </div>
        <KanbanSummaryPanel topicId={selected.maDeTai} />
        <KanbanBoard topicId={selected.maDeTai} />
      </div>
    )
  }

  // ----- Danh sách các nhóm -----
  const summary = data?.tongHop
  const totalPages = data ? Math.max(1, Math.ceil(data.total / data.pageSize)) : 1
  return (
    <div className="space-y-5">
      <section aria-label="Tổng hợp" className="grid gap-3 sm:grid-cols-2 xl:grid-cols-4">
        <Tile label="Nhóm đang thực hiện" value={summary?.soNhom ?? 0} tone="border-slate-300 bg-white text-slate-900" />
        <Tile label="Nhóm có task quá hạn" value={summary?.nhomQuaHan ?? 0} tone="border-rose-200 bg-rose-50 text-rose-800" />
        <Tile label="Nhóm chưa có sprint đang chạy" value={summary?.nhomChuaCoSprint ?? 0} tone="border-amber-200 bg-amber-50 text-amber-900" />
        <Tile label="Tổng task quá hạn" value={summary?.tongTaskQuaHan ?? 0} tone="border-rose-200 bg-white text-rose-700" />
      </section>

      <section aria-label="Bộ lọc" className={panel}>
        <div className="flex flex-wrap items-end gap-3">
          <label className="text-sm font-medium text-slate-700">Đợt
            <select className={`${input} mt-1 block`} value={query.maDot ?? ''} onChange={e => change({ maDot: e.target.value ? Number(e.target.value) : undefined })}>
              <option value="">Tất cả đợt</option>
              {filters?.dots.map(d => <option key={d.ma} value={d.ma}>{d.ten}</option>)}
            </select>
          </label>
          <label className="text-sm font-medium text-slate-700">GVHD
            <select className={`${input} mt-1 block`} value={query.maGiangVien ?? ''} onChange={e => change({ maGiangVien: e.target.value ? Number(e.target.value) : undefined })}>
              <option value="">Tất cả giảng viên</option>
              {filters?.giangViens.map(g => <option key={g.ma} value={g.ma}>{g.ten}</option>)}
            </select>
          </label>
          <label className="min-w-56 flex-1 text-sm font-medium text-slate-700">Tìm đề tài
            <input className={`${input} mt-1 block w-full`} placeholder="Nhập tên đề tài..." value={search} onChange={e => setSearch(e.target.value)} />
          </label>
          <label className="text-sm font-medium text-slate-700">Sắp xếp
            <select className={`${input} mt-1 block`} value={query.sapXep} onChange={e => change({ sapXep: e.target.value as KanbanProgressQuery['sapXep'] })}>
              <option value="quaHan">Nhiều task quá hạn trước</option>
              <option value="tienDo">Tiến độ thấp trước</option>
              <option value="ten">Tên đề tài</option>
            </select>
          </label>
          <button className={primary} disabled={exporting || !data || data.total === 0} onClick={() => void exportFile()}>
            {exporting ? 'Đang xuất...' : 'Xuất Excel'}
          </button>
        </div>
        <div className="mt-3 flex flex-wrap gap-x-6 gap-y-2 text-base">
          <label className="flex items-center gap-2"><input type="checkbox" checked={!!query.chiQuaHan} onChange={e => change({ chiQuaHan: e.target.checked })} />Chỉ nhóm có task quá hạn</label>
          <label className="flex items-center gap-2"><input type="checkbox" checked={!!query.chuaCoSprint} onChange={e => change({ chuaCoSprint: e.target.checked })} />Chỉ nhóm chưa có sprint đang chạy</label>
        </div>
      </section>

      <section aria-label="Danh sách nhóm" className="overflow-x-auto rounded-2xl border border-slate-300 bg-white shadow-sm" aria-busy={loading}>
        <table className="w-full min-w-[68rem] text-left text-base">
          <thead className="bg-slate-100 text-sm text-slate-700">
            <tr>
              <th className="p-3">Đề tài</th><th className="p-3">Chủ nhiệm / GVHD</th><th className="w-56 p-3">Tiến độ</th>
              <th className="p-3 text-center">Chờ duyệt</th><th className="p-3 text-center">Quá hạn</th><th className="p-3">Sprint đang chạy</th><th className="p-3">Milestone gần nhất</th><th className="p-3">Giữa kỳ</th>
            </tr>
          </thead>
          <tbody>
            {loading && !data && [1, 2, 3].map(i => <tr key={i}><td colSpan={8} className="p-3"><div className="h-10 animate-pulse rounded-lg bg-slate-200" /></td></tr>)}
            {data?.items.map(item => (
              <tr key={item.maDeTai} className="cursor-pointer border-t border-slate-200 align-top hover:bg-slate-50" onClick={() => setSelected(item)}>
                <td className="p-3">
                  <button type="button" className="text-left font-semibold text-primary underline-offset-2 hover:underline" onClick={() => setSelected(item)}>{item.tenDeTai}</button>
                  <span className="block text-xs text-slate-500">{item.tenDot} · {item.soThanhVien} thành viên</span>
                </td>
                <td className="p-3 text-sm"><span className="block">{item.truongNhom}</span><span className="block text-slate-500">{item.gvhd || 'Chưa có GVHD'}</span></td>
                <td className="p-3">
                  <div className="h-2.5 overflow-hidden rounded-full bg-slate-200"><div className="h-full rounded-full bg-emerald-500" style={{ width: `${item.tienDo}%` }} /></div>
                  <span className="mt-1 block text-sm font-semibold text-slate-800">{item.taskXong}/{item.tongTask} task · {item.tienDo}%</span>
                </td>
                <td className="p-3 text-center">{item.choDuyet > 0 ? <span className="rounded-full bg-amber-100 px-2.5 py-0.5 font-semibold text-amber-900">{item.choDuyet}</span> : <span className="text-slate-400">0</span>}</td>
                <td className="p-3 text-center">{item.quaHan > 0 ? <span className="rounded-full bg-rose-600 px-2.5 py-0.5 font-semibold text-white">{item.quaHan}</span> : <span className="text-slate-400">0</span>}</td>
                <td className="p-3 text-sm">{item.sprintDangChay
                  ? <><span className="block font-medium">{item.sprintDangChay}</span><DueText iso={item.hanSprint} /></>
                  : <span className="rounded-full bg-amber-100 px-2.5 py-0.5 font-medium text-amber-900">Chưa có sprint chạy</span>}</td>
                <td className="p-3 text-sm">{item.milestoneGanNhat
                  ? <><span className="block font-medium">🚩 {item.milestoneGanNhat}</span><span className="block text-xs text-slate-500">{formatDate(item.hanMilestone)}</span><DueText iso={item.hanMilestone} /></>
                  : <span className="text-slate-400">Chưa có</span>}</td>
                <td className="p-3 text-sm"><span className={`rounded-full px-2.5 py-0.5 font-medium ${MIDTERM_STATUS[item.giuaKy].chip}`}>{MIDTERM_STATUS[item.giuaKy].label}</span></td>
              </tr>
            ))}
            {data && data.items.length === 0 && (
              <tr><td colSpan={8} className="p-8 text-center text-base text-slate-500">
                {data.tongHop.soNhom === 0 ? 'Chưa có đề tài nào đang thực hiện.' : 'Không có nhóm nào khớp bộ lọc.'}
              </td></tr>
            )}
          </tbody>
        </table>
      </section>

      {data && data.total > data.pageSize && (
        <nav aria-label="Phân trang" className="flex items-center justify-between gap-3">
          <p className="text-sm text-slate-600">Trang {data.page}/{totalPages} · {data.total} nhóm</p>
          <div className="flex gap-2">
            <button className={secondary} disabled={data.page <= 1} onClick={() => setQuery(q => ({ ...q, page: (q.page ?? 1) - 1 }))}>Trước</button>
            <button className={secondary} disabled={data.page >= totalPages} onClick={() => setQuery(q => ({ ...q, page: (q.page ?? 1) + 1 }))}>Sau</button>
          </div>
        </nav>
      )}
    </div>
  )
}
