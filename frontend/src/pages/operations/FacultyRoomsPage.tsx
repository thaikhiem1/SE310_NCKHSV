import { useEffect, useState } from 'react'
import { researchOperationsService, type DefenseRoom, type RoomSlot } from '../../services/researchOperationsService'
import { getErrorMessage } from '../../utils/getErrorMessage'
import { toast } from '../../utils/toast'
import { Empty, Metric, PageTitle, RoundFilter, badge, card, dateTime, field,
  primary, secondary, td, th, toIso, useRounds } from './OperationsUI'

export default function FacultyRoomsPage() {
  const { rounds, roundId, setRoundId, roundError } = useRounds()
  const [rooms, setRooms] = useState<DefenseRoom[]>([])
  const [roomOptions, setRoomOptions] = useState<DefenseRoom[]>([])
  const [slots, setSlots] = useState<RoomSlot[]>([])
  const [roomTotal, setRoomTotal] = useState(0)
  const [slotTotal, setSlotTotal] = useState(0)
  const [roomPageNumber, setRoomPageNumber] = useState(1)
  const [slotPageNumber, setSlotPageNumber] = useState(1)
  const [name, setName] = useState('')
  const [capacity, setCapacity] = useState('')
  const [note, setNote] = useState('')
  const [active, setActive] = useState(true)
  const [editing, setEditing] = useState<number | null>(null)
  const [roomId, setRoomId] = useState(0)
  const [start, setStart] = useState('')
  const [end, setEnd] = useState('')
  const [loading, setLoading] = useState(false)
  const [saving, setSaving] = useState(false)
  const [error, setError] = useState('')
  const [refresh, setRefresh] = useState(0)

  useEffect(() => {
    let current = true
    const load = async () => {
      if (!roundId) return
      setLoading(true)
      try {
        const [roomList, roomPage, slotPage] = await Promise.all([
          researchOperationsService.rooms(),
          researchOperationsService.roomPage(roomPageNumber),
          researchOperationsService.roomSlotPage(roundId, slotPageNumber),
        ])
        if (current) {
          setRoomOptions(roomList)
          setRooms(roomPage.items); setRoomTotal(roomPage.total); setRoomPageNumber(roomPage.page)
          setSlots(slotPage.items); setSlotTotal(slotPage.total); setSlotPageNumber(slotPage.page)
          setError('')
        }
      } catch (loadError) { if (current) setError(getErrorMessage(loadError)) }
      finally { if (current) setLoading(false) }
    }
    void load()
    return () => { current = false }
  }, [roundId, refresh, roomPageNumber, slotPageNumber])

  const resetRoomForm = () => {
    setEditing(null); setName(''); setCapacity(''); setNote(''); setActive(true)
  }
  const editRoom = (room: DefenseRoom) => {
    setEditing(room.maPhong); setName(room.tenPhong); setCapacity(room.sucChua?.toString() || '')
    setNote(room.ghiChu || ''); setActive(room.hoatDong)
  }
  const saveRoom = async () => {
    const parsedCapacity = capacity.trim() ? Number(capacity) : null
    if (name.trim().length < 1 || name.trim().length > 100 ||
        (parsedCapacity !== null && (!Number.isInteger(parsedCapacity) || parsedCapacity <= 0))) {
      toast.warning('Nhập tên phòng và sức chứa nguyên dương (hoặc để trống).'); return
    }
    setSaving(true)
    try {
      const payload = { tenPhong: name.trim(), sucChua: parsedCapacity, ghiChu: note.trim() || null }
      if (editing === null) await researchOperationsService.createRoom(payload)
      else await researchOperationsService.updateRoom(editing, { ...payload, hoatDong: active })
      toast.success(editing === null ? 'Đã thêm phòng bảo vệ.' : 'Đã cập nhật phòng.')
      if (editing === null) setRoomPageNumber(1)
      resetRoomForm(); setRefresh(value => value + 1)
    } catch (saveError) { toast.error(getErrorMessage(saveError)) }
    finally { setSaving(false) }
  }
  const saveSlot = async () => {
    if (!roundId || !roomId || !start || !end || new Date(end) <= new Date(start)) {
      toast.warning('Chọn phòng và khung giờ hợp lệ.'); return
    }
    setSaving(true)
    try {
      await researchOperationsService.createRoomSlot({ maDot: roundId, maPhong: roomId,
        batDau: toIso(start), ketThuc: toIso(end) })
      toast.success('Đã thêm khung giờ phòng.'); setStart(''); setEnd('')
      setSlotPageNumber(1); setRefresh(value => value + 1)
    } catch (saveError) { toast.error(getErrorMessage(saveError)) }
    finally { setSaving(false) }
  }
  const removeSlot = async (slot: RoomSlot) => {
    if (!await toast.confirm(`Xóa khung giờ phòng ${slot.tenPhong}?`, { confirmLabel: 'Xóa khung' })) return
    setSaving(true)
    try {
      await researchOperationsService.deleteRoomSlot(slot.maKhung)
      toast.success('Đã xóa khung giờ.'); setRefresh(value => value + 1)
    } catch (removeError) { toast.error(getErrorMessage(removeError)) }
    finally { setSaving(false) }
  }

  return <div className="space-y-5">
    <PageTitle title="Phòng & khung giờ bảo vệ" description="K10A · Quản lý danh mục phòng dùng chung và thời gian sử dụng theo đợt."
      onRefresh={() => setRefresh(value => value + 1)} busy={loading}/>
    <RoundFilter rounds={rounds} roundId={roundId} setRoundId={value => {
      setRoundId(value); setSlotPageNumber(1)
    }}/>
    {(error || roundError) && <p role="alert" className="rounded-xl bg-rose-50 p-4 text-sm text-rose-800">{error || roundError}</p>}
    <div className="grid gap-3 sm:grid-cols-3"><Metric label="Phòng đang dùng" value={roomOptions.filter(room => room.hoatDong).length}/>
      <Metric label="Phòng đã ngừng dùng" value={roomOptions.filter(room => !room.hoatDong).length}/>
      <Metric label="Khung giờ của đợt" value={slotTotal}/></div>
    <div className="grid gap-5 xl:grid-cols-2">
      <section className={card}><h2 className="text-lg font-bold">{editing === null ? 'Thêm phòng' : `Sửa phòng #${editing}`}</h2>
        <div className="mt-4 grid gap-4 sm:grid-cols-2">
          <label className="text-sm font-medium">Tên phòng<input className={`${field} mt-1`} value={name}
            maxLength={100} onChange={event => setName(event.target.value)} placeholder="A101"/></label>
          <label className="text-sm font-medium">Sức chứa<input className={`${field} mt-1`} type="number" min="1"
            value={capacity} onChange={event => setCapacity(event.target.value)} placeholder="Để trống nếu không giới hạn"/></label>
          <label className="sm:col-span-2 text-sm font-medium">Ghi chú<input className={`${field} mt-1`} value={note}
            maxLength={500} onChange={event => setNote(event.target.value)}/></label>
        </div>
        <label className="mt-4 flex items-center gap-2 text-sm font-medium"><input type="checkbox" checked={active}
          disabled={editing === null} onChange={event => setActive(event.target.checked)}/> Phòng đang hoạt động
          {editing === null ? ' (phòng mới mặc định hoạt động)' : ''}</label>
        <div className="mt-4 flex gap-2"><button className={primary} disabled={saving} onClick={() => void saveRoom()}>
          {editing === null ? 'Thêm phòng' : 'Lưu phòng'}</button>
          {editing !== null && <button className={secondary} onClick={resetRoomForm}>Hủy sửa</button>}</div>
      </section>
      <section className={card}><h2 className="text-lg font-bold">Thêm khung giờ cho đợt</h2>
        <div className="mt-4 grid gap-4 sm:grid-cols-2">
          <label className="sm:col-span-2 text-sm font-medium">Phòng<select className={`${field} mt-1`} value={roomId}
            onChange={event => setRoomId(Number(event.target.value))}><option value={0}>Chọn phòng</option>
            {roomOptions.filter(room => room.hoatDong).map(room => <option key={room.maPhong} value={room.maPhong}>{room.tenPhong}</option>)}</select></label>
          <label className="text-sm font-medium">Bắt đầu<input className={`${field} mt-1`} type="datetime-local" value={start}
            onChange={event => setStart(event.target.value)}/></label>
          <label className="text-sm font-medium">Kết thúc<input className={`${field} mt-1`} type="datetime-local" value={end}
            onChange={event => setEnd(event.target.value)}/></label>
        </div>
        <button className={`${primary} mt-4`} disabled={saving || !roundId || !roomOptions.some(room => room.hoatDong)}
          onClick={() => void saveSlot()}>Thêm khung giờ</button>
      </section>
    </div>
    <section className={card}>
      <div className="mb-3 flex flex-wrap items-center justify-between gap-3"><h2 className="text-lg font-semibold">Danh mục phòng</h2>
        <div className="flex items-center gap-2 text-sm text-slate-600"><span>{roomTotal} phòng · Trang {roomPageNumber}/{Math.max(1, Math.ceil(roomTotal / 10))}</span>
          <button className={secondary} disabled={loading || roomPageNumber <= 1}
            onClick={() => setRoomPageNumber(page => page - 1)}>Trước</button>
          <button className={secondary} disabled={loading || roomPageNumber >= Math.max(1, Math.ceil(roomTotal / 10))}
            onClick={() => setRoomPageNumber(page => page + 1)}>Sau</button></div>
      </div>
      <div className="max-h-[17rem] overflow-auto">
      <table className="w-full min-w-[720px]"><thead><tr className="border-b"><th className={th}>Phòng</th>
        <th className={th}>Sức chứa</th><th className={th}>Trạng thái</th><th className={th}>Ghi chú</th><th className={th}/></tr></thead>
        <tbody className="divide-y divide-slate-100">{rooms.map(room => <tr key={room.maPhong}>
          <td className={td}>{room.tenPhong}</td><td className={td}>{room.sucChua ?? '—'}</td>
          <td className={td}><span className={badge}>{room.hoatDong ? 'Đang dùng' : 'Ngừng dùng'}</span></td>
          <td className={td}>{room.ghiChu || '—'}</td><td className={`${td} text-right`}>
            <button className={secondary} onClick={() => editRoom(room)}>Sửa</button></td>
        </tr>)}</tbody></table>{!loading && !rooms.length && <Empty text="Chưa có phòng bảo vệ."/>}
      </div>
    </section>
    <section className={card}>
      <div className="mb-3 flex flex-wrap items-center justify-between gap-3"><h2 className="text-lg font-semibold">Khung giờ phòng của đợt</h2>
        <div className="flex items-center gap-2 text-sm text-slate-600"><span>{slotTotal} khung giờ · Trang {slotPageNumber}/{Math.max(1, Math.ceil(slotTotal / 20))}</span>
          <button className={secondary} disabled={loading || slotPageNumber <= 1}
            onClick={() => setSlotPageNumber(page => page - 1)}>Trước</button>
          <button className={secondary} disabled={loading || slotPageNumber >= Math.max(1, Math.ceil(slotTotal / 20))}
            onClick={() => setSlotPageNumber(page => page + 1)}>Sau</button></div>
      </div>
      <div className="max-h-[17rem] overflow-auto">
      <table className="w-full min-w-[720px]"><thead><tr className="border-b"><th className={th}>Phòng</th>
        <th className={th}>Bắt đầu</th><th className={th}>Kết thúc</th><th className={th}/></tr></thead>
        <tbody className="divide-y divide-slate-100">{slots.map(slot => <tr key={slot.maKhung}>
          <td className={td}>{slot.tenPhong}</td><td className={td}>{dateTime(slot.batDau)}</td>
          <td className={td}>{dateTime(slot.ketThuc)}</td><td className={`${td} text-right`}>
            <button className={secondary} disabled={saving} onClick={() => void removeSlot(slot)}>Xóa</button></td>
        </tr>)}</tbody></table>{!loading && !slots.length && <Empty text="Đợt chưa có khung giờ phòng."/>}
      </div>
    </section>
  </div>
}
