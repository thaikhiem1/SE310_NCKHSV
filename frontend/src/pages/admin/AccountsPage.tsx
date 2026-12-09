import { useCallback, useEffect, useId, useState, type FormEvent } from 'react'
import { adminAccountsService, type Account, type AccountPayload } from '../../services/adminAccountsService'
import { getErrorMessage } from '../../utils/getErrorMessage'
import { useAuthSession } from '../../hooks/useAuthSession'

const roles = [
  { code: 0, label: 'SinhVien', display: 'Sinh viên' },
  { code: 1, label: 'GiangVien', display: 'Giảng viên' },
  { code: 2, label: 'Khoa', display: 'Khoa' },
  { code: 3, label: 'Admin', display: 'Admin' },
]
const empty: AccountPayload = { maSo: '', hoTen: '', email: '', khoa: '', vaiTroHeThong: 0, daKhoa: false, password: '' }
const inputClass = 'mt-1.5 w-full rounded-xl border border-slate-200 bg-white px-3.5 py-2.5 text-sm text-slate-800 outline-none transition focus:border-blue-500 focus:ring-4 focus:ring-blue-100 disabled:bg-slate-100 disabled:text-slate-500'
const primaryButton = 'inline-flex items-center justify-center gap-2 rounded-xl bg-blue-700 px-4 py-2.5 text-sm font-semibold text-white shadow-sm transition hover:bg-blue-800 disabled:cursor-not-allowed disabled:opacity-50'
const secondaryButton = 'inline-flex items-center justify-center gap-2 rounded-xl border border-slate-200 bg-white px-4 py-2.5 text-sm font-semibold text-slate-700 transition hover:border-slate-300 hover:bg-slate-50 disabled:cursor-not-allowed disabled:opacity-50'
const roleStyles: Record<string, string> = {
  Admin: 'bg-violet-50 text-violet-700 ring-violet-200',
  Khoa: 'bg-amber-50 text-amber-700 ring-amber-200',
  GiangVien: 'bg-blue-50 text-blue-700 ring-blue-200',
  SinhVien: 'bg-slate-100 text-slate-700 ring-slate-200',
}
const roleName = (key: string) => roles.find(r => r.label === key)?.display ?? key
const roleCode = (key: string) => roles.find(r => r.label === key)?.code ?? 0
const initials = (name: string) => name.trim().split(/\s+/).slice(-2).map(w => w.charAt(0)).join('').toUpperCase()

export default function AccountsPage() {
  const { user } = useAuthSession()
  const titleId = useId()
  const [items, setItems] = useState<Account[]>([])
  const [total, setTotal] = useState(0)
  const [searchText, setSearchText] = useState('')
  const [search, setSearch] = useState('')
  const [filter, setFilter] = useState('')
  const [page, setPage] = useState(1)
  const [editing, setEditing] = useState<Account | null | undefined>(undefined)
  const [form, setForm] = useState<AccountPayload>(empty)
  const [busy, setBusy] = useState(false)
  const [menuId, setMenuId] = useState<number | null>(null)
  const [menuPosition, setMenuPosition] = useState({ top: 0, left: 0 })
  const [resetTarget, setResetTarget] = useState<Account | null>(null)
  const [resetValue, setResetValue] = useState('')
  const [showPassword, setShowPassword] = useState(false)
  const [loading, setLoading] = useState(false)
  const [error, setError] = useState('')
  const [message, setMessage] = useState('')

  useEffect(() => {
    const id = window.setTimeout(() => { setSearch(searchText.trim()); setPage(1) }, 300)
    return () => window.clearTimeout(id)
  }, [searchText])

  const load = useCallback(async (signal?: AbortSignal) => {
    setLoading(true)
    try {
      const result = await adminAccountsService.list(search, filter, page)
      if (signal?.aborted) return
      setItems(result.items)
      setTotal(result.total)
      setError('')
    } catch (e) {
      if (!signal?.aborted) setError(getErrorMessage(e))
    } finally {
      if (!signal?.aborted) setLoading(false)
    }
  }, [search, filter, page])
  useEffect(() => { const controller = new AbortController(); void load(controller.signal); return () => controller.abort() }, [load])
  useEffect(() => { if (menuId === null) return; const close = (e: KeyboardEvent) => { if (e.key === 'Escape') setMenuId(null) }; window.addEventListener('keydown', close); return () => window.removeEventListener('keydown', close) }, [menuId])

  const openNew = () => { setEditing(null); setForm({ ...empty }); setShowPassword(false); setMenuId(null); setError(''); setMessage('') }
  const openEdit = (account: Account) => { setEditing(account); setForm({ maSo: account.maSo, hoTen: account.hoTen, email: account.email, khoa: account.khoa, vaiTroHeThong: roleCode(account.vaiTroHeThong), daKhoa: account.daKhoa }); setMenuId(null); setError(''); setMessage('') }
  const save = async (event: FormEvent<HTMLFormElement>) => {
    event.preventDefault(); setBusy(true); setError('')
    try {
      if (editing) await adminAccountsService.update(editing.maNguoiDung, form)
      else await adminAccountsService.create(form)
      setMessage(editing ? 'Đã cập nhật thông tin tài khoản.' : 'Đã tạo tài khoản mới.')
      setEditing(undefined); await load()
    } catch (e) { setError(getErrorMessage(e)) } finally { setBusy(false) }
  }
  const lock = async (account: Account) => {
    setMenuId(null)
    const action = account.daKhoa ? 'mở khóa' : 'khóa'
    if (!window.confirm(`Xác nhận ${action} tài khoản ${account.maSo} (${account.hoTen})?`)) return
    setBusy(true); setError('')
    try {
      await adminAccountsService.update(account.maNguoiDung, { hoTen: account.hoTen, email: account.email, khoa: account.khoa, vaiTroHeThong: roleCode(account.vaiTroHeThong), daKhoa: !account.daKhoa })
      setMessage(`Đã ${action} tài khoản ${account.maSo}.`); await load()
    } catch (e) { setError(getErrorMessage(e)) } finally { setBusy(false) }
  }
  const reset = async (event: FormEvent<HTMLFormElement>) => {
    event.preventDefault()
    if (!resetTarget || resetValue.length < 8 || resetValue.length > 128) { setError('Mật khẩu phải từ 8 đến 128 ký tự.'); return }
    setBusy(true); setError('')
    try {
      await adminAccountsService.resetPassword(resetTarget.maNguoiDung, resetValue)
      setMessage(`Đã đặt lại mật khẩu ${resetTarget.maSo} và thu hồi phiên đăng nhập cũ.`)
      setResetTarget(null); setResetValue(''); setShowPassword(false)
    } catch (e) { setError(getErrorMessage(e)) } finally { setBusy(false) }
  }
  const remove = async (account: Account) => {
    setMenuId(null)
    if (!window.confirm(`Xóa mềm tài khoản ${account.maSo} (${account.hoTen})? Người dùng sẽ không thể đăng nhập sau thao tác này.`)) return
    setBusy(true); setError('')
    try { await adminAccountsService.remove(account.maNguoiDung); setMessage(`Đã xóa mềm tài khoản ${account.maSo}.`); await load() }
    catch (e) { setError(getErrorMessage(e)) } finally { setBusy(false) }
  }
  const pageCount = Math.max(1, Math.ceil(total / 20))
  const pageStart = total === 0 ? 0 : (page - 1) * 20 + 1
  const pageEnd = Math.min(total, page * 20)
  const blockedOnPage = items.filter(a => a.daKhoa).length

  return <div className="mx-auto max-w-7xl space-y-6 pb-10" onClick={() => { if (menuId !== null) setMenuId(null) }}>
    <header className="flex flex-wrap items-end justify-between gap-4">
      <div className="space-y-1.5">
        <div className="text-xs font-semibold uppercase tracking-[.17em] text-blue-700">Quản trị hệ thống / Người dùng</div>
        <h1 className="text-2xl font-bold tracking-tight text-slate-900 sm:text-3xl">Quản lý tài khoản</h1>
        <p className="text-sm text-slate-500">Quản lý danh tính, vai trò hệ thống và quyền truy cập của người dùng.</p>
      </div>
      <div className="flex flex-wrap gap-2">
        <button type="button" onClick={() => void load()} disabled={loading || busy} className={secondaryButton}><span aria-hidden="true">↻</span> {loading ? 'Đang tải...' : 'Làm mới'}</button>
        <button type="button" onClick={openNew} className={primaryButton}><span className="text-lg leading-none" aria-hidden="true">+</span> Thêm tài khoản</button>
      </div>
    </header>

    {error && <div role="alert" className="rounded-xl border border-red-200 bg-red-50 px-4 py-3 text-sm text-red-700">{error}</div>}
    {message && <div role="status" className="flex items-start justify-between gap-3 rounded-xl border border-emerald-200 bg-emerald-50 px-4 py-3 text-sm text-emerald-800">{message}<button type="button" className="font-semibold" onClick={() => setMessage('')} aria-label="Đóng thông báo">×</button></div>}

    <div className="grid grid-cols-1 gap-3 sm:grid-cols-3">
      <section className="rounded-2xl border border-slate-200 bg-white p-4 shadow-sm"><p className="text-xs font-semibold uppercase tracking-wide text-slate-500">Tài khoản phù hợp</p><p className="mt-2 text-3xl font-bold tabular-nums text-slate-900">{total.toLocaleString('vi-VN')}</p><p className="mt-1 text-xs text-slate-500">Theo bộ lọc hiện tại</p></section>
      <section className="rounded-2xl border border-slate-200 bg-white p-4 shadow-sm"><p className="text-xs font-semibold uppercase tracking-wide text-slate-500">Đang hiển thị</p><p className="mt-2 text-3xl font-bold tabular-nums text-blue-700">{items.length}</p><p className="mt-1 text-xs text-slate-500">Tài khoản trong trang {page}</p></section>
      <section className="rounded-2xl border border-slate-200 bg-white p-4 shadow-sm"><p className="text-xs font-semibold uppercase tracking-wide text-slate-500">Đã khóa trong trang</p><p className="mt-2 text-3xl font-bold tabular-nums text-amber-700">{blockedOnPage}</p><p className="mt-1 text-xs text-slate-500">Không bao gồm các trang khác</p></section>
    </div>

    <section className="overflow-hidden rounded-2xl border border-slate-200 bg-white shadow-sm">
      <div className="border-b border-slate-100 p-4 sm:p-5">
        <div className="flex flex-wrap items-end gap-3">
          <label className="min-w-[220px] flex-1 text-xs font-semibold text-slate-600">Tìm kiếm tài khoản
            <div className="relative mt-1.5"><span aria-hidden="true" className="pointer-events-none absolute left-3.5 top-1/2 -translate-y-1/2 text-slate-400">⌕</span><input aria-label="Tìm theo mã số, họ tên, email" className="w-full rounded-xl border border-slate-200 bg-slate-50 py-2.5 pl-9 pr-3 text-sm font-normal outline-none focus:border-blue-500 focus:bg-white focus:ring-4 focus:ring-blue-100" value={searchText} onChange={e => setSearchText(e.target.value)} placeholder="Mã số, họ tên hoặc email..." /></div>
          </label>
          <label className="min-w-44 text-xs font-semibold text-slate-600">Vai trò hệ thống
            <select aria-label="Lọc vai trò" className={inputClass + ' !mt-1.5 bg-slate-50'} value={filter} onChange={e => { setFilter(e.target.value); setPage(1) }}><option value="">Tất cả vai trò</option>{roles.map(r => <option key={r.code} value={r.label}>{r.display}</option>)}</select>
          </label>
          {(searchText || filter) && <button type="button" className={secondaryButton} onClick={() => { setSearchText(''); setFilter(''); setPage(1) }}>Xóa bộ lọc</button>}
        </div>
      </div>
      <div className="overflow-x-auto"><table className="w-full min-w-[820px] text-left text-sm">
        <thead className="bg-slate-50 text-xs font-semibold uppercase tracking-wide text-slate-500"><tr><th className="px-5 py-3.5">Người dùng</th><th className="px-4 py-3.5">Email / Khoa</th><th className="px-4 py-3.5">Vai trò</th><th className="px-4 py-3.5">Trạng thái</th><th className="px-5 py-3.5 text-right">Thao tác</th></tr></thead>
        <tbody className="divide-y divide-slate-100">
          {items.map(account => {
            const isSelf = account.maNguoiDung === user?.userId
            return <tr key={account.maNguoiDung} className="group transition-colors hover:bg-slate-50/80">
              <td className="px-5 py-3.5"><div className="flex items-center gap-3"><span aria-hidden="true" className="grid size-10 shrink-0 place-items-center rounded-xl bg-gradient-to-br from-blue-100 to-indigo-100 text-xs font-bold text-blue-800">{initials(account.hoTen)}</span><div className="min-w-0"><p className="max-w-60 truncate font-semibold text-slate-900" title={account.hoTen}>{account.hoTen} {isSelf && <span className="ml-1 text-xs font-normal text-blue-700">(Bạn)</span>}</p><p className="mt-0.5 font-mono text-xs text-slate-500">{account.maSo}</p></div></div></td>
              <td className="px-4 py-3.5"><p className="max-w-56 truncate text-slate-700" title={account.email}>{account.email}</p><p className="mt-1 max-w-56 truncate text-xs text-slate-400" title={account.khoa ?? ''}>{account.khoa || 'Chưa cập nhật khoa'}</p></td>
              <td className="px-4 py-3.5"><span className={`inline-flex rounded-full px-2.5 py-1 text-xs font-semibold ring-1 ring-inset ${roleStyles[account.vaiTroHeThong] ?? roleStyles.SinhVien}`}>{roleName(account.vaiTroHeThong)}</span></td>
              <td className="px-4 py-3.5"><span className={`inline-flex items-center gap-1.5 text-xs font-medium ${account.daKhoa ? 'text-amber-700' : 'text-emerald-700'}`}><span className={`size-2 rounded-full ${account.daKhoa ? 'bg-amber-500' : 'bg-emerald-500'}`} />{account.daKhoa ? 'Đã khóa' : 'Hoạt động'}</span></td>
              <td className="px-5 py-3.5 text-right"><div className="flex justify-end gap-2"><button type="button" onClick={() => openEdit(account)} className="rounded-lg border border-slate-200 px-3 py-1.5 text-xs font-semibold text-blue-700 hover:bg-blue-50">Sửa</button><div className="relative"><button type="button" aria-label={`Thao tác với ${account.maSo}`} aria-expanded={menuId === account.maNguoiDung} aria-haspopup="menu" className="rounded-lg border border-slate-200 px-3 py-1.5 text-base font-bold leading-[1.15] text-slate-600 hover:bg-slate-100" onClick={e => { e.stopPropagation(); const r = e.currentTarget.getBoundingClientRect(); setMenuPosition({ top: Math.min(r.bottom + 6, window.innerHeight - 155), left: Math.max(8, r.right - 208) }); setMenuId(x => x === account.maNguoiDung ? null : account.maNguoiDung) }}>···</button>
                {menuId === account.maNguoiDung && <div role="menu" className="fixed z-[100] w-52 rounded-xl border border-slate-200 bg-white p-1.5 text-left shadow-xl" style={menuPosition} onClick={e => e.stopPropagation()}>
                  <button role="menuitem" type="button" className="w-full rounded-lg px-3 py-2 text-left text-sm hover:bg-slate-100" onClick={() => { setResetTarget(account); setResetValue(''); setShowPassword(false); setError(''); setMenuId(null) }}>Đặt lại mật khẩu</button>
                  <button role="menuitem" type="button" disabled={isSelf || busy} className="w-full rounded-lg px-3 py-2 text-left text-sm text-amber-700 hover:bg-amber-50 disabled:cursor-not-allowed disabled:opacity-40" onClick={() => void lock(account)}>{account.daKhoa ? 'Mở khóa tài khoản' : 'Khóa tài khoản'}</button>
                  <div className="my-1 border-t border-slate-100" />
                  <button role="menuitem" type="button" disabled={isSelf || busy} className="w-full rounded-lg px-3 py-2 text-left text-sm text-red-700 hover:bg-red-50 disabled:cursor-not-allowed disabled:opacity-40" onClick={() => void remove(account)}>Xóa tài khoản</button>
                </div>}
              </div></div></td>
            </tr>
          })}
        </tbody>
      </table></div>
      {!loading && items.length === 0 && <div className="py-14 text-center"><div className="mx-auto grid size-12 place-items-center rounded-2xl bg-slate-100 text-2xl text-slate-400">⌕</div><p className="mt-3 font-semibold text-slate-700">Không tìm thấy tài khoản</p><p className="mt-1 text-sm text-slate-500">Hãy thử thay đổi từ khóa hoặc vai trò.</p></div>}
      {loading && <div role="status" className="border-t border-slate-100 px-5 py-3 text-sm text-slate-500">Đang cập nhật danh sách...</div>}
      <footer className="flex flex-wrap items-center justify-between gap-3 border-t border-slate-100 bg-slate-50/70 px-5 py-3.5 text-sm"><span className="text-slate-500">Hiển thị <strong className="text-slate-800">{pageStart}–{pageEnd}</strong> / {total} tài khoản</span><div className="flex items-center gap-2"><button type="button" className={secondaryButton + ' !px-3 !py-1.5'} disabled={page <= 1 || loading} onClick={() => setPage(p => Math.max(1, p - 1))}>Trước</button><span className="min-w-20 text-center text-xs font-semibold text-slate-600">{page} / {pageCount}</span><button type="button" className={secondaryButton + ' !px-3 !py-1.5'} disabled={page >= pageCount || loading} onClick={() => setPage(p => p + 1)}>Sau</button></div></footer>
    </section>

    {resetTarget && <div className="fixed inset-0 z-50 flex items-center justify-center bg-slate-950/50 p-4" role="presentation" onMouseDown={e => { if (e.target === e.currentTarget && !busy) setResetTarget(null) }}><form role="dialog" aria-modal="true" aria-labelledby={titleId} onSubmit={e => void reset(e)} className="w-full max-w-md space-y-5 rounded-2xl bg-white p-6 shadow-2xl"><div><h2 id={titleId} className="text-xl font-bold text-slate-900">Đặt lại mật khẩu</h2><p className="mt-1 text-sm text-slate-500">{resetTarget.hoTen} · {resetTarget.maSo}</p></div>{error && <p role="alert" className="rounded-lg bg-red-50 p-3 text-sm text-red-700">{error}</p>}<p className="rounded-xl bg-amber-50 p-3 text-sm text-amber-800">Phiên đăng nhập hiện tại của tài khoản sẽ bị thu hồi sau khi đổi mật khẩu.</p><label className="block text-sm font-semibold text-slate-700">Mật khẩu mới (8–128 ký tự)<div className="relative"><input type={showPassword ? 'text' : 'password'} autoComplete="new-password" required minLength={8} maxLength={128} className={inputClass + ' pr-20'} value={resetValue} onChange={e => setResetValue(e.target.value)} /><button type="button" className="absolute right-3 top-1/2 -translate-y-1/2 text-xs font-semibold text-blue-700" onClick={() => setShowPassword(v => !v)}>{showPassword ? 'Ẩn' : 'Hiện'}</button></div></label><div className="flex justify-end gap-2"><button type="button" className={secondaryButton} disabled={busy} onClick={() => setResetTarget(null)}>Hủy</button><button type="submit" className={primaryButton} disabled={busy}>{busy ? 'Đang lưu...' : 'Xác nhận đặt lại'}</button></div></form></div>}

    {editing !== undefined && <div className="fixed inset-0 z-50 flex items-center justify-center bg-slate-950/50 p-4" role="presentation" onMouseDown={e => { if (e.target === e.currentTarget && !busy) setEditing(undefined) }}><form role="dialog" aria-modal="true" aria-label={editing ? 'Sửa tài khoản' : 'Tạo tài khoản'} onSubmit={e => void save(e)} className="max-h-[92vh] w-full max-w-2xl overflow-y-auto rounded-2xl bg-white shadow-2xl"><div className="border-b border-slate-100 px-6 py-5"><p className="text-xs font-semibold uppercase tracking-wider text-blue-700">Quản trị người dùng</p><h2 className="mt-1 text-xl font-bold text-slate-900">{editing ? 'Cập nhật tài khoản' : 'Thêm tài khoản mới'}</h2><p className="mt-1 text-sm text-slate-500">{editing ? `Chỉnh sửa hồ sơ của ${editing.maSo}.` : 'Nhập thông tin tài khoản và vai trò truy cập.'}</p></div>{error && <p role="alert" className="mx-6 mt-4 rounded-lg bg-red-50 p-3 text-sm text-red-700">{error}</p>}<div className="grid grid-cols-1 gap-x-4 gap-y-4 px-6 py-5 sm:grid-cols-2"><label className="text-sm font-semibold text-slate-700">Mã số <span className="text-red-600">*</span><input required maxLength={30} disabled={!!editing} className={inputClass} value={form.maSo ?? ''} onChange={e => setForm(f => ({ ...f, maSo: e.target.value }))} /></label><label className="text-sm font-semibold text-slate-700">Họ và tên <span className="text-red-600">*</span><input required maxLength={150} className={inputClass} value={form.hoTen} onChange={e => setForm(f => ({ ...f, hoTen: e.target.value }))} /></label><label className="text-sm font-semibold text-slate-700">Email <span className="text-red-600">*</span><input required type="email" maxLength={254} className={inputClass} value={form.email} onChange={e => setForm(f => ({ ...f, email: e.target.value }))} /></label><label className="text-sm font-semibold text-slate-700">Khoa / Đơn vị<input maxLength={150} className={inputClass} value={form.khoa ?? ''} onChange={e => setForm(f => ({ ...f, khoa: e.target.value }))} /></label><label className="text-sm font-semibold text-slate-700">Vai trò hệ thống <span className="text-red-600">*</span><select className={inputClass} value={form.vaiTroHeThong} onChange={e => setForm(f => ({ ...f, vaiTroHeThong: Number(e.target.value) }))}>{roles.map(r => <option value={r.code} key={r.code}>{r.display}</option>)}</select></label>{!editing && <label className="text-sm font-semibold text-slate-700">Mật khẩu ban đầu <span className="text-red-600">*</span><input required minLength={8} maxLength={128} autoComplete="new-password" type="password" className={inputClass} value={form.password ?? ''} onChange={e => setForm(f => ({ ...f, password: e.target.value }))} /></label>}{editing && <label className="flex items-center gap-2 self-end rounded-xl border border-slate-200 px-3 py-3 text-sm font-semibold text-slate-700"><input type="checkbox" checked={form.daKhoa ?? false} onChange={e => setForm(f => ({ ...f, daKhoa: e.target.checked }))} /> Khóa tài khoản</label>}</div><div className="border-t border-slate-100 bg-slate-50 px-6 py-4"><p className="mb-4 text-xs text-slate-500">Đổi vai trò hoặc khóa tài khoản sẽ thu hồi phiên đăng nhập. Vai trò GVHD/GVPB và Hội đồng được phân công theo nghiệp vụ riêng.</p><div className="flex justify-end gap-2"><button type="button" disabled={busy} className={secondaryButton} onClick={() => setEditing(undefined)}>Hủy</button><button disabled={busy} type="submit" className={primaryButton}>{busy ? 'Đang lưu...' : editing ? 'Lưu thay đổi' : 'Tạo tài khoản'}</button></div></div></form></div>}
  </div>
}
