import { useState, type FormEvent } from 'react'
import Modal from '../common/Modal'
import { localInputValue, toIso } from '../../pages/registrations/uiHelpers'
import { field, primary, secondary } from '../../pages/groupResearch/shared'
import type { KanbanMember, KanbanMilestone, KanbanSprint, KanbanTask, SprintInput, TaskInput } from '../../services/kanbanService'
import { getErrorMessage } from '../../utils/getErrorMessage'

function Actions({ busy, label, onCancel }: { busy: boolean; label: string; onCancel: () => void }) {
  return (
    <div className="mt-5 flex justify-end gap-2">
      <button type="button" className={secondary} onClick={onCancel}>Hủy</button>
      <button type="submit" className={primary} disabled={busy}>{busy ? 'Đang lưu...' : label}</button>
    </div>
  )
}

function ErrorLine({ message }: { message: string }) {
  return message ? <p role="alert" className="mt-3 rounded-lg bg-rose-50 px-3 py-2 text-base text-rose-700">{message}</p> : null
}

/** Tạo hoặc sửa milestone (không có ô milestone cha) hoặc sprint (có ô chọn milestone cha, có thể để trống: sprint lẻ). */
export function PhaseDialog({ open, kind, initial, defaultParent = null, milestones, onClose, onSubmit }: {
  open: boolean
  kind: 'milestone' | 'sprint'
  initial: KanbanMilestone | KanbanSprint | null
  /** Milestone cha chọn sẵn khi tạo sprint từ một milestone. */
  defaultParent?: number | null
  milestones: KanbanMilestone[]
  onClose: () => void
  onSubmit: (input: SprintInput) => Promise<void>
}) {
  const [name, setName] = useState(initial?.ten ?? '')
  const [start, setStart] = useState(localInputValue(initial?.ngayBatDau ?? null))
  const [end, setEnd] = useState(localInputValue(initial?.ngayKetThuc ?? null))
  const [parent, setParent] = useState<string>(initial && 'maMilestone' in initial && initial.maMilestone ? String(initial.maMilestone)
    : !initial && defaultParent ? String(defaultParent) : '')
  const [busy, setBusy] = useState(false)
  const [error, setError] = useState('')

  const submit = async (event: FormEvent) => {
    event.preventDefault()
    setBusy(true); setError('')
    try {
      await onSubmit({ ten: name, ngayBatDau: toIso(start), ngayKetThuc: toIso(end), maMilestone: parent ? Number(parent) : null })
      onClose()
    } catch (e) { setError(getErrorMessage(e)) }
    finally { setBusy(false) }
  }

  const noun = kind === 'milestone' ? 'milestone' : 'sprint'
  return (
    <Modal open={open} title={`${initial ? 'Sửa' : 'Tạo'} ${noun}`} onClose={onClose}>
      <form onSubmit={submit}>
        <label className="block text-base font-medium">Tên {noun}
          <input className={field} value={name} maxLength={150} required onChange={e => setName(e.target.value)} />
        </label>
        <div className="mt-3 grid gap-3 sm:grid-cols-2">
          <label className="block text-base font-medium">Bắt đầu
            <input type="datetime-local" className={field} value={start} required onChange={e => setStart(e.target.value)} />
          </label>
          <label className="block text-base font-medium">Kết thúc
            <input type="datetime-local" className={field} value={end} required onChange={e => setEnd(e.target.value)} />
          </label>
        </div>
        {kind === 'sprint' && (
          <label className="mt-3 block text-base font-medium">Milestone cha
            <select className={field} value={parent} onChange={e => setParent(e.target.value)}>
              <option value="">Không thuộc milestone nào (sprint lẻ)</option>
              {milestones.filter(m => m.trangThai === 'Mo').map(m => <option key={m.maGiaiDoan} value={m.maGiaiDoan}>{m.ten}</option>)}
            </select>
            <span className="mt-1 block text-sm font-normal text-slate-500">Sprint phải nằm trong khoảng ngày của milestone đã chọn.</span>
          </label>
        )}
        <ErrorLine message={error} />
        <Actions busy={busy} label={initial ? 'Lưu' : 'Tạo'} onCancel={onClose} />
      </form>
    </Modal>
  )
}

/** Tạo hoặc sửa task. Khi tạo có ô chọn sprint; người nhận lấy từ thành viên nhóm. */
export function TaskDialog({ open, task, sprints, defaultSprintId, members, myId, canAssignOthers, onClose, onSubmit }: {
  open: boolean
  task: KanbanTask | null
  sprints: KanbanSprint[]
  defaultSprintId: number | null
  members: KanbanMember[]
  myId: number
  canAssignOthers: boolean
  onClose: () => void
  onSubmit: (sprintId: number, input: TaskInput) => Promise<void>
}) {
  const [title, setTitle] = useState(task?.tieuDe ?? '')
  const [description, setDescription] = useState(task?.moTa ?? '')
  const [sprintId, setSprintId] = useState<number | ''>(task?.maSprint ?? defaultSprintId ?? '')
  const [assignee, setAssignee] = useState<string>(task?.maNguoiNhan ? String(task.maNguoiNhan) : '')
  const [due, setDue] = useState(localInputValue(task?.hanChot ?? null))
  const [busy, setBusy] = useState(false)
  const [error, setError] = useState('')

  // Thành viên thường chỉ giao cho mình, giữ nguyên người nhận hiện tại hoặc để trống.
  const choices = canAssignOthers ? members : members.filter(m => m.maNguoiDung === myId || m.maNguoiDung === task?.maNguoiNhan)

  const submit = async (event: FormEvent) => {
    event.preventDefault()
    if (sprintId === '') { setError('Cần chọn sprint.'); return }
    setBusy(true); setError('')
    try {
      await onSubmit(sprintId, { tieuDe: title, moTa: description, maNguoiNhan: assignee ? Number(assignee) : null, hanChot: due ? toIso(due) : null })
      onClose()
    } catch (e) { setError(getErrorMessage(e)) }
    finally { setBusy(false) }
  }

  return (
    <Modal open={open} title={task ? 'Sửa task' : 'Thêm task'} onClose={onClose}>
      <form onSubmit={submit}>
        <label className="block text-base font-medium">Tiêu đề
          <input className={field} value={title} maxLength={250} required onChange={e => setTitle(e.target.value)} />
        </label>
        <label className="mt-3 block text-base font-medium">Mô tả <span className="font-normal text-slate-500">(không bắt buộc)</span>
          <textarea className={field} rows={4} value={description} maxLength={4000} onChange={e => setDescription(e.target.value)} />
        </label>
        {!task && (
          <label className="mt-3 block text-base font-medium">Sprint
            <select className={field} value={sprintId} required onChange={e => setSprintId(e.target.value ? Number(e.target.value) : '')}>
              <option value="">Chọn sprint</option>
              {sprints.filter(s => s.trangThai !== 'DaKetThuc').map(s => <option key={s.maGiaiDoan} value={s.maGiaiDoan}>{s.ten}</option>)}
            </select>
          </label>
        )}
        <div className="mt-3 grid gap-3 sm:grid-cols-2">
          <label className="block text-base font-medium">Người nhận
            <select className={field} value={assignee} onChange={e => setAssignee(e.target.value)}>
              <option value="">Chưa giao</option>
              {choices.map(m => <option key={m.maNguoiDung} value={m.maNguoiDung}>{m.hoTen} ({m.maSo})</option>)}
            </select>
          </label>
          <label className="block text-base font-medium">Hạn chót
            <input type="datetime-local" className={field} value={due} onChange={e => setDue(e.target.value)} />
          </label>
        </div>
        <ErrorLine message={error} />
        <Actions busy={busy} label={task ? 'Lưu' : 'Thêm'} onCancel={onClose} />
      </form>
    </Modal>
  )
}

/**
 * Kết thúc sprint đang chạy. Còn task chưa xong thì chọn sprint nhận (chưa kết thúc) hoặc để lại trong sprint cũ.
 * Hệ thống ghi tiến độ sprint vào nhật ký và báo cho GVHD.
 */
export function EndSprintDialog({ open, sprint, unfinished, candidates, onClose, onSubmit }: {
  open: boolean
  sprint: KanbanSprint
  /** Số task chưa hoàn thành trong sprint. */
  unfinished: number
  /** Sprint nhận được task: cùng đề tài, chưa kết thúc, khác sprint đang kết thúc. */
  candidates: KanbanSprint[]
  onClose: () => void
  onSubmit: (nextSprintId: number | null) => Promise<void>
}) {
  // Mặc định là sprint chưa bắt đầu đầu tiên tính từ ngày kết thúc của sprint này (sprint "kế tiếp"), không có thì sprint đầu danh sách.
  const next = candidates.find(s => s.trangThai === 'ChuaBatDau' && Date.parse(s.ngayBatDau) >= Date.parse(sprint.ngayKetThuc)) ?? candidates[0]
  const [target, setTarget] = useState(next ? String(next.maGiaiDoan) : '')
  const [busy, setBusy] = useState(false)
  const [error, setError] = useState('')
  const submit = async (event: FormEvent) => {
    event.preventDefault()
    setBusy(true); setError('')
    try { await onSubmit(unfinished > 0 && target ? Number(target) : null); onClose() }
    catch (e) { setError(getErrorMessage(e)) }
    finally { setBusy(false) }
  }
  const percent = sprint.tongTask === 0 ? 0 : Math.round((sprint.taskXong * 100) / sprint.tongTask)
  return (
    <Modal open={open} title={`Kết thúc sprint "${sprint.ten}"`} onClose={onClose}>
      <form onSubmit={submit} className="space-y-3 text-base">
        <p>Kết quả sprint: <strong>{sprint.taskXong}/{sprint.tongTask}</strong> task hoàn thành ({percent}%). Kết quả này được gửi cho GVHD.</p>
        {unfinished > 0 ? (
          candidates.length > 0 ? (
            <label className="block font-medium">Chuyển {unfinished} task chưa xong sang
              <select className={field} value={target} onChange={e => setTarget(e.target.value)}>
                {candidates.map(s => <option key={s.maGiaiDoan} value={s.maGiaiDoan}>{s.ten}</option>)}
                <option value="">Không chuyển, để lại trong sprint đã kết thúc</option>
              </select>
            </label>
          ) : (
            <p className="rounded-lg bg-amber-50 px-3 py-2 text-amber-900">
              Còn {unfinished} task chưa xong nhưng chưa có sprint nào khác để nhận. Các task này sẽ nằm lại trong sprint đã kết thúc
              (không chuyển cột được nữa). Hãy tạo sprint tiếp theo trước nếu muốn chuyển.
            </p>
          )
        ) : <p className="text-emerald-700">Mọi task trong sprint đã hoàn thành.</p>}
        <p className="text-sm text-slate-600">Sprint đã kết thúc không sửa được nữa.</p>
        <ErrorLine message={error} />
        <Actions busy={busy} label="Kết thúc sprint" onCancel={onClose} />
      </form>
    </Modal>
  )
}

/** Hộp nhập lý do bắt buộc (GVHD trả task về, ẩn bình luận). */
export function ReasonDialog({ open, title, label, confirmLabel, onClose, onSubmit }: {
  open: boolean; title: string; label: string; confirmLabel: string
  onClose: () => void; onSubmit: (reason: string) => Promise<void>
}) {
  const [reason, setReason] = useState('')
  const [busy, setBusy] = useState(false)
  const [error, setError] = useState('')
  const submit = async (event: FormEvent) => {
    event.preventDefault()
    if (!reason.trim()) { setError('Cần nhập lý do.'); return }
    setBusy(true); setError('')
    try { await onSubmit(reason.trim()); setReason(''); onClose() }
    catch (e) { setError(getErrorMessage(e)) }
    finally { setBusy(false) }
  }
  return (
    <Modal open={open} title={title} onClose={onClose}>
      <form onSubmit={submit}>
        <label className="block text-base font-medium">{label} <span className="text-rose-600">(bắt buộc)</span>
          <textarea className={field} rows={4} maxLength={2000} value={reason} onChange={e => setReason(e.target.value)} />
        </label>
        <ErrorLine message={error} />
        <Actions busy={busy} label={confirmLabel} onCancel={onClose} />
      </form>
    </Modal>
  )
}
