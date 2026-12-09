import { toast } from '../../utils/toast'
import { useCallback, useEffect, useState, type FormEvent } from 'react'
import { Link } from 'react-router-dom'
import { registrationService } from '../../services/registrationService'
import type { Registration } from '../../types/registrations'
import { errorMessage, localInputValue, toIso } from './uiHelpers'

const INITIAL = { tenDot: '', ngayBatDau: '', ngayKetThuc: '' }

const statusStyles: Record<Registration['trangThai'], string> = {
  Nhap: 'bg-amber-50 text-amber-800 ring-amber-200',
  DaKichHoat: 'bg-emerald-50 text-emerald-800 ring-emerald-200',
  KetThuc: 'bg-slate-100 text-slate-700 ring-slate-200',
}
const statusLabels: Record<Registration['trangThai'], string> = {
  Nhap: 'Đang cấu hình', DaKichHoat: 'Đã kích hoạt', KetThuc: 'Đã kết thúc',
}

export default function RegistrationListPage() {
  const [items, setItems] = useState<Registration[]>([])
  const [page, setPage] = useState(1)
  const [total, setTotal] = useState(0)
  const [loading, setLoading] = useState(false)
  const [error, setError] = useState('')
  const [loadError, setLoadError] = useState('')
  const [message, setMessage] = useState('')
  const [form, setForm] = useState(INITIAL)
  const [editId, setEditId] = useState<number | null>(null)
  const [working, setWorking] = useState(false)
  const [formOpen, setFormOpen] = useState(false)

  const load = useCallback(async () => {
    setLoading(true)
    try {
      const data = await registrationService.list(page)
      setItems(data.items)
      setTotal(data.total)
      setLoadError('')
    } catch (e) {
      setItems([])
      setTotal(0)
      setLoadError(errorMessage(e))
    }
    finally { setLoading(false) }
  }, [page])
  useEffect(() => { void load() }, [load])

  const save = async (event: FormEvent) => {
    event.preventDefault()
    setError(''); setMessage(''); setWorking(true)
    try {
      const body = {
        tenDot: form.tenDot.trim(),
        ngayBatDau: toIso(form.ngayBatDau),
        ngayKetThuc: toIso(form.ngayKetThuc),
      }
      if (new Date(body.ngayBatDau) >= new Date(body.ngayKetThuc)) {
        throw new Error('Thời điểm kết thúc phải sau thời điểm bắt đầu.')
      }
      if (editId === null) await registrationService.create(body)
      else await registrationService.update(editId, body)
      setMessage(editId === null ? 'Đã tạo đợt thành công. Bạn có thể tiếp tục thiết lập cấu hình.' : 'Thông tin đợt đã được cập nhật.')
      setForm(INITIAL); setEditId(null); setFormOpen(false)
      if (page === 1) await load(); else setPage(1)
    } catch (e) { setError(errorMessage(e)) }
    finally { setWorking(false) }
  }

  const deleteItem = async (item: Registration) => {
    if (!await toast.confirm(`Bạn có chắc muốn xóa đợt “${item.tenDot}”?`, { danger: true, confirmLabel: 'Xóa đợt' })) return
    setError(''); setMessage('')
    try { await registrationService.delete(item.maDot); setMessage('Đã xóa đợt thành công.'); await load() }
    catch (e) { setError(errorMessage(e)) }
  }
  const closeItem = async (item: Registration) => {
    if (!await toast.confirm(`Xác nhận kết thúc đợt “${item.tenDot}”? Hệ thống sẽ kiểm tra điều kiện nghiệm thu và lưu trữ.`)) return
    setError(''); setMessage('')
    try { await registrationService.close(item.maDot); setMessage('Đợt đã kết thúc.'); await load() }
    catch (e) { setError(errorMessage(e)) }
  }

  return (
    <div className="space-y-1">
      <p className="mb-4 text-base text-pending">
        Quản lý danh sách và thời gian các đợt nghiên cứu
      </p>
      <section className="space-y-5 rounded-2xl border border-gray-200 bg-white p-4 shadow-sm sm:p-6 lg:p-8">
        <div className="flex flex-wrap items-center justify-between gap-3">
          <div>
            <h1 className="text-xl font-bold text-ink">
              Quản lý đợt nghiên cứu
            </h1>
            <p className="mt-1 text-sm text-pending">{total} đợt nghiên cứu</p>
          </div>
          <div className="flex items-center gap-2">
            <button type="button" disabled={loading} onClick={() => void load()}
              className="rounded-lg border border-gray-300 px-4 py-2 text-sm font-semibold text-ink transition hover:bg-page disabled:opacity-50">
              {loading ? 'Đang tải...' : 'Làm mới'}
            </button>
            <button type="button" onClick={() => { setEditId(null); setForm(INITIAL); setFormOpen(v => !v) }}
              className="rounded-lg bg-primary px-4 py-2 text-sm font-semibold text-white transition hover:bg-primary-dark">
              {formOpen ? 'Đóng' : '+ Tạo đợt'}
            </button>
          </div>
        </div>

      {formOpen && <section className="rounded-xl border border-gray-200 bg-page/50 p-4 sm:p-5">
        <div className="flex items-center justify-between gap-3">
          <div>
            <h2 className="text-lg font-semibold text-slate-900">{editId === null ? 'Tạo đợt nghiên cứu' : 'Cập nhật thông tin đợt'}</h2>
            <p className="mt-1 text-sm text-slate-500">Xác định tên và thời gian tổng thể của đợt trước khi thiết lập cấu hình.</p>
          </div>
          {editId !== null && <button type="button" className="text-sm font-medium text-slate-600 hover:text-blue-700" onClick={() => { setEditId(null); setForm(INITIAL); setFormOpen(false) }}>Hủy chỉnh sửa</button>}
        </div>
        <form onSubmit={save} className="mt-4 grid grid-cols-1 gap-4 lg:grid-cols-3">
          <label className="space-y-2 text-sm font-medium text-slate-700">Tên đợt <span className="text-red-600">*</span>
            <input required maxLength={150} className="w-full rounded-lg border border-slate-300 bg-white px-3 py-2.5 font-normal text-slate-900 focus:border-blue-600 focus:outline-none focus:ring-2 focus:ring-blue-100" placeholder="Nghiên cứu khoa học 2026–2027" value={form.tenDot}
              onChange={e => setForm({ ...form, tenDot: e.target.value })} /></label>
          <label className="space-y-2 text-sm font-medium text-slate-700">Ngày bắt đầu <span className="text-red-600">*</span>
            <input type="datetime-local" required className="w-full rounded-lg border border-slate-300 bg-white px-3 py-2.5 font-normal text-slate-900 focus:border-blue-600 focus:outline-none focus:ring-2 focus:ring-blue-100" value={form.ngayBatDau}
              onChange={e => setForm({ ...form, ngayBatDau: e.target.value })} /></label>
          <label className="space-y-2 text-sm font-medium text-slate-700">Ngày kết thúc <span className="text-red-600">*</span>
            <input type="datetime-local" required className="w-full rounded-lg border border-slate-300 bg-white px-3 py-2.5 font-normal text-slate-900 focus:border-blue-600 focus:outline-none focus:ring-2 focus:ring-blue-100" value={form.ngayKetThuc}
              onChange={e => setForm({ ...form, ngayKetThuc: e.target.value })} /></label>
          <div className="lg:col-span-3 flex justify-end"><button disabled={working} type="submit" className="rounded-lg bg-blue-800 px-5 py-2.5 text-sm font-semibold text-white transition hover:bg-blue-900 disabled:cursor-not-allowed disabled:opacity-50">
            {working ? 'Đang xử lý...' : editId === null ? 'Tạo đợt' : 'Lưu thay đổi'}</button></div>
        </form>
      </section>}

      {loadError && <div role="alert" className="flex flex-wrap items-center justify-between gap-3 rounded-lg border border-red-200 bg-red-50 p-4 text-sm text-red-800"><span>{loadError}</span><button type="button" disabled={loading} onClick={() => void load()} className="rounded-lg border border-red-300 bg-white px-4 py-2 font-semibold hover:bg-red-100 disabled:opacity-50">Thử tải lại</button></div>}
      {error && <p role="alert" className="rounded-lg border border-red-200 bg-red-50 p-4 text-sm text-red-800">{error}</p>}
      {message && <p role="status" className="rounded-lg border border-emerald-200 bg-emerald-50 p-4 text-sm text-emerald-800">{message}</p>}

      <div className="border-b border-gray-200 pb-3">
        <h2 className="text-base font-semibold text-ink">Danh sách đợt</h2>
      </div>
        <div className="overflow-x-auto"><table className="w-full min-w-[760px] text-left text-base">
          <thead className="bg-page text-sm font-semibold text-pending"><tr>
            <th className="px-3 py-3 font-semibold">Đợt nghiên cứu</th><th className="px-3 py-3 font-semibold">Thời gian</th>
            <th className="px-3 py-3 font-semibold">Trạng thái</th><th className="px-3 py-3 font-semibold">Người tạo</th>
            <th className="px-3 py-3 text-right font-semibold">Thao tác</th>
          </tr></thead>
          <tbody className="divide-y divide-slate-100">
            {items.map(item => <tr key={item.maDot} className="border-b border-gray-200 transition-colors hover:bg-primary-soft/50">
              <td className="px-3 py-4"><strong className="block font-semibold text-slate-900">{item.tenDot}</strong><span className="text-xs text-slate-500">Mã đợt: {item.maDot}</span></td>
              <td className="px-3 py-4 text-pending">{new Date(item.ngayBatDau).toLocaleDateString('vi-VN')} – {new Date(item.ngayKetThuc).toLocaleDateString('vi-VN')}</td>
              <td className="px-3 py-4"><span className={`inline-flex rounded-full px-3 py-1 text-xs font-semibold ring-1 ring-inset ${statusStyles[item.trangThai]}`}>
                {statusLabels[item.trangThai]}</span></td>
              <td className="px-3 py-4 text-pending">{item.nguoiTao}</td>
              <td className="px-3 py-4"><div className="flex flex-wrap justify-end gap-x-4 gap-y-2">
                <Link className="font-semibold text-blue-800 hover:text-blue-950 hover:underline" to={`/admin/round-config/${item.maDot}`}>{item.daKhoaCauHinh ? 'Xem cấu hình' : 'Cấu hình'}</Link>
                {item.trangThai === 'Nhap' && !item.daKhoaCauHinh && <>
                  <button type="button" className="text-slate-700 hover:underline" onClick={() => { setEditId(item.maDot); setForm({ tenDot: item.tenDot, ngayBatDau: localInputValue(item.ngayBatDau), ngayKetThuc: localInputValue(item.ngayKetThuc) }); setFormOpen(true) }}>Sửa</button>
                  <button type="button" className="text-red-700 hover:underline" onClick={() => void deleteItem(item)}>Xóa</button>
                </>}
                {item.trangThai === 'DaKichHoat' && <button type="button" className="text-slate-700 hover:underline" onClick={() => void closeItem(item)}>Kết thúc</button>}
              </div></td>
            </tr>)}
            {!loading && !loadError && items.length === 0 && <tr><td colSpan={5} className="px-3 py-12 text-center text-pending">Chưa có đợt nghiên cứu nào.</td></tr>}
            {loading && items.length === 0 && <tr><td colSpan={5} className="px-3 py-12 text-center text-pending">Đang tải danh sách đợt...</td></tr>}
          </tbody>
        </table></div>
        <div className="flex items-center justify-between border-t border-gray-200 pt-4 text-sm text-pending">
          <span>{loadError ? 'Không tải được dữ liệu' : `${total} kết quả`}</span>
          <div className="flex items-center gap-4">
            <button type="button" disabled={page <= 1 || loading} onClick={() => setPage(p => p - 1)} className="font-medium text-blue-800 disabled:opacity-40">Trước</button>
            <span>Trang {page} / {Math.max(1, Math.ceil(total / 20))}</span>
            <button type="button" disabled={page * 20 >= total || loading} onClick={() => setPage(p => p + 1)} className="font-medium text-blue-800 disabled:opacity-40">Sau</button>
          </div>
        </div>
      </section>
    </div>
  )
}
