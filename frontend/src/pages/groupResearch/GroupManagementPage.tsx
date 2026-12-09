import { toast } from '../../utils/toast'
import { useCallback, useEffect, useState, type FormEvent } from 'react'
import { Link } from 'react-router-dom'
import { useAuthSession } from '../../hooks/useAuthSession'
import { groupResearchService, type Group, type HistoryItem } from '../../services/groupResearchService'
import { field, primary, secondary, danger, panel, problem, formatDate, History } from './shared'
import { useStudentActiveRound } from './StudentActiveRound'

export default function GroupManagementPage() {
  const { user } = useAuthSession()
  const [groups, setGroups] = useState<Group[]>([])
  const { round: activeRound, loading: roundLoading, refresh: refreshRound } = useStudentActiveRound()
  const roundId = activeRound?.maDot ?? 0
  const withinRoundDates = activeRound !== null && Date.now() >= Date.parse(activeRound.ngayBatDau) && Date.now() <= Date.parse(activeRound.ngayKetThuc)
  // At most one joined group in the active round; past rounds remain historical.
  const selected = groups.find(group => group.maDot === roundId) ?? null
  const [studentId, setStudentId] = useState('')
  const [inviteCode, setInviteCode] = useState('')
  const [changeCode, setChangeCode] = useState('')
  const [history, setHistory] = useState<HistoryItem[]>([])
  const [reason, setReason] = useState('')
  const [changeType, setChangeType] = useState('DoiChuNhiem')
  const [busy, setBusy] = useState(false)
  const [loading, setLoading] = useState(true)
  const [notice, setNotice] = useState('')
  const [error, setError] = useState('')

  const load = useCallback(async () => {
    setLoading(true)
    try {
      const myGroups = await groupResearchService.groups()
      setGroups(myGroups)
      setError('')
    } catch (e) { setError(problem(e)) }
    finally { setLoading(false) }
  }, [])
  useEffect(() => { void load() }, [load])

  const action = async (operation: () => Promise<unknown>, message: string) => {
    setBusy(true); setError(''); setNotice('')
    try { await operation(); setNotice(message); await load(); window.dispatchEvent(new Event('group-research-updated')); return true }
    catch (e) { setError(problem(e)); return false }
    finally { setBusy(false) }
  }

  useEffect(() => {
    setHistory([])
    if (selected) void groupResearchService.groupHistory(selected.maNhom).then(setHistory).catch(() => {})
  }, [selected?.maNhom]) // eslint-disable-line react-hooks/exhaustive-deps

  const onInvite = (e: FormEvent) => {
    e.preventDefault()
    if (!selected || !inviteCode.trim()) return
    void action(() => groupResearchService.inviteByCode(selected.maNhom, inviteCode.trim()),
      'Đã gửi lời mời. Sinh viên cần chấp nhận để tham gia nhóm.').then(ok => { if (ok) setInviteCode('') })
  }

  const requestChange = async () => {
    if (!selected || !reason.trim()) { setError('Cần nhập lý do yêu cầu.'); return }
    let target = Number(studentId)
    if (changeType === 'ThemThanhVien') {
      const code = changeCode.trim().toUpperCase()
      if (!code) { setError('Nhập MSSV thành viên cần thêm.'); return }
      try {
        const results = await groupResearchService.students(code)
        target = results.find(student => student.maSo.toUpperCase() === code)?.maNguoiDung ?? 0
      } catch (e) { setError(problem(e)); return }
    }
    if (!Number.isSafeInteger(target) || target < 1) { setError('Không tìm thấy sinh viên cần thay đổi.'); return }
    void action(() => groupResearchService.change(selected.maNhom, changeType, target, reason), 'Đã gửi yêu cầu cho Khoa xét duyệt.')
  }

  return <div className="space-y-5">
    <div className="flex flex-wrap items-center justify-between gap-3">
      <div><h1 className="text-xl font-bold">Nhóm nghiên cứu của tôi</h1><p className="text-sm text-pending">Tạo nhóm, theo dõi thành viên và gửi lời mời</p></div>
      <button className={secondary} onClick={() => { void refreshRound(); void load() }}>Làm mới</button>
    </div>
    {error && <div role="alert" className="rounded-lg bg-red-50 p-3 text-sm text-red-700">{error}</div>}
    {notice && <div role="status" className="rounded-lg bg-green-50 p-3 text-sm text-green-800">{notice}</div>}
    {!loading && !selected && <div className={panel}>
      <h2 className="font-semibold">Lập nhóm mới</h2>
      <div className="mt-3 flex flex-wrap items-center gap-3">
        <button disabled={busy || roundLoading || !withinRoundDates} className={primary} onClick={() => void action(() => groupResearchService.createGroup(roundId), 'Đã tạo nhóm mới.')}>+ Tạo nhóm</button>
        {!roundLoading && !activeRound && <p className="text-sm text-pending">Không có đợt đang kích hoạt để lập nhóm.</p>}
      </div>
      <p className="mt-2 text-sm text-pending">Chỉ có thể tạo nhóm trong thời hạn đăng ký đề tài.</p>
    </div>}
    <div className={`${panel} space-y-5`}>
        {loading && <p className="text-sm text-pending">Đang tải nhóm...</p>}
        {!selected ? <p className="text-sm text-pending">{activeRound ? 'Bạn chưa có nhóm trong đợt đang kích hoạt.' : 'Chưa có nhóm thuộc đợt đang kích hoạt.'}</p> : <>
          <div className="flex flex-wrap items-start justify-between gap-3">
            <div><h2 className="text-lg font-semibold">Nhóm #{selected.maNhom}</h2><p className="text-sm text-pending">Chủ nhiệm: {selected.tenTruongNhom} · {selected.tenDot}</p></div>
            <span className="rounded-full bg-slate-100 px-3 py-1 text-sm">{selected.soThanhVien}/{selected.toiThieu} tối thiểu</span>
          </div>
          <div className="overflow-x-auto"><table className="w-full text-left text-sm"><thead className="border-b bg-slate-50"><tr><th className="p-3">Sinh viên</th><th className="p-3">MSSV</th><th className="p-3">Trạng thái</th>{selected.maTruongNhom === user?.userId && <th className="p-3 text-right">Thao tác</th>}</tr></thead><tbody>
            {selected.thanhVien.map(m => <tr key={m.maThanhVien} className="border-b border-slate-100">
              <td className="p-3">{m.hoTen}{m.maSinhVien === selected.maTruongNhom ? ' (CNĐT)' : ''}</td>
              <td className="p-3">{m.maSo}</td>
              <td className="p-3">{m.trangThai === 'DaVao' ? 'Đã tham gia' : 'Chờ xác nhận'}</td>
              {selected.maTruongNhom === user?.userId && <td className="p-3 text-right">
                {m.trangThai === 'ChoXacNhan' ?
                  <button type="button" disabled={busy} className="rounded-md border border-red-200 px-3 py-1.5 text-sm font-medium text-red-700 hover:bg-red-50 disabled:opacity-50"
                    onClick={async () => {
                      if (!await toast.confirm(`Hủy lời mời gửi đến ${m.hoTen} (${m.maSo})?`, { danger: true, confirmLabel: 'Hủy lời mời', cancelLabel: 'Giữ lại' })) return
                      void action(() => groupResearchService.cancelInvitation(selected.maNhom, m.maThanhVien), 'Đã hủy lời mời, không cần Khoa phê duyệt.')
                        .then(ok => { if (ok) void groupResearchService.groupHistory(selected.maNhom).then(setHistory).catch(() => {}) })
                    }}>Hủy lời mời</button> : <span className="text-pending">—</span>}
              </td>}
            </tr>)}
          </tbody></table></div>
          {selected.maTruongNhom === user?.userId && !selected.maDeTai && selected.maDot === roundId && withinRoundDates && <section className="space-y-3 border-t pt-4">
            <h3 className="font-semibold">Mời thành viên</h3>
            <form onSubmit={onInvite} className="flex flex-wrap items-end gap-3">
              <label className="min-w-48 flex-1 text-sm">Mã số sinh viên (MSSV)
                <input className={field} autoComplete="off" maxLength={30} value={inviteCode}
                  onChange={e => setInviteCode(e.target.value.toUpperCase())}
                  placeholder="Ví dụ: SV002" required />
              </label>
              <button type="submit" className={primary} disabled={busy || !inviteCode.trim()}>Gửi lời mời</button>
            </form>
            <p className="text-sm text-pending">Nhập đúng MSSV để gửi lời mời. Không cần tìm hoặc chọn từ danh sách; người được mời vẫn phải xác nhận tham gia.</p>
            <button className={danger} disabled={busy} onClick={async () => { if (await toast.confirm('Xóa nhóm chưa có đề tài?', { danger: true, confirmLabel: 'Xóa nhóm' })) void action(() => groupResearchService.deleteGroup(selected.maNhom), 'Đã xóa nhóm.') }}>Xóa nhóm</button>
          </section>}
          <section className="space-y-2 border-t pt-4">
            <h3 className="font-semibold">Yêu cầu thay đổi thành viên / chủ nhiệm</h3>
            {selected.maTruongNhom === user?.userId ? <div className="grid gap-2 sm:grid-cols-2">
              <select className={field} value={changeType} onChange={e => setChangeType(e.target.value)}><option value="DoiChuNhiem">Đổi chủ nhiệm</option><option value="ThemThanhVien">Thêm thành viên</option><option value="BoThanhVien">Bỏ thành viên</option></select>
              {changeType === 'ThemThanhVien' ?
                <input className={field} aria-label="MSSV cần thêm" maxLength={30} value={changeCode}
                  placeholder="MSSV thành viên cần thêm" onChange={e => setChangeCode(e.target.value.toUpperCase())} /> :
                <select className={field} value={studentId} onChange={e => setStudentId(e.target.value)} aria-label="Sinh viên cần thay đổi">
                  <option value="">Chọn sinh viên</option>
                  {selected.thanhVien.filter(m => m.trangThai === 'DaVao' && m.maSinhVien !== selected.maTruongNhom)
                    .map(m => <option key={m.maSinhVien} value={m.maSinhVien}>{m.maSo} · {m.hoTen}</option>)}
                </select>}
              <textarea className={`${field} sm:col-span-2`} value={reason} onChange={e => setReason(e.target.value)} rows={2} placeholder="Lý do đề xuất" />
              <button className={secondary} disabled={busy} onClick={requestChange}>Gửi Khoa duyệt</button>
            </div> : <div className="space-y-2">
              <textarea className={field} value={reason} onChange={e => setReason(e.target.value)} placeholder="Lý do rời nhóm" />
              <button className={secondary} disabled={busy || !reason.trim()} onClick={() => void action(() => groupResearchService.leave(selected.maNhom, reason), 'Đã gửi yêu cầu rời nhóm.')}>Yêu cầu rời nhóm</button>
            </div>}
            <p className="text-sm text-pending">Thay đổi thành viên đã tham gia cần Khoa xét duyệt. Lời mời đang chờ xác nhận có thể hủy trực tiếp ở bảng thành viên.</p>
          </section>
          {selected.maTruongNhom === user?.userId && <Link className="inline-block text-sm font-semibold text-primary hover:underline" to="/sinhvien/group-topic/proposals">Đề xuất đề tài cho nhóm</Link>}
          <details className="border-t pt-4"><summary className="cursor-pointer font-semibold" onClick={() => void groupResearchService.groupHistory(selected.maNhom).then(setHistory)}>Lịch sử nhóm</summary><div className="mt-3"><History items={history} /></div></details>
          <p className="text-sm text-pending">Cập nhật: {formatDate(new Date().toISOString())}</p>
        </>}
    </div>
  </div>
}
