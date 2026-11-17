import { useEffect, useState } from 'react'
import { Link } from 'react-router-dom'
import { registrationService } from '../../services/registrationService'
import type { Registration } from '../../types/registrations'
import { errorMessage } from './uiHelpers'

export default function KhoaRegistrationConfigurationSelectionPage() {
  const [rounds, setRounds] = useState<Registration[]>([])
  const [selectedId, setSelectedId] = useState('')
  const [page, setPage] = useState(1)
  const [total, setTotal] = useState(0)
  const [loading, setLoading] = useState(true)
  const [error, setError] = useState('')
  const [reload, setReload] = useState(0)

  useEffect(() => {
    let active = true
    registrationService.list(page)
      .then(result => {
        if (!active) return
        setRounds(result.items)
        setTotal(result.total)
        setSelectedId(current => result.items.some(item => String(item.maDot) === current) ? current : '')
        setError('')
      })
      .catch((e: unknown) => { if (active) { setError(errorMessage(e)); setRounds([]); setSelectedId('') } })
      .finally(() => { if (active) setLoading(false) })
    return () => { active = false }
  }, [page, reload])

  const selected = rounds.find(round => String(round.maDot) === selectedId)
  const pageCount = Math.max(1, Math.ceil(total / 20))

  return <section className="space-y-5 rounded-2xl border border-gray-200 bg-white p-4 shadow-sm sm:p-6 lg:p-8">
    <div>
      <h1 className="text-xl font-bold">Xem cấu hình đợt nghiên cứu</h1>
      <p className="mt-2 text-sm text-slate-600">Khoa được xem mốc thời gian, quy định và trọng số của từng đợt. Việc chỉnh sửa và kích hoạt thuộc quyền Admin.</p>
    </div>
    {error && <p role="alert" className="rounded-lg bg-red-50 p-3 text-sm text-red-700">{error}</p>}
    <div className="flex flex-wrap items-end gap-3">
      <label className="block min-w-64 flex-1 text-sm font-medium" htmlFor="khoa-config-round">
        Đợt nghiên cứu
        <select id="khoa-config-round" className="mt-2 w-full rounded-lg border border-slate-300 bg-white px-3 py-2" value={selectedId} disabled={loading || rounds.length === 0} onChange={e => setSelectedId(e.target.value)}>
          <option value="">Vui lòng chọn đợt cần xem</option>
          {rounds.map(round => <option key={round.maDot} value={round.maDot}>{round.tenDot}</option>)}
        </select>
      </label>
      {selected && <Link to={`/khoa/round-config/view/${selected.maDot}`} className="rounded-lg bg-blue-800 px-5 py-2.5 text-sm font-semibold text-white">Xem cấu hình</Link>}
    </div>
    {loading && <p role="status" className="text-sm text-slate-600">Đang tải danh sách đợt...</p>}
    {!loading && !error && total === 0 && <p className="text-sm text-slate-600">Chưa có đợt nghiên cứu.</p>}
    {total > 20 && <div className="flex items-center gap-3 text-sm">
      <button type="button" disabled={page <= 1} onClick={() => { setLoading(true); setPage(p => p - 1) }} className="rounded-lg border px-3 py-2 disabled:opacity-40">Trước</button>
      <span>Trang {page} / {pageCount}</span>
      <button type="button" disabled={page >= pageCount} onClick={() => { setLoading(true); setPage(p => p + 1) }} className="rounded-lg border px-3 py-2 disabled:opacity-40">Sau</button>
    </div>}
    <button type="button" onClick={() => { setLoading(true); setReload(n => n + 1) }} className="text-sm font-medium text-blue-800 underline">Làm mới</button>
  </section>
}
