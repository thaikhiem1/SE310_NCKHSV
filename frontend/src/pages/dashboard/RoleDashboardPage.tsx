import { useCallback, useEffect, useState } from 'react'
import { Link } from 'react-router-dom'
import { dashboardService, type DashboardData } from '../../services/dashboardService'
import { getErrorMessage } from '../../utils/getErrorMessage'
import { topicStatusLabel } from '../../utils/topicDisplay'

const descriptions: Record<string, string> = {
  Admin: 'Tổng quan tài khoản, đợt nghiên cứu và hoạt động hệ thống.',
  Khoa: 'Theo dõi phê duyệt, nhóm nghiên cứu và các yêu cầu cần xử lý.',
  GiangVien: 'Đề tài công bố, phân công hướng dẫn và phản biện của bạn.',
  SinhVien: 'Nhóm, đề tài và các việc liên quan trực tiếp đến bạn.',
}

export default function RoleDashboardPage() {
  const [data, setData] = useState<DashboardData | null>(null)
  const [error, setError] = useState('')
  const [loading, setLoading] = useState(true)
  const load = useCallback(async (signal?: AbortSignal) => {
    setLoading(true)
    try {
      const result = await dashboardService.get(signal)
      if (signal?.aborted) return
      setData(result)
      setError('')
    } catch (e) {
      if (signal?.aborted) return
      setError(getErrorMessage(e))
    } finally {
      if (!signal?.aborted) setLoading(false)
    }
  }, [])
  useEffect(() => { const controller = new AbortController(); void load(controller.signal); return () => controller.abort() }, [load])

  const facultyQueue = data?.role === 'Khoa' ? data.cards.filter(card => ['Đề tài chờ Khoa duyệt', 'Yêu cầu chờ duyệt', 'Chờ phân công GVPB', 'Chờ xác nhận đề cương', 'Chờ xác nhận thực hiện'].includes(card.label)) : []
  const facultyLinks = data?.role === 'Khoa' ? data.actions.filter(action => action.to.startsWith('/khoa/approvals/')) : []

  return <div className="mx-auto max-w-7xl space-y-6">
    <header className="flex flex-wrap items-center justify-between gap-3">
      <div><h1 className="text-2xl font-bold">Dashboard {data?.role === 'Admin' ? 'hệ thống' : data?.role === 'Khoa' ? 'Khoa' : data?.role === 'GiangVien' ? 'Giảng viên' : 'Sinh viên'}</h1>
        <p className="mt-1 text-sm text-pending">{descriptions[data?.role ?? ''] ?? 'Tổng quan theo vai trò'}</p></div>
      <button type="button" onClick={() => void load()} disabled={loading} className="rounded-lg border border-gray-300 bg-white px-4 py-2 text-sm font-semibold disabled:opacity-50">Làm mới</button>
    </header>
    {error && <div role="alert" className="rounded-xl border border-red-200 bg-red-50 p-4 text-red-700">{error}</div>}
    {loading && !data && <p role="status" className="rounded-xl border bg-white p-5">Đang tải số liệu...</p>}
    {data && <>
      <section className="rounded-2xl border border-gray-200 bg-white p-5 shadow-sm">
        <h2 className="text-lg font-semibold">Đợt nghiên cứu hiện tại</h2>
        {data.currentRound ? <p className="mt-2 text-sm">{data.currentRound.tenDot} <span className="ml-2 text-pending">(Đã kích hoạt)</span></p> : <p className="mt-2 text-sm text-pending">Hiện không có đợt được kích hoạt.</p>}
      </section>
      <section aria-label="Thống kê" className="grid grid-cols-1 gap-4 sm:grid-cols-2 xl:grid-cols-4">
        {data.cards.map(item => <article key={item.label} className="rounded-2xl border border-gray-200 bg-white p-5 shadow-sm">
          <p className="text-sm text-pending">{item.label}</p><p className="mt-3 text-3xl font-bold tabular-nums">{item.value.toLocaleString('vi-VN')}</p>
        </article>)}
      </section>
      {data.role === 'Khoa' && <section className="rounded-2xl border border-slate-200 bg-white p-5 shadow-sm sm:p-6" aria-label="Các đầu việc của Khoa">
        <div className="flex flex-wrap items-start justify-between gap-2">
          <div><p className="text-xs font-semibold uppercase tracking-widest text-blue-700">Đầu việc ưu tiên</p><h2 className="mt-1 text-lg font-bold text-slate-900">Hàng chờ xét duyệt & phân công</h2><p className="mt-1 text-sm text-slate-500">Tổng hợp theo trạng thái đề tài của đợt đang kích hoạt. Các số liệu là hàng chờ, không phải số thao tác quá hạn.</p></div>
          <span className="rounded-full bg-blue-50 px-3 py-1 text-xs font-semibold text-blue-700">{facultyQueue.reduce((sum, row) => sum + row.value, 0)} mục đang chờ</span>
        </div>
        <div className="mt-5 grid gap-3 sm:grid-cols-2 xl:grid-cols-3">
          {facultyQueue.map((item, index) => <article key={item.label} className="flex items-center justify-between rounded-xl border border-slate-200 bg-slate-50/70 px-4 py-3.5">
            <div><p className="text-sm font-semibold text-slate-700">{item.label}</p><p className="mt-1 text-xs text-slate-500">{index === 0 ? 'GVHD đã xác nhận' : index === 1 ? 'Yêu cầu xử lý' : 'Đợt hiện tại'}</p></div>
            <span className={`rounded-lg px-3 py-1.5 text-xl font-bold tabular-nums ${item.value > 0 ? 'bg-amber-50 text-amber-700' : 'bg-white text-slate-500'}`}>{item.value}</span>
          </article>)}
        </div>
        <div className="mt-5 flex flex-wrap gap-2">{facultyLinks.map(action => <Link key={action.to} to={action.to} className="rounded-xl border border-blue-200 bg-blue-50 px-3.5 py-2 text-sm font-semibold text-blue-700 transition hover:bg-blue-100">{action.label} <span aria-hidden="true">↗</span></Link>)}</div>
      </section>}
      <div className="grid grid-cols-1 gap-5 lg:grid-cols-3">
        <section className="rounded-2xl border border-gray-200 bg-white p-5 shadow-sm lg:col-span-2">
          <h2 className="text-lg font-semibold">Đề tài liên quan gần đây</h2>
          {!data.recent.length ? <p className="mt-4 text-sm text-pending">Chưa có đề tài phù hợp để hiển thị.</p> : <ul className="mt-4 divide-y divide-gray-100">{data.recent.map((r, i) => <li key={`${r.title}-${i}`} className="flex flex-wrap items-center justify-between gap-2 py-3 text-sm"><span className="font-medium">{r.title}</span><span className="rounded-lg bg-slate-100 px-3 py-1 text-slate-600">{topicStatusLabel(r.status)}</span></li>)}</ul>}
        </section>
        <section className="rounded-2xl border border-gray-200 bg-white p-5 shadow-sm">
          <h2 className="text-lg font-semibold">Truy cập nhanh</h2><nav aria-label="Thao tác nhanh" className="mt-4 space-y-2">
          {data.actions.map(a => <Link key={a.to} to={a.to} className="block rounded-lg border border-gray-200 p-3 text-sm font-medium hover:bg-slate-50">{a.label}</Link>)}
          </nav>
        </section>
      </div>
    </>}
  </div>
}
