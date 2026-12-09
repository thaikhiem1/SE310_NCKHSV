import { useEffect, useMemo, useState } from 'react'
import {
  isScheduleVersionConflict, researchOperationsService, scheduleConflicts,
  type Committee, type CommitteeReadiness, type DefenseCandidate, type DefenseRoom,
  type DefenseSchedule, type LecturerAvailability, type LecturerOption, type NotificationFailure,
  type ScheduleConflict, type ScheduleHistoryPage, type ScheduleRequest,
} from '../../services/researchOperationsService'
import { getErrorMessage } from '../../utils/getErrorMessage'
import { defenseRequestStatusLabel } from '../../utils/defenseStatusLabels'
import { toast } from '../../utils/toast'
import { Callout, Empty, Metric, PageTitle, RoundFilter, badge, card, dateTime, field,
  localInputValue, primary, secondary, td, th, toIso, useRounds } from './OperationsUI'

type MemberForm = { maGiangVien: number; loaiVaiTro: string }
type ScheduleEdit = { maPhong: number | null; phongBaoVe: string; batDau: string; ketThuc: string; phienBan: number }
const roleText = (role: string) => role === 'ChuTich' ? 'Chủ tịch' : role === 'ThuKy' ? 'Thư ký' : 'Ủy viên'
const roleOrder: Record<string, number> = { ChuTich: 0, ThuKy: 1, UyVien: 2 }
const initialMembers = (minimumMembers: number): MemberForm[] => [
  { maGiangVien: 0, loaiVaiTro: 'ChuTich' },
  { maGiangVien: 0, loaiVaiTro: 'ThuKy' },
  ...Array.from({ length: Math.max(1, Math.max(3, minimumMembers) - 2) }, () => ({ maGiangVien: 0, loaiVaiTro: 'UyVien' })),
]
const missingRoles = (readiness: CommitteeReadiness | undefined) => readiness?.viTriConThieu || []
const scheduleProposal = (raw: string | null): string => {
  if (!raw) return 'Chưa có nội dung đề xuất'
  try {
    const value = JSON.parse(raw) as { phongBaoVe?: string; thoiGianBatDau?: string; thoiGianKetThuc?: string }
    if (!value.phongBaoVe || !value.thoiGianBatDau || !value.thoiGianKetThuc) return 'Dữ liệu lịch chưa đầy đủ'
    return `Phòng ${value.phongBaoVe} · ${dateTime(value.thoiGianBatDau)} — ${dateTime(value.thoiGianKetThuc)}`
  } catch { return raw }
}

export default function FacultyDefensePage({ mode }: { mode: 'committees' | 'scheduling' | 'exceptions' }) {
  const { rounds, roundId, setRoundId, roundError } = useRounds()
  const [committees, setCommittees] = useState<Committee[]>([])
  const [readiness, setReadiness] = useState<Record<number, CommitteeReadiness>>({})
  const [schedules, setSchedules] = useState<DefenseSchedule[]>([])
  const [lecturers, setLecturers] = useState<LecturerOption[]>([])
  const [minimumMembers, setMinimumMembers] = useState(3)
  const [hasConfiguration, setHasConfiguration] = useState(true)
  const [candidates, setCandidates] = useState<DefenseCandidate[]>([])
  const [requests, setRequests] = useState<ScheduleRequest[]>([])
  const [rooms, setRooms] = useState<DefenseRoom[]>([])
  const [availability, setAvailability] = useState<LecturerAvailability[]>([])
  const [failures, setFailures] = useState<NotificationFailure[]>([])
  const [history, setHistory] = useState<ScheduleHistoryPage | null>(null)
  const [historyPage, setHistoryPage] = useState(1)
  const [title, setTitle] = useState('')
  const [members, setMembers] = useState<MemberForm[]>(() => initialMembers(3))
  const [editingCommittee, setEditingCommittee] = useState<number | null>(null)
  const [selectedCommittee, setSelectedCommittee] = useState(0)
  const [selectedTopic, setSelectedTopic] = useState(0)
  const [roomId, setRoomId] = useState(0)
  const [start, setStart] = useState('')
  const [end, setEnd] = useState('')
  const [edits, setEdits] = useState<Record<number, ScheduleEdit>>({})
  const [conflicts, setConflicts] = useState<ScheduleConflict[]>([])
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
          const [committeeList, lecturerList, settings] = await Promise.all([
            researchOperationsService.committees(roundId), researchOperationsService.lecturers(),
            researchOperationsService.defenseSettings(roundId),
          ])
          const readinessList = await Promise.all(committeeList.map(async committee => {
            try { return [committee.maHoiDong, await researchOperationsService.committeeReadiness(committee.maHoiDong)] as const }
            catch { return [committee.maHoiDong, undefined] as const }
          }))
          if (active) {
            setCommittees(committeeList); setLecturers(lecturerList)
            const totalMembers = Math.max(3, settings.minimumMembers)
            setMinimumMembers(totalMembers); setHasConfiguration(settings.hasConfiguration)
            setReadiness(Object.fromEntries(readinessList.filter((entry): entry is readonly [number, CommitteeReadiness] => Boolean(entry[1]))))
            setMembers(old => Array.from({ length: totalMembers }, (_, index) =>
              old[index] || { maGiangVien: 0, loaiVaiTro: index === 0 ? 'ChuTich' : index === 1 ? 'ThuKy' : 'UyVien' }))
          }
        } else if (mode === 'scheduling') {
          const [committeeList, scheduleList, topicList, roomList, availabilityList, failureList] =
            await Promise.all([
              researchOperationsService.committees(roundId), researchOperationsService.schedules(roundId),
              researchOperationsService.candidates(roundId), researchOperationsService.rooms(),
              researchOperationsService.facultyLecturerAvailability(roundId),
              researchOperationsService.notificationFailures(roundId),
            ])
          if (active) {
            setCommittees(committeeList); setSchedules(scheduleList); setCandidates(topicList)
            setRooms(roomList); setAvailability(availabilityList); setFailures(failureList)
          }
        } else {
          const list = await researchOperationsService.facultyRequests(roundId)
          if (active) setRequests(list)
        }
      } catch (loadError) { if (active) setError(getErrorMessage(loadError)) }
      finally { if (active) setPending(false) }
    }
    void load()
    return () => { active = false }
  }, [mode, roundId, refresh])

  useEffect(() => {
    if (mode !== 'scheduling' || !roundId) return
    let active = true
    void researchOperationsService.scheduleHistory(roundId, historyPage)
      .then(result => {
        if (!active) return
        setHistory(result)
        if (result.page !== historyPage) setHistoryPage(result.page)
      })
      .catch(loadError => { if (active) setError(getErrorMessage(loadError)) })
    return () => { active = false }
  }, [mode, roundId, historyPage, refresh])

  const resetCommitteeForm = () => { setEditingCommittee(null); setTitle(''); setMembers(initialMembers(minimumMembers)) }
  const editCommittee = (committee: Committee) => {
    setEditingCommittee(committee.maHoiDong); setTitle(committee.tenHoiDong)
    setMembers([...committee.thanhVien]
      .sort((a, b) => (roleOrder[a.vaiTro] ?? 3) - (roleOrder[b.vaiTro] ?? 3))
      .map(member => ({ maGiangVien: member.maGiangVien, loaiVaiTro: member.vaiTro })))
    window.scrollTo({ top: 0, behavior: 'smooth' })
  }
  const validMembers = () => !members.some(member => !member.maGiangVien) &&
    members.filter(member => member.loaiVaiTro === 'ChuTich').length === 1 &&
    members.filter(member => member.loaiVaiTro === 'ThuKy').length === 1 &&
    new Set(members.map(member => member.maGiangVien)).size === members.length &&
    members.filter(member => member.loaiVaiTro === 'UyVien').length >= Math.max(1, minimumMembers - 2)
  const saveCommittee = async () => {
    if (!roundId || !title.trim() || !validMembers()) {
      toast.warning('Nhập tên, đúng một Chủ tịch, đúng một Thư ký, đủ Ủy viên và không trùng giảng viên.'); return
    }
    if (!await toast.confirm(editingCommittee === null ? 'Tạo Hội đồng nháp?' : 'Lưu thay đổi Hội đồng?',
      { confirmLabel: editingCommittee === null ? 'Tạo Hội đồng' : 'Lưu' })) return
    setSaving(true)
    try {
      if (editingCommittee === null) {
        await researchOperationsService.createCommittee({ maDot: roundId, tenHoiDong: title.trim(), thanhVien: members })
      } else {
        await researchOperationsService.updateCommittee(editingCommittee, { tenHoiDong: title.trim(), thanhVien: members })
      }
      toast.success(editingCommittee === null ? 'Đã tạo Hội đồng.' : 'Đã cập nhật Hội đồng.')
      resetCommitteeForm(); setRefresh(value => value + 1)
    } catch (saveError) { toast.error(getErrorMessage(saveError)) }
    finally { setSaving(false) }
  }
  const removeCommittee = async (committee: Committee) => {
    if (!await toast.confirm(`Xóa Hội đồng “${committee.tenHoiDong}”? Không thể xóa Hội đồng đã có lịch.`,
      { confirmLabel: 'Xóa Hội đồng' })) return
    setSaving(true)
    try {
      await researchOperationsService.deleteCommittee(committee.maHoiDong)
      toast.success('Đã xóa Hội đồng.'); setRefresh(value => value + 1)
    } catch (deleteError) { toast.error(getErrorMessage(deleteError)) }
    finally { setSaving(false) }
  }
  const submitDraft = async () => {
    const selectedRoom = rooms.find(room => room.maPhong === roomId)
    if (!selectedCommittee || !selectedTopic || !selectedRoom || !start || !end || new Date(end) <= new Date(start)) {
      toast.warning('Điền đầy đủ đề tài, Hội đồng, phòng và thời gian hợp lệ.'); return
    }
    setSaving(true); setConflicts([])
    try {
      const result = await researchOperationsService.draftSchedule({ maHoiDong: selectedCommittee, maDeTai: selectedTopic,
        maPhong: selectedRoom.maPhong, phongBaoVe: selectedRoom.tenPhong, thoiGianBatDau: toIso(start),
        thoiGianKetThuc: toIso(end) })
      setConflicts(result.errors || [])
      toast.success(result.message || 'Đã tạo bản xem trước lịch.')
      setRefresh(value => value + 1)
    } catch (draftError) {
      const found = scheduleConflicts(draftError); setConflicts(found); toast.error(getErrorMessage(draftError))
    } finally { setSaving(false) }
  }
  const autoDraft = async () => {
    if (!roundId || !await toast.confirm('Tự động xếp lịch cho các đề tài đủ điều kiện chưa có lịch?',
      { confirmLabel: 'Tự động xếp lịch' })) return
    setSaving(true); setConflicts([])
    try {
      const result = await researchOperationsService.autoDraftSchedules(roundId)
      setConflicts(result.unresolved)
      if (result.unresolved.length) {
        toast.warning(`Đã tạo ${result.created.length} lịch; còn ${result.unresolved.length} trường hợp chưa xếp được.`)
      } else {
        toast.success(`Đã tự động tạo ${result.created.length} bản xem trước lịch.`)
      }
      setRefresh(value => value + 1)
    } catch (autoDraftError) {
      const found = scheduleConflicts(autoDraftError)
      setConflicts(found)
      toast.error(getErrorMessage(autoDraftError))
    } finally { setSaving(false) }
  }
  const beginEdit = (schedule: DefenseSchedule) => setEdits(old => ({ ...old, [schedule.maLich]: {
    maPhong: schedule.maPhong ?? rooms.find(room => room.tenPhong === schedule.phongBaoVe)?.maPhong ?? null,
    phongBaoVe: schedule.phongBaoVe, batDau: localInputValue(schedule.thoiGianBatDau),
    ketThuc: localInputValue(schedule.thoiGianKetThuc), phienBan: schedule.phienBan ?? 1,
  } }))
  const setScheduleEdit = (id: number, patch: Partial<ScheduleEdit>) =>
    setEdits(old => ({ ...old, [id]: { ...old[id], ...patch } }))
  const saveSchedule = async (id: number) => {
    const edit = edits[id]
    if (!edit || !edit.batDau || !edit.ketThuc || new Date(edit.ketThuc) <= new Date(edit.batDau) || !edit.phongBaoVe.trim()) {
      toast.warning('Chọn phòng và thời gian hợp lệ.'); return
    }
    setSaving(true); setConflicts([])
    try {
      await researchOperationsService.updateSchedule(id, { maPhong: edit.maPhong, phongBaoVe: edit.phongBaoVe,
        thoiGianBatDau: toIso(edit.batDau), thoiGianKetThuc: toIso(edit.ketThuc), phienBan: edit.phienBan })
      toast.success('Đã lưu chỉnh sửa lịch.'); setEdits(old => { const next = { ...old }; delete next[id]; return next })
      setRefresh(value => value + 1)
    } catch (saveError) {
      if (isScheduleVersionConflict(saveError)) {
        toast.warning('Lịch đã được người khác thay đổi. Dữ liệu sẽ được tải lại; vui lòng chỉnh sửa lại từ phiên bản mới.')
        setRefresh(value => value + 1)
      } else { setConflicts(scheduleConflicts(saveError)); toast.error(getErrorMessage(saveError)) }
    } finally { setSaving(false) }
  }
  const removeDraftSchedule = async (schedule: DefenseSchedule) => {
    if (!await toast.confirm(`Xóa lịch dự kiến của đề tài “${schedule.tenDeTai}”?`,
      { confirmLabel: 'Xóa lịch', danger: true })) return
    setSaving(true)
    try {
      await researchOperationsService.deleteDraftSchedule(schedule.maLich)
      setEdits(old => { const next = { ...old }; delete next[schedule.maLich]; return next })
      toast.success('Đã xóa lịch dự kiến.')
      setRefresh(value => value + 1)
    } catch (deleteError) { toast.error(getErrorMessage(deleteError)) }
    finally { setSaving(false) }
  }
  const approve = async () => {
    if (!roundId || !await toast.confirm('Duyệt toàn bộ lịch dự kiến của đợt? Lịch sẽ được công bố và đề tài chuyển sang Đã xếp lịch.',
      { confirmLabel: 'Duyệt lịch' })) return
    setSaving(true); setConflicts([])
    try {
      const result = await researchOperationsService.approveSchedules(roundId)
      toast.success(result.message || 'Đã duyệt và gửi lịch chính thức.'); setRefresh(value => value + 1)
    } catch (approveError) { setConflicts(scheduleConflicts(approveError)); toast.error(getErrorMessage(approveError)) }
    finally { setSaving(false) }
  }
  const decide = async (request: ScheduleRequest, approveRequest: boolean) => {
    const note = reason[request.maYeuCau] || ''
    if (!approveRequest && !note.trim()) { toast.warning('Cần nhập lý do từ chối.'); return }
    if (!await toast.confirm(approveRequest ? 'Duyệt thay đổi và kiểm tra lại các ràng buộc?' : 'Từ chối yêu cầu và giữ lịch cũ?',
      { confirmLabel: approveRequest ? 'Duyệt' : 'Từ chối' })) return
    setSaving(true); setConflicts([])
    try {
      const result = await researchOperationsService.decideRequest(request.maYeuCau, approveRequest, note)
      setConflicts(result.errors || [])
      if (result.trangThai === 'TuChoi') {
        toast.warning(result.message || 'Yêu cầu bị từ chối; lịch cũ được giữ nguyên.')
      } else {
        toast.success(result.message || 'Đã duyệt thay đổi lịch.')
      }
      setRefresh(value => value + 1)
    } catch (decisionError) { setConflicts(scheduleConflicts(decisionError)); toast.error(getErrorMessage(decisionError)) }
    finally { setSaving(false) }
  }
  const assigned = useMemo(() => new Set(members.map(member => member.maGiangVien).filter(Boolean)), [members])
  const titleText = mode === 'committees' ? 'Thành lập Hội đồng' : mode === 'scheduling' ? 'Xếp lịch bảo vệ' : 'Ngoại lệ lịch bảo vệ'

  return <div className="space-y-5">
    <PageTitle title={titleText} description={mode === 'committees' ?
      'K09 · Thành lập, chỉnh sửa, xóa và kiểm tra mức sẵn sàng của Hội đồng.' :
      mode === 'scheduling' ? 'K10 · Ghép đề tài, Hội đồng, phòng và giờ; kiểm tra xung đột trước khi duyệt.' :
      'K11 · Xử lý yêu cầu đổi lịch đã công bố; luôn giữ lịch cũ khi từ chối hoặc vi phạm.'}
      onRefresh={() => setRefresh(value => value + 1)} busy={pending}/>
    <RoundFilter rounds={rounds} roundId={roundId} setRoundId={setRoundId}/>
    {(error || roundError) && <p role="alert" className="rounded-xl bg-rose-50 p-4 text-sm text-rose-800">{error || roundError}</p>}
    {conflicts.length > 0 && <div role="alert" className="rounded-xl border border-rose-200 bg-rose-50 p-4 text-sm text-rose-800">
      <p className="font-semibold">Thao tác chưa được áp dụng do vi phạm ràng buộc:</p>
      <ul className="mt-2 list-disc space-y-1 pl-5">{conflicts.map((conflict, index) =>
        <li key={`${conflict.loai}-${index}`}>[{conflict.loai}] {conflict.thongDiep}</li>)}</ul>
    </div>}

    {mode === 'committees' && <>
      <div className="grid gap-3 sm:grid-cols-3"><Metric label="Hội đồng" value={committees.length}/>
        <Metric label="Giảng viên khả dụng" value={lecturers.length}/>
        <Metric label="Đã sẵn sàng" value={committees.filter(committee =>
          readiness[committee.maHoiDong]?.ready || readiness[committee.maHoiDong]?.sanSang).length}/></div>
      <Callout>Đợt cần đúng 1 Chủ tịch, đúng 1 Thư ký và tổng cộng ít nhất {minimumMembers} thành viên
        (tối thiểu {Math.max(1, minimumMembers - 2)} Ủy viên).
        GVHD sẽ bị chặn khi Hội đồng được gán đề tài do người đó hướng dẫn.</Callout>
      <section className={card}><h2 className="text-lg font-bold">{editingCommittee === null ? 'Tạo Hội đồng mới' : `Sửa Hội đồng #${editingCommittee}`}</h2>
        <label className="mt-4 block max-w-xl text-sm font-medium">Tên Hội đồng<input value={title} onChange={event => setTitle(event.target.value)}
          maxLength={150} placeholder="Ví dụ: Hội đồng NCKH số 1" className={`${field} mt-1`}/></label>
        <div className="mt-4 space-y-3">{members.map((member, index) => <div key={index}
          className="flex flex-wrap items-end gap-3 rounded-xl border border-slate-100 bg-slate-50 p-3">
          <label className="min-w-48 flex-1 text-sm font-medium">Giảng viên {index + 1}
            <select className={`${field} mt-1`} value={member.maGiangVien} onChange={event => setMembers(old =>
              old.map((item, itemIndex) => itemIndex === index ? { ...item, maGiangVien: Number(event.target.value) } : item))}>
              <option value={0}>Chọn giảng viên</option>{lecturers.map(lecturer => <option key={lecturer.maNguoiDung}
                value={lecturer.maNguoiDung} disabled={assigned.has(lecturer.maNguoiDung) && member.maGiangVien !== lecturer.maNguoiDung}>
                {lecturer.hoTen} ({lecturer.maSo})</option>)}
            </select></label>
          <label className="min-w-36 text-sm font-medium">Vai trò<select className={`${field} mt-1`} value={member.loaiVaiTro}
            onChange={event => setMembers(old => old.map((item, itemIndex) =>
              itemIndex === index ? { ...item, loaiVaiTro: event.target.value } : item))}>
            <option value="ChuTich">Chủ tịch</option><option value="ThuKy">Thư ký</option><option value="UyVien">Ủy viên</option>
          </select></label>
          {index > 2 && <button className={secondary} onClick={() => setMembers(old => old.filter((_, i) => i !== index))}>Bỏ</button>}
        </div>)}</div>
        <div className="mt-4 flex flex-wrap gap-2"><button className={secondary} onClick={() =>
          setMembers(old => [...old, { maGiangVien: 0, loaiVaiTro: 'UyVien' }])}>+ Thêm Ủy viên</button>
          <button className={primary} disabled={saving || !roundId || !hasConfiguration} onClick={() => void saveCommittee()}>
            {editingCommittee === null ? 'Tạo Hội đồng nháp' : 'Lưu Hội đồng'}</button>
          {editingCommittee !== null && <button className={secondary} onClick={resetCommitteeForm}>Hủy sửa</button>}</div>
      </section>
      <section className={card}><h2 className="mb-3 text-lg font-semibold">Danh sách Hội đồng</h2>
        <div className="space-y-3">{committees.map(committee => {
          const committeeReadiness = readiness[committee.maHoiDong]
          const missing = missingRoles(committeeReadiness)
          const orderedMembers = [...committee.thanhVien].sort((a, b) =>
            (roleOrder[a.vaiTro] ?? 3) - (roleOrder[b.vaiTro] ?? 3))
          return <article key={committee.maHoiDong} className="rounded-xl border border-slate-200 p-4">
            <div className="flex flex-wrap items-center justify-between gap-2">
              <p className="font-semibold">{committee.tenHoiDong}</p>
              <span className={badge}>{committeeReadiness?.ready || committeeReadiness?.sanSang ? 'Sẵn sàng' : 'Chưa sẵn sàng'}</span>
            </div>
            <p className="mt-2 text-sm text-slate-600">{orderedMembers.map(member =>
              `${member.hoTen} (${roleText(member.vaiTro)})`).join(' · ')}</p>
            {missing.length > 0 && <p className="mt-2 text-sm font-medium text-amber-800">Vị trí còn thiếu: {missing.join(', ')}</p>}
            <div className="mt-3 flex gap-2"><button className={secondary} onClick={() => editCommittee(committee)}>Sửa</button>
              <button className={secondary} disabled={saving} onClick={() => void removeCommittee(committee)}>Xóa</button></div>
          </article>
        })}{!pending && !committees.length && <Empty text="Chưa có Hội đồng trong đợt này."/>}</div>
      </section>
    </>}

    {mode === 'scheduling' && <>
      <div className="grid gap-3 sm:grid-cols-4"><Metric label="Hội đồng" value={committees.length}/>
        <Metric label="Đề tài đủ điều kiện" value={candidates.length}/>
        <Metric label="Lịch dự kiến" value={schedules.filter(s => s.trangThaiLich === 'DuKien').length}/></div>
      <Callout>Hiện có {availability.length} khung giờ rảnh của giảng viên. Dùng bảng phòng ở trang Phòng & khung giờ.
        Mỗi lần lưu gửi số phiên bản; khi có sửa đồng thời bạn sẽ được yêu cầu tải lại.</Callout>
      <section className={card}><h2 className="mb-4 text-lg font-bold">Tạo bản xem trước lịch</h2>
        <div className="mb-4 flex flex-wrap items-center justify-between gap-3 rounded-xl bg-blue-50 p-4">
          <p className="text-sm text-blue-900">Tự động ghép Hội đồng, đề tài, phòng và khung giờ rảnh; các trường hợp chưa xếp được sẽ hiển thị bên trên.</p>
          <button className={primary} disabled={saving || !roundId || !candidates.length}
            onClick={() => void autoDraft()}>Tự động xếp lịch</button>
        </div>
        <div className="grid gap-4 md:grid-cols-2 xl:grid-cols-3">
          <label className="text-sm font-medium">Hội đồng<select className={`${field} mt-1`} value={selectedCommittee}
            onChange={event => setSelectedCommittee(Number(event.target.value))}><option value={0}>Chọn Hội đồng</option>
            {committees.map(committee => <option key={committee.maHoiDong} value={committee.maHoiDong}>{committee.tenHoiDong}</option>)}</select></label>
          <label className="text-sm font-medium">Đề tài đủ điều kiện<select className={`${field} mt-1`} value={selectedTopic}
            onChange={event => setSelectedTopic(Number(event.target.value))}><option value={0}>Chọn đề tài</option>
            {candidates.map(topic => <option key={topic.maDeTai} value={topic.maDeTai}>{topic.tenDeTai}</option>)}</select></label>
          <label className="text-sm font-medium">Phòng hoạt động<select className={`${field} mt-1`} value={roomId}
            onChange={event => setRoomId(Number(event.target.value))}><option value={0}>Chọn phòng</option>
            {rooms.filter(room => room.hoatDong).map(room => <option key={room.maPhong} value={room.maPhong}>{room.tenPhong}</option>)}</select></label>
          <label className="text-sm font-medium">Bắt đầu<input type="datetime-local" className={`${field} mt-1`}
            value={start} onChange={event => setStart(event.target.value)}/></label>
          <label className="text-sm font-medium">Kết thúc<input type="datetime-local" className={`${field} mt-1`}
            value={end} onChange={event => setEnd(event.target.value)}/></label>
        </div>
        <button className={`${primary} mt-4`} disabled={saving || !candidates.length} onClick={() => void submitDraft()}>Xem trước & lưu lịch</button>
      </section>
      <section className={`${card} overflow-x-auto`}><div className="mb-3 flex flex-wrap items-center justify-between gap-3">
        <h2 className="text-lg font-semibold">Bản xem trước và lịch đã duyệt</h2>
        <button className={primary} disabled={saving || conflicts.length > 0 || !schedules.some(s => s.trangThaiLich === 'DuKien')}
          onClick={() => void approve()}>Duyệt lịch cuối</button></div>
        <table className="w-full min-w-[980px]"><thead><tr className="border-b"><th className={th}>Đề tài / Hội đồng</th>
          <th className={th}>Phòng</th><th className={th}>Bắt đầu</th><th className={th}>Kết thúc</th><th className={th}>Trạng thái</th><th className={th}/></tr></thead>
          <tbody className="divide-y divide-slate-100">{schedules.map(schedule => {
            const edit = edits[schedule.maLich]
            return <tr key={schedule.maLich}><td className={td}><p className="font-medium">{schedule.tenDeTai}</p>
              <p className="text-xs text-slate-500">{schedule.tenHoiDong} · v{schedule.phienBan ?? 1}</p></td>
              <td className={td}>{edit ? <select className={field} value={edit.maPhong ?? 0} onChange={event => {
                const selected = rooms.find(room => room.maPhong === Number(event.target.value))
                setScheduleEdit(schedule.maLich, { maPhong: selected?.maPhong ?? null, phongBaoVe: selected?.tenPhong || '' })
              }}><option value={0}>Chọn phòng</option>{rooms.map(room => <option key={room.maPhong} value={room.maPhong}
                disabled={!room.hoatDong}>{room.tenPhong}{room.hoatDong ? '' : ' (ngừng dùng)'}</option>)}</select> : schedule.phongBaoVe}</td>
              <td className={td}>{edit ? <input className={field} type="datetime-local" value={edit.batDau}
                onChange={event => setScheduleEdit(schedule.maLich, { batDau: event.target.value })}/> : dateTime(schedule.thoiGianBatDau)}</td>
              <td className={td}>{edit ? <input className={field} type="datetime-local" value={edit.ketThuc}
                onChange={event => setScheduleEdit(schedule.maLich, { ketThuc: event.target.value })}/> : dateTime(schedule.thoiGianKetThuc)}</td>
              <td className={td}><span className={badge}>{schedule.trangThaiLich === 'DuKien' ? 'Dự kiến' :
                schedule.trangThaiLich === 'ChinhThuc' ? 'Chính thức' : schedule.trangThaiLich}</span></td>
              <td className={`${td} whitespace-nowrap`}>{schedule.trangThaiLich === 'DuKien' &&
                <div className="flex gap-2">{edit ? <>
                  <button className={primary} disabled={saving}
                    onClick={() => void saveSchedule(schedule.maLich)}>Lưu</button><button className={secondary}
                    onClick={() => setEdits(old => { const next = { ...old }; delete next[schedule.maLich]; return next })}>Hủy</button>
                </> : <button className={secondary} onClick={() => beginEdit(schedule)}>Chỉnh tay</button>}
                  <button className={secondary} disabled={saving}
                    onClick={() => void removeDraftSchedule(schedule)}>Xóa</button></div>}</td>
            </tr>
          })}</tbody></table>{!pending && !schedules.length && <Empty text="Chưa có lịch bảo vệ được ghi nhận."/>}
      </section>
      {failures.length > 0 && <section className={card}><h2 className="text-lg font-bold">Người chưa nhận thông báo</h2>
        <div className="mt-3 space-y-2">{failures.map(failure => <div key={failure.maThongBao}
          className="rounded-xl bg-rose-50 p-3 text-sm text-rose-800"><strong>{failure.hoTen}</strong> · {failure.tieuDe}
          · {failure.soLanThu} lần thử{failure.loiGui ? ` · ${failure.loiGui}` : ''}</div>)}</div></section>}
      <section className={card}>
        <div className="mb-3 flex flex-wrap items-center justify-between gap-3">
          <h2 className="text-lg font-bold">Lịch sử xếp lịch</h2>
          <div className="flex items-center gap-2 text-sm text-slate-600">
            <span>{history?.total ?? 0} bản ghi · Trang {history?.page ?? historyPage}/
              {history ? Math.max(1, Math.ceil(history.total / history.pageSize)) : 1}</span>
            <button className={secondary} disabled={historyPage <= 1}
              onClick={() => setHistoryPage(page => Math.max(1, page - 1))}>Trước</button>
            <button className={secondary} disabled={!history ||
              historyPage >= Math.max(1, Math.ceil(history.total / history.pageSize))}
              onClick={() => setHistoryPage(page => page + 1)}>Sau</button>
          </div>
        </div>
        <div className="max-h-[24rem] overflow-y-auto pr-2">
          <div className="space-y-2">{(history?.items ?? []).map(entry => {
            const isDraftDeletion = entry.hanhDong === 'XepLich.XoaDuKien'
            const details = isDraftDeletion ? entry.giaTriCu : entry.giaTriMoi
            return <div key={entry.maNhatKy} className="rounded-xl border border-slate-200 p-3 text-sm">
              <p><strong>{entry.hanhDong}</strong>
                {entry.maNguoiDung ? ` · người dùng #${entry.maNguoiDung}` : ''} · {dateTime(entry.thoiGian)}</p>
              {details && <p className="mt-1 break-all text-slate-600">
                {isDraftDeletion ? 'Lịch đã xóa: ' : ''}{details}</p>}
            </div>
          })}
            {history?.items?.length === 0 && <Empty text="Chưa có nhật ký xếp lịch."/>}
          </div>
        </div>
      </section>
    </>}

    {mode === 'exceptions' && <>
      <div className="grid gap-3 sm:grid-cols-3"><Metric label="Tổng yêu cầu" value={requests.length}/>
        <Metric label="Chờ duyệt" value={requests.filter(request => request.trangThai === 'ChoDuyet').length}/>
        <Metric label="Đã xử lý" value={requests.filter(request => request.trangThai !== 'ChoDuyet').length}/></div>
      <Callout>Chấp nhận chỉ được áp dụng khi backend không phát hiện xung đột. Nếu từ chối hoặc vi phạm, lịch cũ được giữ nguyên
        và thông báo phản hồi hiển thị cả với người yêu cầu.</Callout>
      <div className="space-y-3">{requests.map(request => <section key={request.maYeuCau} className={card}>
        <div className="flex flex-wrap justify-between gap-2"><p className="font-semibold">Yêu cầu #{request.maYeuCau} · Lịch #{request.maLichBaoVe}</p>
          <span className={badge}>{defenseRequestStatusLabel(request.trangThai)}</span></div>
        <p className="mt-1 text-sm text-slate-500">{request.hoTen} · {dateTime(request.ngayGui)}</p>
        <p className="mt-3 text-sm"><strong>Lý do:</strong> {request.lyDo}</p>
        <p className="mt-1 text-sm text-slate-600"><strong>Đề xuất:</strong> {scheduleProposal(request.noiDungDeXuat)}</p>
        {request.trangThai === 'ChoDuyet' && <div className="mt-4 space-y-3">
          <label className="block text-sm font-medium">Ghi chú / lý do từ chối<textarea className={`${field} mt-1`}
            value={reason[request.maYeuCau] || ''} rows={2} maxLength={2000}
            onChange={event => setReason(old => ({ ...old, [request.maYeuCau]: event.target.value }))}/></label>
          <div className="flex gap-2"><button className={primary} disabled={saving} onClick={() => void decide(request, true)}>Duyệt đổi lịch</button>
            <button className={secondary} disabled={saving} onClick={() => void decide(request, false)}>Từ chối</button></div>
        </div>}
        {request.ghiChuDuyet && <p className="mt-3 rounded-lg bg-slate-50 p-3 text-sm text-slate-700">
          Phản hồi Khoa: {request.ghiChuDuyet}</p>}
      </section>)}{!pending && !requests.length && <Empty text="Chưa có đề nghị đổi lịch nào trong đợt."/>}</div>
    </>}
  </div>
}
