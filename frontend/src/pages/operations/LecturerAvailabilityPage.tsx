import { useCallback, useEffect, useState } from 'react'
import { researchOperationsService, type DefenseSchedule, type LecturerAvailability,
  type ScheduleRequest } from '../../services/researchOperationsService'
import { getErrorMessage } from '../../utils/getErrorMessage'
import { defenseRequestStatusLabel, defenseScheduleStatusLabel } from '../../utils/defenseStatusLabels'
import { toast } from '../../utils/toast'
import { Empty, Metric, PageTitle, RoundFilter, badge, card, dateTime, field, localInputValue,
  primary, secondary, toIso, useRounds } from './OperationsUI'

export default function LecturerAvailabilityPage() {
  const [schedules, setSchedules] = useState<DefenseSchedule[]>([])
  const [requests, setRequests] = useState<ScheduleRequest[]>([])
  const [availability, setAvailability] = useState<LecturerAvailability[]>([])
  const [selection, setSelection] = useState(0)
  const [room, setRoom] = useState('')
  const [start, setStart] = useState('')
  const [end, setEnd] = useState('')
  const [reason, setReason] = useState('')
  const [busy, setBusy] = useState(false)
  const [loading, setLoading] = useState(true)
  const [error, setError] = useState('')
  const [availabilityStart, setAvailabilityStart] = useState('')
  const [availabilityEnd, setAvailabilityEnd] = useState('')
  const [availabilityNote, setAvailabilityNote] = useState('')
  const { rounds, roundId, setRoundId, roundError } = useRounds()
  const load = useCallback(async () => {
    if (!roundId) return
    setLoading(true)
    try { const [s, r, a] = await Promise.all([researchOperationsService.lecturerSchedules(),
      researchOperationsService.lecturerRequests(), researchOperationsService.lecturerAvailability(roundId)]);
      setSchedules(s); setRequests(r); setAvailability(a); setError('') }
    catch (e) { setError(getErrorMessage(e)) }
    finally { setLoading(false) }
  }, [roundId])
  useEffect(() => {
    const timer = window.setTimeout(() => { void load() }, 0)
    return () => window.clearTimeout(timer)
  }, [load])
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
      const selectedSchedule = schedules.find(item => item.maLich === selection)
      const roomUnchanged = selectedSchedule?.phongBaoVe.trim() === room.trim()
      await researchOperationsService.requestScheduleChange({ maLich: selection, lyDo: reason.trim(),
        maPhong: roomUnchanged ? selectedSchedule?.maPhong ?? null : null, phongBaoVe: room.trim(),
        thoiGianBatDau: toIso(start), thoiGianKetThuc: toIso(end) })
      toast.success('Đã gửi yêu cầu đổi lịch đến Khoa.'); setSelection(0); setReason(''); await load()
    } catch (e) { toast.error(getErrorMessage(e)) }
    finally { setBusy(false) }
  }
  const addAvailability = async () => {
    if (!roundId || !availabilityStart || !availabilityEnd || new Date(availabilityEnd) <= new Date(availabilityStart)) {
      toast.warning('Nhập khung giờ rảnh hợp lệ.'); return
    }
    setBusy(true)
    try {
      await researchOperationsService.createAvailability({ maDot: roundId, batDau: toIso(availabilityStart),
        ketThuc: toIso(availabilityEnd), ghiChu: availabilityNote.trim() || null })
      toast.success('Đã lưu khung giờ rảnh.')
      setAvailabilityStart(''); setAvailabilityEnd(''); setAvailabilityNote(''); await load()
    } catch (addError) { toast.error(getErrorMessage(addError)) }
    finally { setBusy(false) }
  }
  const removeAvailability = async (item: LecturerAvailability) => {
    if (!await toast.confirm('Xóa khung giờ rảnh này?', { confirmLabel: 'Xóa' })) return
    setBusy(true)
    try {
      await researchOperationsService.deleteAvailability(item.maLichRanh)
      toast.success('Đã xóa khung giờ rảnh.'); await load()
    } catch (removeError) { toast.error(getErrorMessage(removeError)) }
    finally { setBusy(false) }
  }
  const official = schedules.filter(s => s.trangThaiLich === 'ChinhThuc')
  return <div className="space-y-5"><PageTitle title="Lịch rảnh & yêu cầu đổi lịch"
    description="GV15 · Xem lịch bảo vệ liên quan và gửi đề nghị điều chỉnh cho Khoa."
    busy={loading} onRefresh={() => void load()}/>
    <RoundFilter rounds={rounds} roundId={roundId} setRoundId={setRoundId}/>
    {(error || roundError) && <p role="alert" className="rounded-xl bg-rose-50 p-3 text-sm text-rose-700">{error || roundError}</p>}
    <div className="grid gap-3 sm:grid-cols-4"><Metric label="Khung giờ rảnh" value={availability.length}/><Metric label="Lịch liên quan" value={schedules.length}/>
      <Metric label="Lịch chính thức" value={official.length}/>
      <Metric label="Yêu cầu đang chờ" value={requests.filter(r => r.trangThai === 'ChoDuyet').length}/></div>
    <section className={card}><h2 className="text-lg font-bold">Khai báo lịch rảnh</h2>
      <div className="mt-4 grid gap-4 sm:grid-cols-2">
        <label className="text-sm font-medium">Bắt đầu<input className={`${field} mt-1`} type="datetime-local"
          value={availabilityStart} onChange={event => setAvailabilityStart(event.target.value)}/></label>
        <label className="text-sm font-medium">Kết thúc<input className={`${field} mt-1`} type="datetime-local"
          value={availabilityEnd} onChange={event => setAvailabilityEnd(event.target.value)}/></label>
        <label className="sm:col-span-2 text-sm font-medium">Ghi chú<input className={`${field} mt-1`} maxLength={250}
          value={availabilityNote} onChange={event => setAvailabilityNote(event.target.value)}
          placeholder="Ví dụ: có thể tham gia trực tiếp hoặc trực tuyến"/></label>
      </div>
      <button className={`${primary} mt-4`} disabled={busy || !roundId} onClick={() => void addAvailability()}>Thêm khung giờ rảnh</button>
      <div className="mt-5 space-y-2">{availability.map(item => <div key={item.maLichRanh}
        className="flex flex-wrap items-center justify-between gap-3 rounded-xl border border-slate-200 p-3">
        <div><p className="text-sm font-semibold">{dateTime(item.batDau)} — {dateTime(item.ketThuc)}</p>
          {item.ghiChu && <p className="mt-1 text-sm text-slate-500">{item.ghiChu}</p>}</div>
        <button className={secondary} disabled={busy} onClick={() => void removeAvailability(item)}>Xóa</button>
      </div>)}{!loading && !availability.length && <Empty text="Chưa khai báo khung giờ rảnh cho đợt này."/>}</div>
    </section>
    <section className={card}><h2 className="mb-3 text-lg font-bold">Lịch bảo vệ có liên quan đến tôi</h2>
      <div className="grid gap-3 md:grid-cols-2">{schedules.map(s => <article key={s.maLich} className="rounded-xl border border-slate-200 bg-slate-50 p-4">
        <div className="flex items-center justify-between gap-2"><p className="font-semibold">{s.tenDeTai}</p><span className={badge}>{defenseScheduleStatusLabel(s.trangThaiLich)}</span></div>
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
        <div className="flex justify-between gap-2"><p className="font-semibold">Yêu cầu #{r.maYeuCau} · lịch #{r.maLichBaoVe}</p><span className={badge}>{defenseRequestStatusLabel(r.trangThai)}</span></div>
        <p className="mt-1 text-sm text-slate-500">{dateTime(r.ngayGui)}</p><p className="mt-2 text-sm">{r.lyDo}</p>
        {r.noiDungDeXuat && <p className="mt-2 text-sm text-slate-600">Đề xuất đã gửi: {r.noiDungDeXuat}</p>}
        {r.ghiChuDuyet && <p className="mt-2 text-sm text-slate-600">Khoa phản hồi: {r.ghiChuDuyet}</p>}
      </div>)}{!loading && requests.length === 0 && <Empty text="Chưa gửi yêu cầu đổi lịch nào."/>}</div>
    </section>
  </div>
}
