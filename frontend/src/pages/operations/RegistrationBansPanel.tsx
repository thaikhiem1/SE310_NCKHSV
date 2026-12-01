import { useEffect, useRef, useState } from 'react'
import { completionService, type Ban } from '../../services/completionService'
import { getErrorMessage } from '../../utils/getErrorMessage'
import { Empty, badge, card, field, primary, secondary, td, th } from './OperationsUI'

const labels: Record<string, string> = { ChoHieuLuc: 'Chờ hiệu lực', DangHieuLuc: 'Đang hiệu lực', HetHieuLuc: 'Hết hiệu lực', MienTru: 'Miễn trừ' }
const canExempt = (ban: Ban) => ['ChoHieuLuc', 'DangHieuLuc'].includes(ban.trangThai)

function ExemptionDialog({ ban, onCancel, onSuccess }: { ban: Ban; onCancel: () => void; onSuccess: () => void }) {
  const dialog = useRef<HTMLDialogElement>(null)
  const [reason, setReason] = useState('')
  const [error, setError] = useState('')
  const [busy, setBusy] = useState(false)
  const pending = useRef(false)
  useEffect(() => {
    const element = dialog.current
    if (element && !element.open) element.showModal()
    return () => { if (element?.open) element.close() }
  }, [])
  const submit = async () => {
    if (!reason.trim() || pending.current) return
    pending.current = true
    setBusy(true)
    setError('')
    try {
      await completionService.exempt(ban.maCam, reason.trim())
      onSuccess()
    } catch (e) {
      setError(getErrorMessage(e))
    } finally {
      pending.current = false
      setBusy(false)
    }
  }
  return <dialog ref={dialog} aria-labelledby="exemption-title" className="m-auto max-h-[90vh] w-[calc(100%-2rem)] max-w-lg overflow-y-auto rounded-xl bg-white p-5 text-slate-900 shadow-xl backdrop:bg-slate-900/50" onCancel={e => { e.preventDefault(); if (!pending.current) onCancel() }}>
    <form className="space-y-4" onSubmit={e => { e.preventDefault(); void submit() }}>
      <h3 id="exemption-title" className="text-lg font-bold">Miễn trừ hạn chế đăng ký</h3>
      <div className="rounded-lg bg-slate-50 p-3 text-sm space-y-1">
        <p className="font-semibold">{ban.hoTen} · {ban.maSo}</p>
        <p>{ban.tenDeTai}</p><p>Lệnh #{ban.maCam} · {labels[ban.trangThai]} · {ban.soDotBiCam} đợt</p>
      </div>
      <p className="text-sm text-slate-600">Chỉ miễn trừ lệnh cấm này cho sinh viên đã chọn. Các thành viên khác và kết quả nghiệm thu không thay đổi. Hệ thống sẽ lưu lý do và gửi thông báo cho sinh viên.</p>
      <label className="block space-y-1 text-sm font-medium">Lý do miễn trừ <span className="text-rose-600">*</span>
        <textarea className={`${field} min-h-24`} placeholder="Nhập lý do và căn cứ miễn trừ" required maxLength={4000} disabled={busy} value={reason} onChange={e => setReason(e.target.value)}/>
      </label>
      {error && <p role="alert" className="text-sm text-rose-700">{error}</p>}
      <div className="flex flex-wrap justify-end gap-2">
        <button type="button" className={secondary} disabled={busy} onClick={onCancel}>Hủy</button>
        <button type="submit" className={primary} disabled={busy || !reason.trim()}>{busy ? 'Đang gửi…' : 'Xác nhận miễn trừ'}</button>
      </div>
    </form>
  </dialog>
}

export default function RegistrationBansPanel({ mode }: { mode: 'student' | 'faculty' | 'admin' }) {
  const [bans, setBans] = useState<Ban[]>([]), [error, setError] = useState(''), [selected, setSelected] = useState<Ban | null>(null), [search, setSearch] = useState('')
  const [revision, setRevision] = useState(0), [success, setSuccess] = useState('')
  const load = () => setRevision(v => v + 1)
  useEffect(() => {
    let active = true
    void completionService.bans().then(data => { if (active) { setBans(data); setError('') } })
      .catch(e => { if (active) setError(getErrorMessage(e)) })
    return () => { active = false }
  }, [revision])
  const rows = bans.filter(b => `${b.hoTen} ${b.maSo} ${b.tenDeTai} ${labels[b.trangThai]}`.toLowerCase().includes(search.toLowerCase()))
  return <section className={`${card} space-y-3`}>
    <div className="flex flex-wrap items-center justify-between gap-2"><h2 className="text-lg font-bold">Hạn chế đăng ký · UC-47</h2><button type="button" className={secondary} onClick={load}>Làm mới</button></div>
    {error && <p role="alert" className="text-sm text-rose-700">{error}</p>}
    {success && <p role="status" className="rounded-lg bg-emerald-50 p-3 text-sm text-emerald-800">{success}</p>}
    <input className={field} placeholder="Tìm sinh viên / đề tài / trạng thái" value={search} onChange={e => setSearch(e.target.value)}/>
    <div className="overflow-x-auto"><table className="w-full"><thead><tr><th className={th}>Sinh viên / đề tài</th><th className={th}>Đợt phát sinh / bắt đầu</th><th className={th}>Số đợt</th><th className={th}>Trạng thái</th>{mode === 'faculty' && <th className={th}>Thao tác</th>}</tr></thead><tbody>{rows.map(b => <tr key={b.maCam}>
      <td className={td}>{b.hoTen} · {b.maSo}<p>{b.tenDeTai}</p></td><td className={td}>{b.dotPhatSinh}<p>{b.dotBatDau ?? 'Chưa có đợt kế tiếp'}</p></td><td className={td}>{b.soDotBiCam}</td>
      <td className={td}><span className={badge}>{labels[b.trangThai] ?? b.trangThai}</span>{b.lyDoMienTru && <p>{b.lyDoMienTru}</p>}{b.ngayMienTru && <p className="text-xs text-slate-500">{new Date(b.ngayMienTru).toLocaleString('vi-VN')}</p>}</td>
      {mode === 'faculty' && <td className={td}>{canExempt(b) && <button type="button" className={secondary} onClick={() => { setSuccess(''); setSelected(b) }}>Miễn trừ</button>}</td>}
    </tr>)}</tbody></table>{!rows.length && <Empty text="Không có lệnh cấm đăng ký phù hợp."/>}</div>
    {mode === 'faculty' && selected && <ExemptionDialog key={selected.maCam} ban={selected} onCancel={() => setSelected(null)} onSuccess={() => {
      setSuccess(`Đã miễn trừ lệnh #${selected.maCam} cho ${selected.maSo}. Hệ thống đã ghi nhận thông báo.`)
      setBans(current => current.map(b => b.maCam === selected.maCam ? { ...b, trangThai: 'MienTru' } : b))
      setSelected(null)
      load()
    }}/>}
  </section>
}
