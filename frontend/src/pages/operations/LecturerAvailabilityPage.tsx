import { useCallback, useEffect, useState } from 'react'
import { researchOperationsService, type DefenseSchedule, type ScheduleRequest } from '../../services/researchOperationsService'
import { getErrorMessage } from '../../utils/getErrorMessage'
import { toast } from '../../utils/toast'
import { Callout, Empty, Metric, PageTitle, badge, card, dateTime, field, localInputValue,
  primary, secondary, toIso } from './OperationsUI'

export default function LecturerAvailabilityPage() {
  const [schedules, setSchedules] = useState<DefenseSchedule[]>([])
  const [requests, setRequests] = useState<ScheduleRequest[]>([])
  const [selection, setSelection] = useState(0)
  const [room, setRoom] = useState('')
  const [start, setStart] = useState('')
  const [end, setEnd] = useState('')
  const [reason, setReason] = useState('')
  const [busy, setBusy] = useState(false)
  const [loading, setLoading] = useState(true)
  const [error, setError] = useState('')
  const load = useCallback(async () => {
    setLoading(true)
    try { const [s, r] = await Promise.all([researchOperationsService.lecturerSchedules(), researchOperationsService.lecturerRequests()]);
      setSchedules(s); setRequests(r); setError('') }
    catch (e) { setError(getErrorMessage(e)) }
    finally { setLoading(false) }
  }, [])
  useEffect(() => { void load() }, [load])
  const select = (id: number) => {
    setSelection(id)
    const s = schedules.find(x => x.maLich === id)
    setRoom(s?.phongBaoVe || ''); setStart(localInputValue(s?.thoiGianBatDau)); setEnd(localInputValue(s?.thoiGianKetThuc))
  }
  const submit = async () => {
    if (!selection || !start || !end || !room.trim() || reason.trim().length < 10) {
      toast.warning('Chọn lịch, phòng, khung giờ và lý do tối thiểu 10 ký tự.'); return
    }
    if (new Date(end) <= new Date(start)) { toast.warning('Thời gian kết thúc phải sau thời gian bắt đầu.'); return }
    if (!await toast.confirm('Gửi đề nghị đổi lịch để Khoa xem xét?', { confirmLabel: 'Gửi yêu cầu' })) return
    setBusy(true)
    try {
      await researchOperationsService.requestScheduleChange({ maLich: selection, lyDo: reason.trim(),
        phongBaoVe: room.trim(), thoiGianBatDau: toIso(start), thoiGianKetThuc: toIso(end) })
      toast.success('Đã gửi yêu cầu đổi lịch đến Khoa.'); setSelection(0); setReason(''); await load()
    } catch (e) { toast.error(getErrorMessage(e)) }
    finally { setBusy(false) }
  }
  const official = schedules.filter(s => s.trangThaiLich === 'ChinhThuc')
  return <div className="space-y-5"><PageTitle title="Lịch rảnh & yêu cầu đổi lịch"
    description="GV15 · Xem lịch bảo vệ liên quan và gửi đề nghị điều chỉnh cho Khoa."
    busy={loading} onRefresh={() => void load()}/>
    {error && <p role="alert" className="rounded-xl bg-rose-50 p-3 text-sm text-rose-700">{error}</p>}
    <div className="grid gap-3 sm:grid-cols-3"><Metric label="Lịch liên quan" value={schedules.length}/>
      <Metric label="Lịch chính thức" value={official.length}/>
      <Metric label="Yêu cầu đang chờ" value={requests.filter(r => r.trangThai === 'ChoDuyet').length}/></div>
    <Callout><strong>Lịch rảnh cá nhân chưa được lưu trên máy chủ:</strong> đặc tả sử dụng Lecturer Availability Adapter nhưng source chưa có provider/bảng dữ liệu của tính năng này. Đây là màn hình theo dõi lịch bảo vệ và yêu cầu đổi lịch có dữ liệu thật, không phải lịch rảnh đã khai báo.
    </Callout>
    <section className={card}><h2 className="mb-3 text-lg font-bold">Lịch bảo vệ có liên quan đến tôi</h2>
      <div className="grid gap-3 md:grid-cols-2">{schedules.map(s => <article key={s.maLich} className="rounded-xl border border-slate-200 bg-slate-50 p-4">
        <div className="flex items-center justify-between gap-2"><p className="font-semibold">{s.tenDeTai}</p><span className={badge}>{s.trangThaiLich === 'DuKien' ? 'Dự kiến' : s.trangThaiLich === 'ChinhThuc' ? 'Chính thức' : s.trangThaiLich}</span></div>
        <p className="mt-2 text-sm text-slate-600">{s.tenHoiDong} · Phòng {s.phongBaoVe}</p>
        <p className="mt-1 text-sm text-slate-600">{dateTime(s.thoiGianBatDau)} — {dateTime(s.thoiGianKetThuc)}</p>
        {s.trangThaiLich === 'ChinhThuc' && <button className={`${secondary} mt-3`} onClick={() => select(s.maLich)}>Đề nghị đổi lịch</button>}
      </article>)}{!loading && schedules.length === 0 && <Empty text="Chưa có lịch bảo vệ nào liên quan đến tài khoản này."/>}</div>
    </section>
    {selection > 0 && <section className={card}><h2 className="text-lg font-semibold">Đề nghị đổi lịch #{selection}</h2>
      <div className="mt-4 grid gap-4 sm:grid-cols-2"><label className="text-sm font-medium">Phòng đề xuất<input className={`${field} mt-1`} value={room} onChange={e => setRoom(e.target.value)}/></label>
        <div/><label className="text-sm font-medium">Bắt đầu<input type="datetime-local" className={`${field} mt-1`} value={start} onChange={e => setStart(e.target.value)}/></label>
        <label className="text-sm font-medium">Kết thúc<input type="datetime-local" className={`${field} mt-1`} value={end} onChange={e => setEnd(e.target.value)}/></label></div>
      <label className="mt-4 block text-sm font-medium">Lý do đổi lịch<textarea className={`${field} mt-1`} rows={3} value={reason} maxLength={2000} onChange={e => setReason(e.target.value)} placeholder="Trình bày lý do cần đổi lịch"/></label>
      <div className="mt-3 flex gap-2"><button className={primary} disabled={busy} onClick={() => void submit()}>Gửi cho Khoa</button>
        <button className={secondary} onClick={() => setSelection(0)}>Đóng</button></div>
    </section>}
    <section className={card}><h2 className="mb-3 text-lg font-semibold">Lịch sử yêu cầu đổi lịch</h2>
      <div className="space-y-3">{requests.map(r => <div key={r.maYeuCau} className="rounded-xl border border-slate-200 p-4">
        <div className="flex justify-between gap-2"><p className="font-semibold">Yêu cầu #{r.maYeuCau} · lịch #{r.maLichBaoVe}</p><span className={badge}>{r.trangThai}</span></div>
        <p className="mt-1 text-sm text-slate-500">{dateTime(r.ngayGui)}</p><p className="mt-2 text-sm">{r.lyDo}</p>
        {r.ghiChuDuyet && <p className="mt-2 text-sm text-slate-600">Khoa phản hồi: {r.ghiChuDuyet}</p>}
      </div>)}{!loading && requests.length === 0 && <Empty text="Chưa gửi yêu cầu đổi lịch nào."/>}</div>
    </section>
  </div>
}
