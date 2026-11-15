import { useCallback, useEffect, useState, type FormEvent } from 'react'
import { Link } from 'react-router-dom'
import { useAuthSession } from '../../hooks/useAuthSession'
import { groupResearchService, type Group, type Proposal, type Capacity, type HistoryItem } from '../../services/groupResearchService'
import { field, primary, secondary, panel, problem, formatDate, History } from './shared'
import { useStudentActiveRound } from './StudentActiveRound'

const empty = { tenDeTai: '', moTa: '', mucTieu: '' }

export default function TopicProposalPage() {
  const { user } = useAuthSession()
  const { round: activeRound, loading: roundLoading, refresh: refreshRound } = useStudentActiveRound()
  const currentRoundId = activeRound?.maDot ?? 0
  const withinRoundDates = activeRound !== null && Date.now() >= Date.parse(activeRound.ngayBatDau) && Date.now() <= Date.parse(activeRound.ngayKetThuc)
  const [groups, setGroups] = useState<Group[]>([])
  const [items, setItems] = useState<Proposal[]>([])
  const groupId = groups.find(g => g.maDot === currentRoundId && g.maTruongNhom === user?.userId && !g.maDeTai)?.maNhom ?? 0
  const [selected, setSelected] = useState<Proposal | null>(null)
  const [form, setForm] = useState(empty)
  const [lecturers, setLecturers] = useState<Capacity[]>([])
  const [supervisorId, setSupervisorId] = useState(0)
  const [explanation, setExplanation] = useState('')
  const [revisionReason, setRevisionReason] = useState('')
  const [history, setHistory] = useState<HistoryItem[]>([])
  const [working, setWorking] = useState(false)
  const [error, setError] = useState('')
  const [notice, setNotice] = useState('')
  const load = useCallback(async () => {
    try {
      const [g, p] = await Promise.all([groupResearchService.groups(), groupResearchService.proposals()])
      setGroups(g); setItems(p)
      if (selected) setSelected(p.find(x => x.maDeTai === selected.maDeTai) ?? null)
      setError('')
    } catch (e) { setError(problem(e)) }
  }, [currentRoundId, selected?.maDeTai, user?.userId]) // eslint-disable-line react-hooks/exhaustive-deps
  useEffect(() => { void load() }, [load])
  useEffect(() => {
    const g = groups.find(x => x.maNhom === (selected?.maNhom ?? groupId))
    if (!g) { setLecturers([]); return }
    void groupResearchService.supervisors(g.maDot).then(setLecturers).catch(e => setError(problem(e)))
  }, [groups, groupId, selected?.maNhom])

  const run = async (operation: () => Promise<Proposal>, message: string) => {
    setWorking(true); setError(''); setNotice('')
    try {
      const p = await operation(); setSelected(p); setNotice(message)
      await load()
    } catch (e) { setError(problem(e)) }
    finally { setWorking(false) }
  }

  const create = (e: FormEvent) => {
    e.preventDefault()
    if (!withinRoundDates || !groupId || !form.tenDeTai.trim()) return
    void run(() => groupResearchService.createProposal({ maNhom: groupId, ...form }), 'Đã tạo bản đề xuất. Tiếp tục chọn GVHD và gửi duyệt.')
  }
  const choose = (proposal: Proposal) => {
    setSelected(proposal)
    setSupervisorId(proposal.maGVHD)
    setForm({ tenDeTai: proposal.tenDeTai, moTa: proposal.moTa ?? '', mucTieu: proposal.mucTieu ?? '' })
    setExplanation(proposal.giaiTrinhTrungLap ?? '')
    setHistory([]); setError(''); setNotice('')
    void groupResearchService.proposalHistory(proposal.maDeTai).then(setHistory).catch(e => setError(problem(e)))
  }
  const isOwner = selected ? groups.some(g => g.maNhom === selected.maNhom && g.maTruongNhom === user?.userId) : false
  const mayEdit = isOwner && selected?.nguonDeXuat === 'SV_DeXuat' &&
    (selected?.trangThai === 'NhapDeXuat' || selected?.trangThai === 'GVHDTuChoi')
  const mayResubmitFaculty = isOwner && selected?.trangThai === 'KhoaYeuCauSua'
  return <div className="space-y-5">
    <div className="flex flex-wrap items-center justify-between gap-2"><div><h1 className="text-xl font-bold">Đề xuất đề tài nghiên cứu</h1><p className="text-sm text-pending">Tạo bản đề xuất, chọn GVHD và theo dõi kết quả</p></div><button className={secondary} onClick={() => { void refreshRound(); void load() }}>Làm mới</button></div>
    {error && <div role="alert" className="rounded-lg bg-red-50 p-3 text-sm text-red-700">{error}</div>}
    {notice && <div role="status" className="rounded-lg bg-green-50 p-3 text-sm text-green-700">{notice}</div>}
    <div className="grid gap-4 lg:grid-cols-[300px_minmax(0,1fr)]">
      <div className={`${panel} space-y-3`}>
        <h2 className="font-semibold">Danh sách đề xuất</h2>
        {items.length === 0 && <p className="text-sm text-pending">Chưa có đề xuất nào.</p>}
        {items.map(p => <button key={p.maDeTai} className={`block w-full rounded-lg border p-3 text-left text-sm ${selected?.maDeTai === p.maDeTai ? 'border-primary bg-blue-50' : 'border-slate-200'}`} onClick={() => choose(p)}>
          <span className="block font-semibold">{p.tenDeTai}</span><span className="block text-pending">{p.trangThai} · Nhóm #{p.maNhom}</span>
        </button>)}
        <button className={secondary} disabled={roundLoading || !withinRoundDates} onClick={() => {setSelected(null); setForm(empty); setHistory([])}}>+ Đề xuất mới</button>
      </div>
      <div className={`${panel} space-y-4`}>
        <h2 className="font-semibold">{selected ? `Đề xuất #${selected.maDeTai}` : 'Tạo đề xuất mới'}</h2>
        {!selected && <div className="text-sm">{groupId ? <>Nhóm nghiên cứu: <strong>#{groupId}</strong> (tự động chọn)</> :
          <p className="text-pending">Chưa có nhóm hợp lệ trong đợt hiện tại. Hãy tạo nhóm trước.</p>}</div>}
        {(mayEdit || mayResubmitFaculty || !selected) && <form onSubmit={selected ? (event) => event.preventDefault() : create} className="space-y-3">
          <label className="block text-sm">Tên đề tài <span className="text-red-600">*</span><input className={field} maxLength={300} required value={form.tenDeTai} onChange={e => setForm(f => ({...f,tenDeTai:e.target.value}))} /></label>
          <label className="block text-sm">Mô tả<textarea className={field} rows={3} maxLength={5000} value={form.moTa} onChange={e => setForm(f => ({...f,moTa:e.target.value}))} /></label>
          <label className="block text-sm">Mục tiêu<textarea className={field} rows={3} maxLength={5000} value={form.mucTieu} onChange={e => setForm(f => ({...f,mucTieu:e.target.value}))} /></label>
          {selected && <label className="block text-sm">Lý do chỉnh sửa<input className={field} maxLength={2000} value={revisionReason} onChange={e => setRevisionReason(e.target.value)} /></label>}
          {mayResubmitFaculty && <label className="block text-sm">Giải trình nếu có cảnh báo tương đồng<textarea className={field} rows={2} value={explanation} onChange={e => setExplanation(e.target.value)} /></label>}
          {selected ? (
            <div className="flex flex-wrap gap-2">
              {mayEdit && <button type="button" className={primary} disabled={working} onClick={() => void run(() => groupResearchService.revise(selected.maDeTai, { ...form, lyDoSua: revisionReason }), 'Đã cập nhật phiên bản đề xuất.')}>Lưu phiên bản chỉnh sửa</button>}
              {mayResubmitFaculty && <button type="button" className={primary} disabled={working || !form.tenDeTai.trim()} onClick={() => void run(() => groupResearchService.resubmitFaculty(selected.maDeTai, { ...form, lyDoSua: revisionReason, giaiTrinhTrungLap: explanation }), 'Đã cập nhật và nộp lại đề tài cho Khoa xét duyệt.')}>Nộp lại cho Khoa duyệt</button>}
            </div>
          ) : <button type="submit" disabled={working || roundLoading || !withinRoundDates || !groups.some(g => g.maNhom === groupId && g.maDot === currentRoundId && !g.maDeTai && g.maTruongNhom === user?.userId)} className={primary}>Tạo bản đề xuất</button>}
        </form>}
        {selected && <div className="space-y-3 border-t pt-4">
          <h3 className="font-semibold">Thông tin xét duyệt</h3>
          <p className="text-sm">Trạng thái: <strong>{selected.trangThai}</strong> · Ngày tạo: {formatDate(selected.ngayTao)}</p>
          <p className="text-sm">GVHD: {selected.tenGVHD}</p>
          {selected.khoaNhomVaGVHD && <div className="rounded-lg bg-emerald-50 p-3 text-xs text-emerald-900 space-y-2">
            <p className="font-medium">Đề tài đã được Khoa phê duyệt chính thức. Nhóm và GVHD đã được khóa.</p>
            <div className="flex flex-wrap gap-2">
              <Link to="/sinhvien/exception-requests" className="rounded bg-emerald-700 px-2.5 py-1 text-white font-semibold hover:bg-emerald-800">Gửi yêu cầu ngoại lệ (SV15) &rarr;</Link>
              <Link to={`/topics/${selected.maDeTai}`} className="rounded border border-emerald-300 bg-white px-2.5 py-1 font-semibold text-emerald-800 hover:bg-emerald-100">Xem chi tiết đề tài (S04)</Link>
            </div>
          </div>}
          {selected.ghiChuXetDuyet && <p className="rounded-lg bg-amber-50 p-2.5 text-xs text-amber-900"><strong>Ghi chú xét duyệt gần nhất:</strong> {selected.ghiChuXetDuyet}</p>}
          {isOwner && selected.nguonDeXuat === 'GV_DeXuat' && selected.trangThai === 'GVHDTuChoi' &&
            <button className={secondary} disabled={working} onClick={async () => {
              if (!window.confirm('Hủy đăng ký đề tài đã bị từ chối để chọn đề tài khác?')) return
              setWorking(true)
              try { await groupResearchService.cancelRejectedPosted(selected.maDeTai); setSelected(null); setNotice('Đã hủy đăng ký. Nhóm có thể chọn đề tài khác.'); await load() }
              catch (e) { setError(problem(e)) }
              finally { setWorking(false) }
            }}>Hủy đăng ký đã bị từ chối</button>}
          {mayEdit && <div className="space-y-3">
            <label className="block text-sm">Chọn giảng viên hướng dẫn
              <select className={field} value={supervisorId} onChange={e => setSupervisorId(Number(e.target.value))}>
                <option value={0}>Chọn giảng viên...</option>
                {lecturers.map(l => <option key={l.maGiangVien} value={l.maGiangVien} disabled={l.conLai <= 0}>{l.hoTen} · đã nhận {l.daNhan}, chờ {l.dangChoDuyet}, còn {l.conLai}/{l.gioiHan}</option>)}
              </select>
            </label>
            <label className="block text-sm">Giải trình nếu có cảnh báo tương đồng<textarea className={field} rows={2} value={explanation} onChange={e => setExplanation(e.target.value)} /></label>
            <button className={primary} disabled={working || !supervisorId} onClick={() => void run(() => groupResearchService.submit(selected.maDeTai, supervisorId, explanation), 'Đã gửi GVHD xem xét.')}>Gửi GVHD duyệt</button>
            <p className="text-xs text-pending">Hệ thống kiểm tra lại tín chỉ, lệnh cấm, thành viên, giới hạn GVHD và tương đồng tên trước khi gửi.</p>
          </div>}
          <details><summary className="cursor-pointer font-semibold">Lịch sử đề xuất</summary><div className="mt-3"><History items={history} /></div></details>
        </div>}
      </div>
    </div>
  </div>
}
