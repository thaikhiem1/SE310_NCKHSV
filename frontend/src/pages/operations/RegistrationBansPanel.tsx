import { useEffect, useState } from 'react'
import { completionService, type Ban } from '../../services/completionService'
import { getErrorMessage } from '../../utils/getErrorMessage'
import { Empty, badge, card, field, primary, secondary, td, th } from './OperationsUI'
const labels: Record<string, string> = { ChoHieuLuc: 'Chờ hiệu lực', DangHieuLuc: 'Đang hiệu lực', HetHieuLuc: 'Hết hiệu lực', MienTru: 'Miễn trừ' }
export default function RegistrationBansPanel({ mode }: { mode: 'student' | 'faculty' | 'admin' }) {
  const [bans, setBans] = useState<Ban[]>([]), [error, setError] = useState(''), [selected, setSelected] = useState(0), [reason, setReason] = useState(''), [busy, setBusy] = useState(false), [search, setSearch] = useState('')
  const [revision, setRevision] = useState(0)
  const load = () => setRevision(v => v + 1)
  useEffect(() => {
    let active = true
    void completionService.bans().then(data => { if (active) { setBans(data); setError('') } })
      .catch(e => { if (active) setError(getErrorMessage(e)) })
    return () => { active = false }
  }, [revision])
  const rows = bans.filter(b => `${b.hoTen} ${b.maSo} ${b.tenDeTai} ${labels[b.trangThai]}`.toLowerCase().includes(search.toLowerCase()))
  return <section className={`${card} space-y-3`}><div className="flex flex-wrap items-center justify-between gap-2"><h2 className="text-lg font-bold">Hạn chế đăng ký · UC-47</h2><button className={secondary} onClick={() => void load()}>Làm mới</button></div>{error && <p role="alert" className="text-sm text-rose-700">{error}</p>}<input className={field} placeholder="Tìm sinh viên / đề tài / trạng thái" value={search} onChange={e => setSearch(e.target.value)}/><div className="overflow-x-auto"><table className="w-full"><thead><tr><th className={th}>Sinh viên / đề tài</th><th className={th}>Đợt phát sinh / bắt đầu</th><th className={th}>Số đợt</th><th className={th}>Trạng thái</th>{mode === 'faculty' && <th className={th}>Thao tác</th>}</tr></thead><tbody>{rows.map(b => <tr key={b.maCam}><td className={td}>{b.hoTen} · {b.maSo}<p>{b.tenDeTai}</p></td><td className={td}>{b.dotPhatSinh}<p>{b.dotBatDau ?? 'Chưa có đợt kế tiếp'}</p></td><td className={td}>{b.soDotBiCam}</td><td className={td}><span className={badge}>{labels[b.trangThai] ?? b.trangThai}</span>{b.lyDoMienTru && <p>{b.lyDoMienTru}</p>}</td>{mode === 'faculty' && <td className={td}>{['ChoHieuLuc', 'DangHieuLuc'].includes(b.trangThai) && <button className={secondary} onClick={() => { setSelected(b.maCam); setReason('') }}>Miễn trừ</button>}</td>}</tr>)}</tbody></table>{!rows.length && <Empty text="Không có lệnh cấm đăng ký phù hợp."/>}</div>
    {mode === 'faculty' && selected !== 0 && <form className="space-y-2" onSubmit={e => { e.preventDefault(); if (!reason.trim() || !window.confirm('Miễn trừ cho sinh viên đã chọn?')) return; setBusy(true); void completionService.exempt(selected, reason).then(() => { setSelected(0); setReason(''); return load() }).catch(e => setError(getErrorMessage(e))).finally(() => setBusy(false)) }}><label className="block text-sm">Lý do miễn trừ lệnh #{selected}<textarea className={field} required maxLength={4000} value={reason} onChange={e => setReason(e.target.value)}/></label><button type="submit" className={primary} disabled={busy}>Xác nhận miễn trừ</button> <button type="button" className={secondary} onClick={() => setSelected(0)}>Hủy</button></form>}</section>
}
