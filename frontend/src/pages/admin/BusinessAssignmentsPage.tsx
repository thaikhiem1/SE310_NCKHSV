import { useCallback, useEffect, useMemo, useState } from 'react'
import { adminAccountsService, type AssignmentData } from '../../services/adminAccountsService'
import { getErrorMessage } from '../../utils/getErrorMessage'

type View = 'lecturer' | 'council'
type RoleFilter = 'all' | 'GVHD' | 'GVPB'
type StatusFilter = 'all' | 'active' | 'ended'

const primaryButton = 'inline-flex items-center justify-center gap-2 rounded-xl border border-slate-200 bg-white px-4 py-2.5 text-sm font-semibold text-slate-700 transition hover:bg-slate-50 disabled:cursor-not-allowed disabled:opacity-50'
const fieldClass = 'h-10 w-full rounded-xl border border-slate-200 bg-white px-3 text-sm text-slate-800 outline-none transition focus:border-blue-500 focus:ring-4 focus:ring-blue-100'
const formatDate = (value: string) => {
  const date = new Date(value)
  return Number.isNaN(date.getTime()) ? '—' : new Intl.DateTimeFormat('vi-VN', { day: '2-digit', month: '2-digit', year: 'numeric' }).format(date)
}
const councilRoleLabel: Record<string, string> = { ChuTich: 'Chủ tịch', ThuKy: 'Thư ký', UyVien: 'Ủy viên' }

export default function BusinessAssignmentsPage() {
  const [data, setData] = useState<AssignmentData | null>(null)
  const [roundInput, setRoundInput] = useState('')
  const [selectedRound, setSelectedRound] = useState<number | undefined>()
  const [search, setSearch] = useState('')
  const [role, setRole] = useState<RoleFilter>('all')
  const [status, setStatus] = useState<StatusFilter>('all')
  const [view, setView] = useState<View>('lecturer')
  const [error, setError] = useState('')
  const [loading, setLoading] = useState(true)
  const [refreshKey, setRefreshKey] = useState(0)

  const load = useCallback(async () => {
    setLoading(true)
    try {
      const result = await adminAccountsService.assignments(selectedRound)
      setData(result)
      setError('')
    } catch (e) {
      setError(getErrorMessage(e))
    } finally {
      setLoading(false)
    }
  }, [selectedRound])
  useEffect(() => { void load() }, [load, refreshKey])

  const applyRound = () => {
    const value = roundInput.trim()
    if (value && (!/^\d+$/.test(value) || Number(value) < 1 || !Number.isSafeInteger(Number(value)))) {
      setError('Mã đợt phải là số nguyên dương.')
      return
    }
    setError('')
    setSelectedRound(value ? Number(value) : undefined)
    setRefreshKey(n => n + 1)
  }
  const clearFilters = () => { setSearch(''); setRole('all'); setStatus('all'); setRoundInput(''); setSelectedRound(undefined); setRefreshKey(n => n + 1) }
  const normalize = (value: string) => value.normalize('NFD').replace(/[\u0300-\u036f]/g, '').toLowerCase()
  const keyword = normalize(search.trim())
  const lecturers = useMemo(() => (data?.lecturer ?? []).filter(item => {
    const matchingSearch = !keyword || normalize(`${item.hoTen} ${item.tenDeTai} ${item.role} ${item.maDot} ${item.maDeTai}`).includes(keyword)
    return matchingSearch && (role === 'all' || item.role === role) && (status === 'all' || (status === 'active' ? !item.ngayKetThuc : !!item.ngayKetThuc))
  }), [data, keyword, role, status])
  const councils = useMemo(() => (data?.councils ?? []).filter(item => !keyword || normalize(`${item.hoTen} ${item.tenHoiDong} ${item.role} ${item.maDot}`).includes(keyword)), [data, keyword])
  const allLecturers = data?.lecturer ?? []
  const activeCount = allLecturers.filter(item => !item.ngayKetThuc).length
  const supervisorCount = allLecturers.filter(item => item.role === 'GVHD' && !item.ngayKetThuc).length
  const reviewerCount = allLecturers.filter(item => item.role === 'GVPB' && !item.ngayKetThuc).length
  const roundLabel = selectedRound ? `Đợt #${selectedRound}` : 'Tất cả đợt'
  const potentiallyTruncated = (data?.lecturer.length === 200 || data?.councils.length === 200)

  return <div className="mx-auto max-w-7xl space-y-6 pb-8">
    <header className="flex flex-wrap items-start justify-between gap-4">
      <div>
        <p className="text-xs font-bold uppercase tracking-[.18em] text-blue-700">Quản trị hệ thống / Phân công</p>
        <h1 className="mt-1 text-2xl font-bold tracking-tight text-slate-900 sm:text-3xl">Vai trò nghiệp vụ</h1>
        <p className="mt-1.5 max-w-2xl text-sm text-slate-500">Tra cứu phân công hướng dẫn, phản biện và thành viên Hội đồng theo đợt nghiên cứu.</p>
      </div>
      <button type="button" className={primaryButton} disabled={loading} onClick={() => setRefreshKey(n => n + 1)} aria-label="Làm mới danh sách phân công">
        <span aria-hidden="true">↻</span> {loading ? 'Đang tải...' : 'Làm mới'}
      </button>
    </header>

    <section aria-label="Tổng quan phân công" className="grid gap-3 sm:grid-cols-2 xl:grid-cols-4">
      {[
        { label: 'GVHD đang hiệu lực', value: supervisorCount, desc: 'Phân công hướng dẫn', accent: 'text-blue-700 bg-blue-50' },
        { label: 'GVPB đang hiệu lực', value: reviewerCount, desc: 'Phân công phản biện', accent: 'text-violet-700 bg-violet-50' },
        { label: 'Tổng phân công đang hiệu lực', value: activeCount, desc: 'GVHD & GVPB', accent: 'text-emerald-700 bg-emerald-50' },
        { label: 'Thành viên Hội đồng', value: data?.councils.length ?? 0, desc: 'Theo bản ghi phân công', accent: 'text-amber-700 bg-amber-50' },
      ].map(card => <article key={card.label} className="rounded-2xl border border-slate-200 bg-white p-4 shadow-sm sm:p-5">
        <div className="flex items-start justify-between gap-3"><p className="text-sm font-medium text-slate-600">{card.label}</p><span className={`grid size-9 shrink-0 place-items-center rounded-xl text-lg font-semibold ${card.accent}`} aria-hidden="true">{card.label.startsWith('GV') ? '↗' : card.label.startsWith('Tổng') ? '✓' : '◈'}</span></div>
        <p className="mt-3 text-3xl font-bold tabular-nums text-slate-900">{loading && !data ? '—' : card.value.toLocaleString('vi-VN')}</p>
        <p className="mt-1 text-xs text-slate-500">{card.desc} · {roundLabel}</p>
      </article>)}
    </section>

    <div className="flex items-start gap-3 rounded-2xl border border-blue-200 bg-blue-50/70 p-4 text-sm text-slate-700">
      <span className="grid size-8 shrink-0 place-items-center rounded-full bg-white font-bold text-blue-700" aria-hidden="true">i</span>
      <div><p className="font-semibold text-slate-900">Quyền giám sát của Admin</p><p className="mt-1 leading-6">Trang này chỉ dùng để xem phân công. GVHD, GVPB và Hội đồng được phân công theo quyết định nghiệp vụ của <strong>Khoa</strong>; Admin không duyệt hay thay đổi các phân công tại đây. Các điều chỉnh phải đi qua quy trình có phân quyền và lưu lịch sử.</p></div>
    </div>

    <section aria-label="Bộ lọc phân công" className="rounded-2xl border border-slate-200 bg-white p-4 shadow-sm sm:p-5">
      <div className="mb-4 flex flex-wrap items-center justify-between gap-2"><h2 className="font-bold text-slate-900">Tìm kiếm & bộ lọc</h2><button type="button" onClick={clearFilters} className="text-sm font-semibold text-blue-700 hover:underline">Xóa bộ lọc</button></div>
      <div className="grid gap-3 sm:grid-cols-2 xl:grid-cols-12 xl:items-end">
        <label className="block text-xs font-semibold text-slate-600 sm:col-span-2 xl:col-span-4">Tìm giảng viên, đề tài hoặc Hội đồng
          <input className={`${fieldClass} mt-1.5`} value={search} onChange={e => setSearch(e.target.value)} placeholder="Nhập tên giảng viên, đề tài..." type="search" />
        </label>
        <form className="sm:col-span-2 xl:col-span-4" onSubmit={e => { e.preventDefault(); applyRound() }}>
          <label className="block text-xs font-semibold text-slate-600" htmlFor="assignment-round">Lọc theo mã đợt</label>
          <div className="mt-1.5 flex gap-2"><input id="assignment-round" className={fieldClass} value={roundInput} onChange={e => setRoundInput(e.target.value)} inputMode="numeric" placeholder="Tất cả đợt" aria-label="Mã đợt" /><button type="submit" className="shrink-0 rounded-xl bg-blue-700 px-3 text-sm font-semibold text-white hover:bg-blue-800">Áp dụng</button></div>
        </form>
        <label className="block text-xs font-semibold text-slate-600 xl:col-span-2">Vai trò
          <select className={`${fieldClass} mt-1.5`} value={role} disabled={view !== 'lecturer'} onChange={e => setRole(e.target.value as RoleFilter)}><option value="all">Tất cả</option><option value="GVHD">GVHD</option><option value="GVPB">GVPB</option></select>
        </label>
        <label className="block text-xs font-semibold text-slate-600 xl:col-span-2">Hiệu lực
          <select className={`${fieldClass} mt-1.5`} value={status} disabled={view !== 'lecturer'} onChange={e => setStatus(e.target.value as StatusFilter)}><option value="all">Tất cả</option><option value="active">Đang hiệu lực</option><option value="ended">Đã kết thúc</option></select>
        </label>
      </div>
      <div className="mt-3 flex flex-wrap items-center gap-2 text-xs text-slate-500"><span className="rounded-full bg-slate-100 px-3 py-1.5">Đang xem: {roundLabel}</span><span>Bộ lọc tên áp dụng ngay; đổi mã đợt cần bấm Áp dụng.</span></div>
    </section>

    {error && <div role="alert" className="rounded-xl border border-red-200 bg-red-50 px-4 py-3 text-sm text-red-700">Không thể cập nhật danh sách: {error} <button className="ml-2 font-semibold underline" type="button" onClick={() => setRefreshKey(n => n + 1)}>Thử lại</button></div>}
    {potentiallyTruncated && <div className="rounded-xl border border-amber-200 bg-amber-50 px-4 py-3 text-xs text-amber-900">API hiện giới hạn tối đa 200 bản ghi mỗi nhóm. Thống kê và kết quả hiển thị chỉ tính trên dữ liệu tải được. Hãy lọc theo mã đợt để thu hẹp kết quả.</div>}

    <section className="overflow-hidden rounded-2xl border border-slate-200 bg-white shadow-sm">
      <div className="flex flex-wrap items-center justify-between gap-3 border-b border-slate-100 px-4 py-4 sm:px-5">
        <div><h2 className="font-bold text-slate-900">Danh sách phân công</h2><p className="mt-1 text-xs text-slate-500">Dữ liệu theo phân công thực tế, bao gồm lịch sử nếu có.</p></div>
        <div className="flex rounded-xl bg-slate-100 p-1" role="tablist" aria-label="Loại phân công">
          <button type="button" role="tab" aria-selected={view === 'lecturer'} onClick={() => setView('lecturer')} className={`rounded-lg px-3 py-2 text-xs font-semibold transition sm:text-sm ${view === 'lecturer' ? 'bg-white text-blue-700 shadow-sm' : 'text-slate-600 hover:text-slate-900'}`}>GVHD / GVPB <span className="ml-1 text-xs text-slate-400">{allLecturers.length}</span></button>
          <button type="button" role="tab" aria-selected={view === 'council'} onClick={() => setView('council')} className={`rounded-lg px-3 py-2 text-xs font-semibold transition sm:text-sm ${view === 'council' ? 'bg-white text-blue-700 shadow-sm' : 'text-slate-600 hover:text-slate-900'}`}>Hội đồng <span className="ml-1 text-xs text-slate-400">{data?.councils.length ?? 0}</span></button>
        </div>
      </div>
      {loading && !data ? <p className="p-10 text-center text-sm text-slate-500" role="status">Đang tải dữ liệu phân công...</p> : <>
        <div role="tabpanel" className="overflow-x-auto">
          {view === 'lecturer' ? <table className="w-full min-w-[850px] text-left text-sm">
            <thead className="bg-slate-50 text-xs uppercase tracking-wide text-slate-500"><tr><th className="px-5 py-3 font-semibold">Giảng viên</th><th className="px-4 py-3 font-semibold">Vai trò</th><th className="px-4 py-3 font-semibold">Đề tài</th><th className="px-4 py-3 font-semibold">Đợt</th><th className="px-4 py-3 font-semibold">Ngày phân công</th><th className="px-5 py-3 font-semibold">Hiệu lực</th></tr></thead>
            <tbody className="divide-y divide-slate-100">{lecturers.map(item => <tr key={item.maVaiTro} className="hover:bg-slate-50/80"><td className="px-5 py-4 font-semibold text-slate-900">{item.hoTen}</td><td className="px-4 py-4"><span className={`rounded-full px-2.5 py-1 text-xs font-bold ${item.role === 'GVHD' ? 'bg-blue-50 text-blue-700' : 'bg-violet-50 text-violet-700'}`}>{item.role}</span><p className="mt-1 text-xs text-slate-400">{item.stage}</p></td><td className="max-w-72 px-4 py-4"><span className="block truncate font-medium text-slate-800" title={item.tenDeTai}>{item.tenDeTai}</span><span className="mt-1 block text-xs text-slate-400">Đề tài #{item.maDeTai}</span></td><td className="px-4 py-4 text-slate-600">#{item.maDot}</td><td className="px-4 py-4 text-slate-600">{formatDate(item.ngayPhanCong)}</td><td className="px-5 py-4"><span className={`inline-flex items-center gap-1.5 whitespace-nowrap text-xs font-semibold ${item.ngayKetThuc ? 'text-slate-500' : 'text-emerald-700'}`}><span className={`size-2 rounded-full ${item.ngayKetThuc ? 'bg-slate-400' : 'bg-emerald-500'}`} />{item.ngayKetThuc ? 'Đã kết thúc' : 'Đang hiệu lực'}</span>{item.ngayKetThuc && <span className="mt-1 block text-xs text-slate-400">{formatDate(item.ngayKetThuc)}</span>}</td></tr>)}</tbody>
          </table> : <table className="w-full min-w-[680px] text-left text-sm"><thead className="bg-slate-50 text-xs uppercase tracking-wide text-slate-500"><tr><th className="px-5 py-3 font-semibold">Giảng viên</th><th className="px-4 py-3 font-semibold">Vai trò Hội đồng</th><th className="px-4 py-3 font-semibold">Hội đồng</th><th className="px-5 py-3 font-semibold">Đợt</th></tr></thead><tbody className="divide-y divide-slate-100">{councils.map(item => <tr key={`${item.maHoiDong}-${item.maGiangVien}`} className="hover:bg-slate-50/80"><td className="px-5 py-4 font-semibold text-slate-900">{item.hoTen}</td><td className="px-4 py-4"><span className="rounded-full bg-amber-50 px-2.5 py-1 text-xs font-semibold text-amber-800">{councilRoleLabel[item.role] ?? item.role}</span></td><td className="px-4 py-4 font-medium text-slate-700">{item.tenHoiDong}<span className="ml-2 text-xs font-normal text-slate-400">#{item.maHoiDong}</span></td><td className="px-5 py-4 text-slate-600">#{item.maDot}</td></tr>)}</tbody></table>}
        </div>
        {((view === 'lecturer' && lecturers.length === 0) || (view === 'council' && councils.length === 0)) && <div className="border-t border-slate-100 px-5 py-12 text-center"><div aria-hidden="true" className="mx-auto grid size-12 place-items-center rounded-2xl bg-slate-100 text-xl text-slate-400">⌕</div><h3 className="mt-3 font-semibold text-slate-700">{view === 'council' ? 'Chưa có phân công Hội đồng phù hợp' : 'Không tìm thấy phân công phù hợp'}</h3><p className="mt-1 text-sm text-slate-500">{view === 'council' ? 'Hãy kiểm tra lại đợt hoặc từ khóa tìm kiếm.' : 'Thử thay đổi bộ lọc vai trò, hiệu lực hoặc mã đợt.'}</p></div>}
        <div className="flex flex-wrap items-center justify-between gap-2 border-t border-slate-100 bg-slate-50/60 px-5 py-3 text-xs text-slate-500"><span>Hiển thị <strong className="text-slate-700">{view === 'lecturer' ? lecturers.length : councils.length}</strong> bản ghi · {roundLabel}</span><span>{loading ? 'Đang cập nhật...' : 'Chế độ chỉ đọc'}</span></div>
      </>}
    </section>
    <p className="text-xs leading-5 text-slate-500">Cần thay đổi phân công? Người có quyền Khoa thực hiện trong các màn hình nghiệp vụ tương ứng; Admin chỉ tra cứu và không thể thao tác thay từ trang này.</p>
  </div>
}
