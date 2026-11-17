import { toast } from '../../utils/toast'
import { useCallback, useEffect, useState } from 'react'
import { Link } from 'react-router-dom'
import { groupResearchService, type Proposal, type Group, type Capacity, type HistoryItem } from '../../services/groupResearchService'
import { topicExceptionService } from '../../services/topicExceptionService'
import type { TopicExceptionItem, TopicExceptionKind } from '../../types/topicException'
import { field, primary, secondary, danger, panel, problem, History } from './shared'
import { isLockedStatus, memberStatusLabel, requestStatusInfo, topicStatusLabel } from '../../utils/topicDisplay'

export default function SupervisorApprovalPage() {
  const [items, setItems] = useState<Proposal[]>([])
  const [selected, setSelected] = useState<Proposal | null>(null)
  const [group, setGroup] = useState<Group | null>(null)
  const [capacity, setCapacity] = useState<Capacity | null>(null)
  const [supervisors, setSupervisors] = useState<Capacity[]>([])
  const [exceptions, setExceptions] = useState<TopicExceptionItem[]>([])
  const [history, setHistory] = useState<HistoryItem[]>([])
  const [reason, setReason] = useState('')
  const [resubmitForm, setResubmitForm] = useState({ tenDeTai: '', moTa: '', mucTieu: '', lyDoSua: '', giaiTrinhTrungLap: '' })
  const [exceptionForm, setExceptionForm] = useState<{
    loaiNgoaiLe: TopicExceptionKind
    lyDo: string
    maGVHDMoi: number
    tenDeTaiMoi: string
    moTaMoi: string
    mucTieuMoi: string
    giaiTrinhTrungLap: string
  }>({
    loaiNgoaiLe: 'DoiGVHD',
    lyDo: '',
    maGVHDMoi: 0,
    tenDeTaiMoi: '',
    moTaMoi: '',
    mucTieuMoi: '',
    giaiTrinhTrungLap: '',
  })
  const [working, setWorking] = useState(false)
  const [loading, setLoading] = useState(true)
  const [error, setError] = useState('')
  const [notice, setNotice] = useState('')
  const load = useCallback(async () => {
    setLoading(true)
    try {
      const list = await groupResearchService.proposals()
      setItems(list)
      setSelected(s => s ? list.find(x => x.maDeTai === s.maDeTai) ?? null : null)
      setError('')
    } catch (e) { setError(problem(e)) }
    finally { setLoading(false) }
  }, [])
  useEffect(() => { void load() }, [load])
  const choose = async (item: Proposal) => {
    setSelected(item); setError(''); setReason(''); setCapacity(null); setGroup(null)
    setResubmitForm({
      tenDeTai: item.tenDeTai,
      moTa: item.moTa ?? '',
      mucTieu: item.mucTieu ?? '',
      lyDoSua: '',
      giaiTrinhTrungLap: item.giaiTrinhTrungLap ?? '',
    })
    setExceptionForm({
      loaiNgoaiLe: 'DoiGVHD',
      lyDo: '',
      maGVHDMoi: 0,
      tenDeTaiMoi: item.tenDeTai,
      moTaMoi: item.moTa ?? '',
      mucTieuMoi: item.mucTieu ?? '',
      giaiTrinhTrungLap: '',
    })
    try {
      const [g, c, h, sups, exs] = await Promise.all([
        groupResearchService.group(item.maNhom),
        groupResearchService.capacity(item.maGVHD, item.maDot),
        groupResearchService.proposalHistory(item.maDeTai),
        groupResearchService.supervisors(item.maDot).catch(() => [] as Capacity[]),
        topicExceptionService.list({ topicId: item.maDeTai }).catch(() => [] as TopicExceptionItem[]),
      ])
      setGroup(g); setCapacity(c); setHistory(h); setSupervisors(sups); setExceptions(exs)
    } catch (e) { setError(problem(e)) }
  }
  const decide = async (accepted: boolean) => {
    if (!selected) return
    if (!accepted && !reason.trim()) { setError('Từ chối phải ghi lý do.'); return }
    if (!await toast.confirm(accepted ? 'Xác nhận chấp nhận hướng dẫn và chuyển đề tài sang Khoa duyệt?' : 'Từ chối đề xuất này?', { danger: !accepted, confirmLabel: accepted ? 'Chấp nhận' : 'Từ chối' })) return
    setWorking(true); setError(''); setNotice('')
    try {
      await groupResearchService.decideSupervisor(selected.maDeTai, accepted, reason)
      setNotice(accepted ? 'Đã nhận hướng dẫn. Đề tài chuyển sang chờ Khoa duyệt.' : 'Đã từ chối. Sinh viên có thể chỉnh sửa và gửi lại.')
      await load()
      setGroup(null); setCapacity(null)
    } catch (e) { setError(problem(e)) }
    finally { setWorking(false) }
  }
  return <div className="space-y-5">
    <div className="flex items-center justify-between gap-3"><div><h1 className="text-xl font-bold">Duyệt nhóm & đề xuất</h1><p className="text-sm text-pending">Đề tài gửi tới giảng viên hướng dẫn và giới hạn theo đợt</p></div><button className={secondary} onClick={() => void load()}>Làm mới</button></div>
    {error && <p role="alert" className="rounded-lg bg-red-50 p-3 text-sm text-red-700">{error}</p>}
    {notice && <p role="status" className="rounded-lg bg-green-50 p-3 text-sm text-green-800">{notice}</p>}
    <div className="grid gap-4 lg:grid-cols-[310px_minmax(0,1fr)]">
      <aside className={panel}>
        <h2 className="mb-3 font-semibold">Đề xuất gửi đến tôi</h2>
        {loading && <p className="text-sm text-pending">Đang tải...</p>}
        {!loading && items.length === 0 && <p className="text-sm text-pending">Chưa có đề xuất.</p>}
        <div className="space-y-2">{items.map(p => <button key={p.maDeTai} onClick={() => void choose(p)} className={`block w-full rounded-lg border p-3 text-left text-sm ${selected?.maDeTai === p.maDeTai ? 'border-primary bg-blue-50' : 'border-slate-200'}`}>
          <span className="block font-semibold">{p.tenDeTai}</span><span className="block text-pending">{topicStatusLabel(p.trangThai)} · Nhóm #{p.maNhom}</span>
        </button>)}</div>
      </aside>
      <section className={`${panel} space-y-4`}>
        {!selected ? <p className="text-sm text-pending">Chọn đề xuất để xem thành viên và xử lý.</p> : <>
          <div className="flex flex-wrap items-start justify-between gap-2">
            <div><h2 className="text-lg font-semibold">{selected.tenDeTai}</h2><p className="text-sm text-pending">Nhóm #{selected.maNhom} · Đợt #{selected.maDot} · {topicStatusLabel(selected.trangThai)}</p></div>
            <Link to={`/topics/${selected.maDeTai}`} className="rounded-lg border border-blue-200 bg-blue-50 px-3 py-1.5 text-sm font-semibold text-blue-800 hover:bg-blue-100">Mở trang chi tiết đề tài &rarr;</Link>
          </div>
          {selected.khoaNhomVaGVHD && <p className="rounded-lg bg-emerald-50 p-2.5 text-sm font-medium text-emerald-800">Đề tài đã được Khoa phê duyệt chính thức. Nhóm và GVHD đã được khóa.</p>}
          {selected.ghiChuXetDuyet && <p className="rounded-lg bg-amber-50 p-2.5 text-sm text-amber-900"><strong>Ghi chú xét duyệt gần nhất:</strong> {selected.ghiChuXetDuyet}</p>}
          <p className="whitespace-pre-wrap text-sm">{selected.moTa || 'Chưa có mô tả'}</p>
          <p className="whitespace-pre-wrap text-sm"><strong>Mục tiêu:</strong> {selected.mucTieu || 'Chưa có'}</p>
          {group && <div className="border-t pt-3"><h3 className="mb-2 font-semibold">Thành viên nhóm ({group.soThanhVien}/{group.toiDa}, tối thiểu {group.toiThieu})</h3>
            {group.soThanhVien < group.toiThieu && <p role="alert" className="mb-2 rounded-md bg-amber-50 p-2 text-sm text-amber-800">Nhóm còn thiếu {group.toiThieu - group.soThanhVien} thành viên đã xác nhận. Chưa thể chấp nhận hướng dẫn.</p>}
            <ul className="space-y-1 text-sm">{group.thanhVien.map(m => <li key={m.maThanhVien}>{m.hoTen} · {m.maSo} · {memberStatusLabel(m.trangThai)}</li>)}</ul>
          </div>}
          {capacity && <div className="rounded-lg bg-slate-50 p-3 text-sm">Giới hạn hướng dẫn trong đợt: <strong>{capacity.gioiHan}</strong> · Đã nhận: {capacity.daNhan} · Chờ duyệt: {capacity.dangChoDuyet} · Chưa giữ chỗ: {capacity.conLai}<p className="mt-1 text-sm text-slate-600">Đề tài chờ GVHD đang giữ chỗ tạm thời; khi chấp nhận, suất đó chuyển sang Đã nhận. Đề tài GV chỉ mới công bố không tính hạn mức.</p></div>}
          {selected.trangThai === 'ChoGVHD' && <div className="space-y-3 border-t pt-4">
            <label className="block text-sm">Lý do/ghi chú khi xét duyệt
              <textarea className={field} maxLength={2000} rows={3} value={reason} onChange={e => setReason(e.target.value)} placeholder="Bắt buộc nếu từ chối hoặc chấp nhận đề tài có cảnh báo tương đồng" />
            </label>
            <div className="flex flex-wrap gap-2"><button disabled={working || (group !== null && group.soThanhVien < group.toiThieu)} className={primary} onClick={() => void decide(true)}>Chấp nhận hướng dẫn</button>
              <button disabled={working || !reason.trim()} className={danger} onClick={() => void decide(false)}>Từ chối đề xuất</button></div>
          </div>}
          {selected.trangThai === 'CanSuaDeXuat' && <div className="space-y-3 border-t pt-4">
            <h3 className="font-semibold text-sm">Chỉnh sửa & nộp lại theo yêu cầu của Khoa</h3>
            <label className="block text-sm">Tên đề tài <span className="text-red-600">*</span><input className={field} maxLength={300} value={resubmitForm.tenDeTai} onChange={e => setResubmitForm(f => ({ ...f, tenDeTai: e.target.value }))} /></label>
            <label className="block text-sm">Mô tả<textarea className={field} rows={2} maxLength={5000} value={resubmitForm.moTa} onChange={e => setResubmitForm(f => ({ ...f, moTa: e.target.value }))} /></label>
            <label className="block text-sm">Mục tiêu<textarea className={field} rows={2} maxLength={5000} value={resubmitForm.mucTieu} onChange={e => setResubmitForm(f => ({ ...f, mucTieu: e.target.value }))} /></label>
            <label className="block text-sm">Ghi chú chỉnh sửa<input className={field} maxLength={2000} value={resubmitForm.lyDoSua} onChange={e => setResubmitForm(f => ({ ...f, lyDoSua: e.target.value }))} /></label>
            <button disabled={working || !resubmitForm.tenDeTai.trim()} className={primary} onClick={async () => {
              setWorking(true); setError(''); setNotice('')
              try {
                const updated = await groupResearchService.resubmitFaculty(selected.maDeTai, resubmitForm)
                setSelected(updated)
                setNotice('Đã cập nhật và gửi lại đề tài cho Khoa xét duyệt.')
                await load()
              } catch (e) { setError(problem(e)) }
              finally { setWorking(false) }
            }}>Nộp lại cho Khoa duyệt</button>
          </div>}
          {selected.khoaNhomVaGVHD && isLockedStatus(selected.trangThai) && <div className="space-y-3 border-t pt-4">
            <h3 className="font-semibold text-sm">Gửi yêu cầu ngoại lệ sau khi đề tài đã khóa</h3>
            <label className="block text-sm">Loại yêu cầu ngoại lệ
              <select className={field} value={exceptionForm.loaiNgoaiLe} onChange={e => setExceptionForm(f => ({ ...f, loaiNgoaiLe: e.target.value as TopicExceptionKind }))}>
                <option value="DoiGVHD">Đổi giảng viên hướng dẫn (GVHD)</option>
                <option value="DoiTenDeTai">Đổi tên & nội dung đề tài</option>
                <option value="RutDeTai">Rút đề tài (chuyển Rút, không cấm đăng ký)</option>
              </select>
            </label>
            {exceptionForm.loaiNgoaiLe === 'DoiGVHD' && <label className="block text-sm">Giảng viên hướng dẫn mới <span className="text-red-600">*</span>
              <select className={field} value={exceptionForm.maGVHDMoi} onChange={e => setExceptionForm(f => ({ ...f, maGVHDMoi: Number(e.target.value) }))}>
                <option value={0}>-- Chọn giảng viên hướng dẫn mới --</option>
                {supervisors.filter(s => s.maGiangVien !== selected.maGVHD).map(s => <option key={s.maGiangVien} value={s.maGiangVien} disabled={s.conLai <= 0}>{s.hoTen} — Đã nhận {s.daNhan}/{s.gioiHan} (Còn lại: {s.conLai})</option>)}
              </select>
            </label>}
            {exceptionForm.loaiNgoaiLe === 'DoiTenDeTai' && <>
              <label className="block text-sm">Tên đề tài mới <span className="text-red-600">*</span><input className={field} maxLength={300} value={exceptionForm.tenDeTaiMoi} onChange={e => setExceptionForm(f => ({ ...f, tenDeTaiMoi: e.target.value }))} /></label>
              <label className="block text-sm">Mô tả mới<textarea className={field} rows={2} value={exceptionForm.moTaMoi} onChange={e => setExceptionForm(f => ({ ...f, moTaMoi: e.target.value }))} /></label>
              <label className="block text-sm">Mục tiêu mới<textarea className={field} rows={2} value={exceptionForm.mucTieuMoi} onChange={e => setExceptionForm(f => ({ ...f, mucTieuMoi: e.target.value }))} /></label>
            </>}
            <label className="block text-sm">Lý do gửi yêu cầu ngoại lệ <span className="text-red-600">*</span>
              <textarea className={field} rows={2} maxLength={2000} value={exceptionForm.lyDo} onChange={e => setExceptionForm(f => ({ ...f, lyDo: e.target.value }))} placeholder="Trình bày lý do để bộ phận Khoa xem xét phê duyệt..." />
            </label>
            <button disabled={working || !exceptionForm.lyDo.trim()} className={primary} onClick={async () => {
              setWorking(true); setError(''); setNotice('')
              try {
                const created = await topicExceptionService.create({
                  maDeTai: selected.maDeTai,
                  loaiNgoaiLe: exceptionForm.loaiNgoaiLe,
                  lyDo: exceptionForm.lyDo.trim(),
                  maGVHDMoi: exceptionForm.loaiNgoaiLe === 'DoiGVHD' ? exceptionForm.maGVHDMoi : null,
                  tenDeTaiMoi: exceptionForm.loaiNgoaiLe === 'DoiTenDeTai' ? exceptionForm.tenDeTaiMoi.trim() : null,
                  moTaMoi: exceptionForm.loaiNgoaiLe === 'DoiTenDeTai' ? exceptionForm.moTaMoi.trim() : null,
                  mucTieuMoi: exceptionForm.loaiNgoaiLe === 'DoiTenDeTai' ? exceptionForm.mucTieuMoi.trim() : null,
                  giaiTrinhTrungLap: exceptionForm.giaiTrinhTrungLap.trim() || null,
                })
                setNotice(`Đã gửi yêu cầu ngoại lệ ${created.yeuCau.maYeuCauHienThi} (${created.yeuCau.tenLoaiNgoaiLe}) tới Khoa.`)
                setExceptionForm(f => ({ ...f, lyDo: '' }))
                const updatedExs = await topicExceptionService.list({ topicId: selected.maDeTai })
                setExceptions(updatedExs)
              } catch (e) { setError(problem(e)) }
              finally { setWorking(false) }
            }}>Gửi yêu cầu ngoại lệ cho Khoa</button>
            {exceptions.length > 0 && <div className="space-y-1.5 pt-2">
              <p className="text-sm font-semibold text-slate-700">Yêu cầu ngoại lệ của đề tài ({exceptions.length}):</p>
              {exceptions.map(ex => <div key={ex.maYeuCau} className="rounded border border-slate-200 bg-slate-50 p-2 text-sm">
                <strong>{ex.maYeuCauHienThi} · {ex.tenLoaiNgoaiLe}</strong> — {requestStatusInfo(ex.trangThai).label} · {ex.tomTatSau}
              </div>)}
            </div>}
          </div>}
          <details className="border-t pt-3"><summary className="cursor-pointer font-semibold">Lịch sử xét duyệt</summary><div className="mt-3"><History items={history} /></div></details>
        </>}
      </section>
    </div>
  </div>
}
