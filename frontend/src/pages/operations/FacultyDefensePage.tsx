import { useEffect, useMemo, useState } from 'react'
import { researchOperationsService, type Committee, type DefenseCandidate, type DefenseSchedule,
  type LecturerOption, type ScheduleRequest } from '../../services/researchOperationsService'
import { getErrorMessage } from '../../utils/getErrorMessage'
import { toast } from '../../utils/toast'
import { Callout, Empty, Metric, PageTitle, RoundFilter, badge, card, dateTime, field,
  primary, secondary, td, th, toIso, useRounds } from './OperationsUI'

type MemberForm = { maGiangVien: number; loaiVaiTro: string }
function scheduleProposalText(raw: string | null): string {
  if (!raw) return 'Chưa có nội dung đề xuất'
  try {
    const data = JSON.parse(raw) as { phongBaoVe?: string; thoiGianBatDau?: string; thoiGianKetThuc?: string }
    if (!data.phongBaoVe || !data.thoiGianBatDau || !data.thoiGianKetThuc) return 'Dữ liệu lịch chưa đầy đủ'
    return `Phòng ${data.phongBaoVe} · ${dateTime(data.thoiGianBatDau)} — ${dateTime(data.thoiGianKetThuc)}`
  } catch { return 'Không đọc được nội dung đề xuất' }
}

const initialMembers: MemberForm[] = [
  { maGiangVien: 0, loaiVaiTro: 'ChuTich' },
  { maGiangVien: 0, loaiVaiTro: 'ThuKy' },
  { maGiangVien: 0, loaiVaiTro: 'UyVien' },
]

export default function FacultyDefensePage({ mode }: { mode: 'committees' | 'scheduling' | 'exceptions' }) {
  const { rounds, roundId, setRoundId, roundError } = useRounds()
  const [committees, setCommittees] = useState<Committee[]>([])
  const [schedules, setSchedules] = useState<DefenseSchedule[]>([])
  const [lecturers, setLecturers] = useState<LecturerOption[]>([])
  const [minimumMembers, setMinimumMembers] = useState(3)
  const [hasConfiguration, setHasConfiguration] = useState(true)
  const [candidates, setCandidates] = useState<DefenseCandidate[]>([])
  const [requests, setRequests] = useState<ScheduleRequest[]>([])
  const [title, setTitle] = useState('')
  const [members, setMembers] = useState<MemberForm[]>(initialMembers)
  const [selectedCommittee, setSelectedCommittee] = useState(0)
  const [selectedTopic, setSelectedTopic] = useState(0)
  const [room, setRoom] = useState('')
  const [start, setStart] = useState('')
  const [end, setEnd] = useState('')
  const [reason, setReason] = useState<Record<number, string>>({})
  const [pending, setPending] = useState(false)
  const [saving, setSaving] = useState(false)
  const [error, setError] = useState('')
  const [refresh, setRefresh] = useState(0)

  useEffect(() => {
    if (!roundId) return
    let active = true
    const load = async () => {
      setPending(true); setError('')
      try {
        if (mode === 'committees') {
          const [c, l, settings] = await Promise.all([researchOperationsService.committees(roundId),
            researchOperationsService.lecturers(), researchOperationsService.defenseSettings(roundId)])
          if (active) {
            setCommittees(c); setLecturers(l); setMinimumMembers(Math.max(3, settings.minimumMembers))
            setHasConfiguration(settings.hasConfiguration)
            setMembers(old => Array.from({ length: Math.max(3, settings.minimumMembers) }, (_, i) =>
              old[i] || { maGiangVien: 0, loaiVaiTro: i === 0 ? 'ChuTich' : i === 1 ? 'ThuKy' : 'UyVien' }))
          }
        } else if (mode === 'scheduling') {
          const [c, s, t] = await Promise.all([researchOperationsService.committees(roundId),
            researchOperationsService.schedules(roundId), researchOperationsService.candidates(roundId)])
          if (active) { setCommittees(c); setSchedules(s); setCandidates(t) }
        } else {
          const list = await researchOperationsService.facultyRequests(roundId)
          if (active) setRequests(list)
        }
      } catch (e) { if (active) setError(getErrorMessage(e)) }
      finally { if (active) setPending(false) }
    }
    void load()
    return () => { active = false }
  }, [mode, roundId, refresh])

  const doSave = async (operation: () => Promise<unknown>, msg: string) => {
    setSaving(true)
    try { await operation(); toast.success(msg); setRefresh(n => n + 1) }
    catch (err) { toast.error(getErrorMessage(err)) }
    finally { setSaving(false) }
  }
  const submitCommittee = async () => {
    if (!roundId || !hasConfiguration || !title.trim() || members.length < minimumMembers || members.some(m => !m.maGiangVien) ||
        new Set(members.map(m => m.maGiangVien)).size !== members.length) {
      toast.warning('Nhập tên Hội đồng và chọn đủ giảng viên không trùng.'); return
    }
    if (members.filter(m => m.loaiVaiTro === 'ChuTich').length !== 1 || members.filter(m => m.loaiVaiTro === 'ThuKy').length !== 1) {
      toast.warning('Hội đồng cần đúng một Chủ tịch và một Thư ký.'); return
    }
    if (!await toast.confirm('Tạo Hội đồng nháp với danh sách thành viên này?', { confirmLabel: 'Tạo Hội đồng' })) return
    await doSave(() => researchOperationsService.createCommittee({ maDot: roundId, tenHoiDong: title.trim(), thanhVien: members }),
      'Đã tạo Hội đồng nháp.')
  }
  const submitDraft = async () => {
    if (!selectedCommittee || !selectedTopic || !start || !end || !room.trim()) { toast.warning('Điền đầy đủ đề tài, Hội đồng, phòng và thời gian.'); return }
    if (new Date(end) <= new Date(start)) { toast.warning('Giờ kết thúc phải sau giờ bắt đầu.'); return }
    if (!await toast.confirm('Lưu lịch dự kiến này? Đây chưa phải lịch công bố chính thức.', { confirmLabel: 'Lưu lịch dự kiến' })) return
    await doSave(() => researchOperationsService.draftSchedule({ maHoiDong: selectedCommittee,
      maDeTai: selectedTopic, phongBaoVe: room.trim(), thoiGianBatDau: toIso(start), thoiGianKetThuc: toIso(end) }),
    'Đã lưu lịch dự kiến; chưa công bố.')
  }
  const decide = async (request: ScheduleRequest, approve: boolean) => {
    const note = reason[request.maYeuCau] || ''
    if (!approve && !note.trim()) { toast.warning('Cần nhập lý do từ chối.'); return }
    if (!await toast.confirm(approve ? 'Duyệt đề xuất đổi lịch? Hệ thống sẽ kiểm tra lại xung đột.' : 'Từ chối yêu cầu đổi lịch?',
      { confirmLabel: approve ? 'Duyệt' : 'Từ chối' })) return
    await doSave(() => researchOperationsService.decideRequest(request.maYeuCau, approve, note),
      approve ? 'Đã cập nhật lịch theo đề xuất.' : 'Đã từ chối yêu cầu.')
  }

  const assigned = useMemo(() => new Set(members.map(m => m.maGiangVien).filter(Boolean)), [members])
  const titleText = mode === 'committees' ? 'Thành lập Hội đồng' : mode === 'scheduling' ? 'Lịch bảo vệ dự kiến' : 'Ngoại lệ lịch bảo vệ'
  return <div className="space-y-5">
    <PageTitle title={titleText} description={mode === 'committees' ? 'K09 · Thành lập Hội đồng theo cấu hình đợt.' :
      mode === 'scheduling' ? 'K10 · Chuẩn bị lịch và phát hiện xung đột phòng, giảng viên, GVHD.' :
      'K11 · Xem và xử lý đề nghị đổi lịch từ giảng viên.'}
      onRefresh={() => setRefresh(x => x + 1)} busy={pending}/>
    <RoundFilter rounds={rounds} roundId={roundId} setRoundId={setRoundId}/>
    {(error || roundError) && <p role="alert" className="rounded-xl bg-rose-50 p-4 text-sm text-rose-800">{error || roundError}</p>}

    {mode === 'committees' && <>
      <div className="grid gap-3 sm:grid-cols-3"><Metric label="Hội đồng" value={committees.length}/>
        <Metric label="Giảng viên khả dụng để chọn" value={lecturers.length}/>
        <Metric label="Hội đồng nháp" value={committees.filter(c => c.trangThai === 'Nhap').length}/></div>
      <Callout>Đây là bước <strong>thành lập Hội đồng nháp</strong>. Đợt cần ít nhất <strong>{minimumMembers} thành viên</strong>, gồm 1 Chủ tịch và 1 Thư ký. GVHD không được tham gia Hội đồng của đề tài mình hướng dẫn khi xếp lịch.
        {!hasConfiguration && ' Đợt chưa có cấu hình chính thức: chưa thể tạo Hội đồng.'}</Callout>
      <section className={card}><h2 className="text-lg font-bold text-slate-900">Tạo Hội đồng mới</h2>
        <div className="mt-4 grid gap-4 lg:grid-cols-2"><label className="block text-sm font-medium">Tên Hội đồng
          <input value={title} onChange={e => setTitle(e.target.value)} maxLength={150} placeholder="Ví dụ: Hội đồng NCKH số 1" className={`${field} mt-1`}/></label>
          <div className="text-sm text-slate-500 lg:self-end">Danh sách chỉ bao gồm giảng viên đang hoạt động.</div></div>
        <div className="mt-4 space-y-3">{members.map((m, index) => <div key={index} className="flex flex-wrap items-end gap-3 rounded-xl border border-slate-100 bg-slate-50 p-3">
          <label className="min-w-48 flex-1 text-sm font-medium">Giảng viên {index + 1}
            <select className={`${field} mt-1`} value={m.maGiangVien} onChange={e => setMembers(prev => prev.map((x, i) => i === index ? { ...x, maGiangVien: Number(e.target.value) } : x))}>
              <option value={0}>Chọn giảng viên</option>{lecturers.map(l => <option key={l.maNguoiDung} value={l.maNguoiDung} disabled={assigned.has(l.maNguoiDung) && m.maGiangVien !== l.maNguoiDung}>{l.hoTen} ({l.maSo})</option>)}
            </select></label>
          <label className="min-w-36 text-sm font-medium">Vai trò
            <select className={`${field} mt-1`} value={m.loaiVaiTro} onChange={e => setMembers(prev => prev.map((x, i) => i === index ? { ...x, loaiVaiTro: e.target.value } : x))}>
              <option value="ChuTich">Chủ tịch</option><option value="ThuKy">Thư ký</option><option value="UyVien">Ủy viên</option>
            </select></label>
          {index > 2 && <button className={secondary} onClick={() => setMembers(prev => prev.filter((_, i) => i !== index))}>Bỏ</button>}
        </div>)}</div>
        <div className="mt-4 flex flex-wrap gap-2"><button type="button" className={secondary} onClick={() => setMembers(prev => [...prev, { maGiangVien: 0, loaiVaiTro: 'UyVien' }])}>+ Thêm ủy viên</button>
          <button type="button" className={primary} disabled={saving || !roundId || !hasConfiguration} onClick={() => void submitCommittee()}>Tạo Hội đồng nháp</button></div>
      </section>
      <section className={card}><h2 className="mb-3 text-lg font-semibold">Danh sách Hội đồng</h2>
        <div className="space-y-3">{committees.map(c => <div key={c.maHoiDong} className="rounded-xl border border-slate-200 p-4">
          <div className="flex items-center justify-between gap-2"><p className="font-semibold">#{c.maHoiDong} · {c.tenHoiDong}</p><span className={badge}>{c.trangThai}</span></div>
          <p className="mt-2 text-sm text-slate-600">{c.thanhVien.map(m => `${m.hoTen} (${m.vaiTro === 'ChuTich' ? 'Chủ tịch' : m.vaiTro === 'ThuKy' ? 'Thư ký' : 'Ủy viên'})`).join(' · ')}</p>
        </div>)}{!pending && committees.length === 0 && <Empty text="Chưa có Hội đồng trong đợt này."/>}</div></section>
    </>}

    {mode === 'scheduling' && <>
      <div className="grid gap-3 sm:grid-cols-3"><Metric label="Hội đồng đã lập" value={committees.length}/><Metric label="Đề tài đã được xác nhận đủ điều kiện" value={candidates.length}/><Metric label="Lịch đã ghi nhận" value={schedules.length}/></div>
      <Callout>Đặc tả yêu cầu <strong>xếp lịch tự động dựa trên lịch rảnh GV và phòng trống</strong>. Adapter này chưa hoạt động, nên phiên bản hiện tại chỉ hỗ trợ <strong>lập lịch dự kiến thủ công có kiểm tra xung đột</strong>. Không có thao tác công bố lịch chính thức.</Callout>
      <section className={card}><h2 className="mb-4 text-lg font-bold">Lập lịch dự kiến</h2>
        <div className="grid gap-4 md:grid-cols-2 xl:grid-cols-3"><label className="text-sm font-medium">Hội đồng
          <select className={`${field} mt-1`} value={selectedCommittee} onChange={e => setSelectedCommittee(Number(e.target.value))}>
            <option value={0}>Chọn Hội đồng</option>{committees.map(c => <option key={c.maHoiDong} value={c.maHoiDong}>{c.tenHoiDong}</option>)}
          </select></label>
          <label className="text-sm font-medium">Đề tài đã đủ điều kiện
          <select className={`${field} mt-1`} value={selectedTopic} onChange={e => setSelectedTopic(Number(e.target.value))}>
            <option value={0}>Chọn đề tài</option>{candidates.map(t => <option key={t.maDeTai} value={t.maDeTai}>{t.tenDeTai}</option>)}
          </select></label>
          <label className="text-sm font-medium">Phòng bảo vệ
            <input className={`${field} mt-1`} value={room} maxLength={50} onChange={e => setRoom(e.target.value)} placeholder="Ví dụ: C102"/></label>
          <label className="text-sm font-medium">Bắt đầu
            <input type="datetime-local" className={`${field} mt-1`} value={start} onChange={e => setStart(e.target.value)}/></label>
          <label className="text-sm font-medium">Kết thúc
            <input type="datetime-local" className={`${field} mt-1`} value={end} onChange={e => setEnd(e.target.value)}/></label>
        </div>
        <button type="button" className={`${primary} mt-4`} disabled={saving || !candidates.length} onClick={() => void submitDraft()}>Lưu lịch dự kiến</button>
        {!candidates.length && <p className="mt-3 text-sm text-slate-500">Chưa có đề tài được xác nhận đủ điều kiện bảo vệ. Không thể lập lịch khi chưa có dữ liệu đánh giá.</p>}
      </section>
      <section className={`${card} overflow-x-auto`}><h2 className="mb-3 text-lg font-semibold">Lịch đã ghi nhận</h2>
        <table className="min-w-[820px] w-full"><thead><tr className="border-b"><th className={th}>Đề tài</th><th className={th}>Hội đồng</th><th className={th}>Phòng</th><th className={th}>Thời gian</th><th className={th}>Trạng thái</th></tr></thead>
          <tbody className="divide-y divide-slate-100">{schedules.map(s => <tr key={s.maLich}><td className={td}>{s.tenDeTai}</td><td className={td}>{s.tenHoiDong}</td><td className={td}>{s.phongBaoVe}</td><td className={td}>{dateTime(s.thoiGianBatDau)} – {dateTime(s.thoiGianKetThuc)}</td><td className={td}><span className={badge}>{s.trangThaiLich === 'DuKien' ? 'Dự kiến' : s.trangThaiLich}</span></td></tr>)}</tbody></table>
        {!pending && !schedules.length && <Empty text="Chưa có lịch bảo vệ được ghi nhận."/>}
      </section>
    </>}

    {mode === 'exceptions' && <>
      <div className="grid gap-3 sm:grid-cols-3"><Metric label="Tổng yêu cầu" value={requests.length}/><Metric label="Chờ duyệt" value={requests.filter(x => x.trangThai === 'ChoDuyet').length}/><Metric label="Đã xử lý" value={requests.filter(x => x.trangThai !== 'ChoDuyet').length}/></div>
      <Callout>Chỉ xử lý yêu cầu đổi <strong>lịch chính thức</strong>. Khi duyệt, backend kiểm tra lại xung đột phòng, thành viên Hội đồng và GVHD. Chức năng gửi thông báo lịch mới chưa được kết nối.</Callout>
      <div className="space-y-3">{requests.map(r => <section key={r.maYeuCau} className={card}>
        <div className="flex flex-wrap justify-between gap-2"><p className="font-semibold text-slate-900">Yêu cầu #{r.maYeuCau} · Lịch #{r.maLichBaoVe}</p>
          <span className={badge}>{r.trangThai === 'ChoDuyet' ? 'Chờ Khoa duyệt' : r.trangThai === 'DaDuyet' ? 'Đã duyệt' : 'Đã từ chối'}</span></div>
        <p className="mt-1 text-sm text-slate-500">{r.hoTen} · {dateTime(r.ngayGui)}</p>
        <p className="mt-3 text-sm">Lý do: {r.lyDo}</p>
        <p className="mt-1 text-sm text-slate-600">Đề xuất: {scheduleProposalText(r.noiDungDeXuat)}</p>
        {r.trangThai === 'ChoDuyet' && <div className="mt-4 space-y-3"><label className="block text-sm font-medium">Ghi chú / lý do từ chối
          <textarea className={`${field} mt-1`} value={reason[r.maYeuCau] || ''} rows={2} onChange={e => setReason(old => ({ ...old, [r.maYeuCau]: e.target.value }))}/></label>
          <div className="flex gap-2"><button className={primary} disabled={saving} onClick={() => void decide(r, true)}>Duyệt đổi lịch</button><button className={secondary} disabled={saving} onClick={() => void decide(r, false)}>Từ chối</button></div></div>}
        {r.ghiChuDuyet && <p className="mt-2 text-sm text-slate-600">Phản hồi: {r.ghiChuDuyet}</p>}
      </section>)}{!pending && !requests.length && <Empty text="Chưa có đề nghị đổi lịch nào trong đợt."/>}</div>
    </>}
  </div>
}
