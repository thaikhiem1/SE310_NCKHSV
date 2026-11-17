import { useCallback, useEffect, useMemo, useState } from 'react'
import { useAuthSession } from '../../hooks/useAuthSession'
import { danger, formatDate, panel, primary, secondary, warning } from '../../pages/groupResearch/shared'
import {
  COLUMNS, kanbanService, type KanbanBoard as Board, type KanbanMilestone, type KanbanSprint, type KanbanTask, type TaskColumn,
} from '../../services/kanbanService'
import { getErrorMessage } from '../../utils/getErrorMessage'
import { toast } from '../../utils/toast'
import { PhaseDialog, ReasonDialog, TaskDialog } from './KanbanForms'
import TaskDrawer from './TaskDrawer'

type Scope = { kind: 'sprint' | 'milestone' | 'loose' | 'all'; id: number }
const scopeValue = (s: Scope) => (s.kind === 'sprint' || s.kind === 'milestone' ? `${s.kind}:${s.id}` : s.kind)
const parseScope = (value: string): Scope => {
  const [kind, id] = value.split(':')
  return { kind: kind as Scope['kind'], id: Number(id ?? 0) }
}

const SPRINT_STATE: Record<KanbanSprint['trangThai'], { label: string; tone: string }> = {
  ChuaBatDau: { label: 'Chưa bắt đầu', tone: 'bg-slate-100 text-slate-700' },
  DangChay: { label: 'Đang chạy', tone: 'bg-emerald-100 text-emerald-800' },
  DaKetThuc: { label: 'Đã kết thúc', tone: 'bg-slate-200 text-slate-600' },
}

/** Hạn chót còn bao lâu, kèm màu theo mức khẩn. */
function dueInfo(iso: string | null, done: boolean) {
  if (!iso || done) return null
  const days = Math.ceil((Date.parse(iso) - Date.now()) / 86_400_000)
  if (days < 0) return { text: `Quá hạn ${-days} ngày`, tone: 'bg-rose-100 text-rose-800', overdue: true }
  if (days === 0) return { text: 'Hạn hôm nay', tone: 'bg-rose-100 text-rose-800', overdue: false }
  if (days <= 3) return { text: `Còn ${days} ngày`, tone: 'bg-amber-100 text-amber-800', overdue: false }
  return { text: `Còn ${days} ngày`, tone: 'bg-emerald-100 text-emerald-800', overdue: false }
}

function Progress({ percent, done, total }: { percent: number; done: number; total: number }) {
  return (
    <div className="flex items-center gap-3">
      <div className="h-2 flex-1 overflow-hidden rounded-full bg-slate-200" role="progressbar" aria-valuenow={percent} aria-valuemin={0} aria-valuemax={100}>
        <div className="h-full rounded-full bg-emerald-500" style={{ width: `${percent}%` }} />
      </div>
      <span className="whitespace-nowrap text-sm text-slate-600">{done}/{total} task · {percent}%</span>
    </div>
  )
}

/** Bảng Kanban của một đề tài. Dùng cho sinh viên (kéo thả, tạo task) và GVHD (duyệt, quản lý milestone). */
export default function KanbanBoard({ topicId, onChanged }: { topicId: number; onChanged?: () => void }) {
  const { user } = useAuthSession()
  const myId = user?.userId ?? 0
  const [board, setBoard] = useState<Board | null>(null)
  const [loading, setLoading] = useState(true)
  const [scope, setScope] = useState<Scope | null>(null)
  const [busy, setBusy] = useState(false)
  const [dragging, setDragging] = useState<KanbanTask | null>(null)
  const [overColumn, setOverColumn] = useState<TaskColumn | null>(null)
  const [openTaskId, setOpenTaskId] = useState<number | null>(null)
  const [taskDialog, setTaskDialog] = useState<{ task: KanbanTask | null; sprintId: number | null } | null>(null)
  const [phaseDialog, setPhaseDialog] = useState<{ kind: 'milestone' | 'sprint'; initial: KanbanMilestone | KanbanSprint | null } | null>(null)
  const [returning, setReturning] = useState<KanbanTask | null>(null)

  const apply = useCallback((next: Board) => {
    setBoard(next)
    onChanged?.()
  }, [onChanged])

  const load = useCallback(async () => {
    try { setBoard(await kanbanService.board(topicId)) }
    catch (e) { toast.error(getErrorMessage(e)) }
    finally { setLoading(false) }
  }, [topicId])
  useEffect(() => { setLoading(true); setScope(null); setBoard(null); void load() }, [load])

  // Phạm vi mặc định: sprint đang chạy, nếu không có thì sprint đầu chưa kết thúc, cuối cùng là tất cả.
  useEffect(() => {
    if (!board || scope) return
    const running = board.sprints.find(s => s.trangThai === 'DangChay') ?? board.sprints.find(s => s.trangThai === 'ChuaBatDau')
    setScope(running ? { kind: 'sprint', id: running.maGiaiDoan } : { kind: 'all', id: 0 })
  }, [board, scope])

  // Nếu phạm vi đang chọn đã bị xóa thì quay về tất cả.
  useEffect(() => {
    if (!board || !scope) return
    const gone = (scope.kind === 'sprint' && !board.sprints.some(s => s.maGiaiDoan === scope.id)) ||
      (scope.kind === 'milestone' && !board.milestones.some(m => m.maGiaiDoan === scope.id))
    if (gone) setScope({ kind: 'all', id: 0 })
  }, [board, scope])

  const visibleSprintIds = useMemo(() => {
    if (!board || !scope) return new Set<number>()
    const ids = board.sprints.filter(s =>
      scope.kind === 'all' ? true : scope.kind === 'sprint' ? s.maGiaiDoan === scope.id
        : scope.kind === 'milestone' ? s.maMilestone === scope.id : s.maMilestone === null).map(s => s.maGiaiDoan)
    return new Set(ids)
  }, [board, scope])

  const tasks = useMemo(() => (board?.tasks ?? []).filter(t => visibleSprintIds.has(t.maSprint)), [board, visibleSprintIds])
  const sprintMap = useMemo(() => new Map((board?.sprints ?? []).map(s => [s.maGiaiDoan, s])), [board])

  if (loading || !board) return <div className="space-y-3" aria-busy="true">{[1, 2].map(i => <div key={i} className="h-32 animate-pulse rounded-xl bg-slate-200/70" />)}</div>
  if (!board.bangMo) return <div className={`${panel} text-center text-base text-slate-600`}>{board.lyDoDong ?? 'Bảng Kanban chưa mở.'}</div>

  const currentSprint = scope?.kind === 'sprint' ? sprintMap.get(scope.id) ?? null : null
  const currentMilestone = scope?.kind === 'milestone' ? board.milestones.find(m => m.maGiaiDoan === scope.id) ?? null : null
  const done = tasks.filter(t => t.trangThai === 'HoanThanh').length
  const percent = tasks.length === 0 ? 0 : Math.round((done * 100) / tasks.length)
  const openTask = board.tasks.find(t => t.maCongViec === openTaskId) ?? null

  const run = async (action: () => Promise<Board>, success?: string) => {
    setBusy(true)
    try { apply(await action()); if (success) toast.success(success) }
    catch (e) { toast.error(getErrorMessage(e)); await load() }
    finally { setBusy(false) }
  }

  const doMove = (task: KanbanTask, to: TaskColumn, reason?: string) =>
    run(() => kanbanService.moveTask(task.maCongViec, to, reason))

  const requestMove = (task: KanbanTask, to: TaskColumn) => {
    if (!task.chuyenDuoc.includes(to)) return
    if (board.vaiTro === 'GVHD' && task.trangThai === 'ChoDuyet' && to === 'DangLam') { setReturning(task); return }
    void doMove(task, to)
  }

  const confirmThen = async (message: string, label: string, action: () => Promise<Board>, success: string, isDanger = false) => {
    if (await toast.confirm(message, { confirmLabel: label, danger: isDanger })) await run(action, success)
  }

  const defaultSprintId = currentSprint && currentSprint.trangThai !== 'DaKetThuc' ? currentSprint.maGiaiDoan
    : board.sprints.find(s => s.trangThai === 'DangChay')?.maGiaiDoan ?? null

  const columnTitle = (key: TaskColumn) => COLUMNS.find(c => c.key === key)!

  return (
    <div className="space-y-4">
      {/* Phạm vi xem và hành động */}
      <section className={panel} aria-label="Phạm vi xem">
        <div className="flex flex-wrap items-center gap-3">
          <label className="text-base font-medium">Phạm vi
            <select className="ml-2 rounded-lg border border-slate-300 bg-white px-3 py-2 text-base" value={scope ? scopeValue(scope) : 'all'}
              onChange={e => setScope(parseScope(e.target.value))}>
              <option value="all">Tất cả sprint</option>
              {board.milestones.map(m => (
                <optgroup key={m.maGiaiDoan} label={`Milestone: ${m.ten}`}>
                  <option value={`milestone:${m.maGiaiDoan}`}>Cả milestone ({m.soSprint} sprint)</option>
                  {board.sprints.filter(s => s.maMilestone === m.maGiaiDoan).map(s => (
                    <option key={s.maGiaiDoan} value={`sprint:${s.maGiaiDoan}`}>{s.ten}</option>
                  ))}
                </optgroup>
              ))}
              {board.sprints.some(s => s.maMilestone === null) && (
                <optgroup label="Sprint lẻ">
                  <option value="loose">Tất cả sprint lẻ</option>
                  {board.sprints.filter(s => s.maMilestone === null).map(s => <option key={s.maGiaiDoan} value={`sprint:${s.maGiaiDoan}`}>{s.ten}</option>)}
                </optgroup>
              )}
            </select>
          </label>
          <div className="ml-auto flex flex-wrap gap-2">
            {board.coTheQuanLySprint && <button className={secondary} onClick={() => setPhaseDialog({ kind: 'sprint', initial: null })}>+ Sprint</button>}
            {board.coTheQuanLyMilestone && <button className={secondary} onClick={() => setPhaseDialog({ kind: 'milestone', initial: null })}>+ Milestone</button>}
            {board.coTheTaoTask && (
              <button className={primary} disabled={board.sprints.every(s => s.trangThai === 'DaKetThuc')}
                onClick={() => setTaskDialog({ task: null, sprintId: defaultSprintId })}>+ Thêm thẻ</button>
            )}
          </div>
        </div>

        <div className="mt-3"><Progress percent={percent} done={done} total={tasks.length} /></div>

        {currentSprint && (
          <div className="mt-3 flex flex-wrap items-center gap-2 text-sm">
            <span className={`rounded-full px-2.5 py-0.5 font-medium ${SPRINT_STATE[currentSprint.trangThai].tone}`}>{SPRINT_STATE[currentSprint.trangThai].label}</span>
            <span className="text-slate-600">{formatDate(currentSprint.ngayBatDau)} – {formatDate(currentSprint.ngayKetThuc)}</span>
            {currentSprint.trangThai !== 'DaKetThuc' && (() => {
              const due = dueInfo(currentSprint.ngayKetThuc, false)
              return due && <span className={`rounded-full px-2.5 py-0.5 font-medium ${due.tone}`}>{due.text}</span>
            })()}
            {board.coTheQuanLySprint && (
              <span className="ml-auto flex flex-wrap gap-2">
                {currentSprint.trangThai === 'ChuaBatDau' && (
                  <button className={primary} disabled={busy}
                    onClick={() => void confirmThen(`Bắt đầu sprint "${currentSprint.ten}"? Từ lúc này mới kéo thả được các thẻ.`, 'Bắt đầu', () => kanbanService.startSprint(currentSprint.maGiaiDoan), 'Đã bắt đầu sprint.')}>Bắt đầu sprint</button>
                )}
                {currentSprint.trangThai === 'DangChay' && (
                  <button className={warning} disabled={busy}
                    onClick={() => void confirmThen(`Kết thúc sprint "${currentSprint.ten}"? Sprint đã kết thúc không sửa được nữa.`, 'Kết thúc', () => kanbanService.endSprint(currentSprint.maGiaiDoan), 'Đã kết thúc sprint.')}>Kết thúc sprint</button>
                )}
                {currentSprint.trangThai !== 'DaKetThuc' && <button className={secondary} onClick={() => setPhaseDialog({ kind: 'sprint', initial: currentSprint })}>Sửa</button>}
                {currentSprint.trangThai === 'ChuaBatDau' && (
                  <button className={danger} disabled={busy}
                    onClick={() => void confirmThen(`Xóa sprint "${currentSprint.ten}"?`, 'Xóa', () => kanbanService.deleteSprint(currentSprint.maGiaiDoan), 'Đã xóa sprint.', true)}>Xóa</button>
                )}
              </span>
            )}
          </div>
        )}
        {currentSprint?.trangThai === 'ChuaBatDau' && <p className="mt-2 text-sm text-slate-500">Sprint chưa bắt đầu nên chưa kéo thả được thẻ. Nhóm trưởng bấm "Bắt đầu sprint" để mở.</p>}
      </section>

      {/* Dải milestone */}
      {(board.milestones.length > 0) && (
        <section aria-label="Milestone" className="grid gap-3 sm:grid-cols-2 lg:grid-cols-3">
          {board.milestones.map(m => {
            const due = dueInfo(m.ngayKetThuc, m.trangThai === 'DaChot')
            const selected = scope?.kind === 'milestone' && scope.id === m.maGiaiDoan
            return (
              <div key={m.maGiaiDoan} className={`rounded-xl border p-4 ${selected ? 'border-primary bg-primary-soft/40' : 'border-slate-200 bg-white'}`}>
                <button type="button" className="w-full text-left" onClick={() => setScope({ kind: 'milestone', id: m.maGiaiDoan })}>
                  <p className="flex flex-wrap items-center gap-2 font-semibold">
                    {m.ten}
                    {m.trangThai === 'DaChot' && <span className="rounded-full bg-slate-200 px-2 py-0.5 text-xs font-medium">Đã chốt</span>}
                    {due && <span className={`rounded-full px-2 py-0.5 text-xs font-medium ${due.tone}`}>{due.text}</span>}
                  </p>
                  <p className="text-sm text-slate-500">{formatDate(m.ngayBatDau)} – {formatDate(m.ngayKetThuc)} · {m.soSprint} sprint</p>
                  <div className="mt-2"><Progress percent={m.tienDo} done={m.taskXong} total={m.tongTask} /></div>
                </button>
                {board.coTheQuanLyMilestone && m.trangThai === 'Mo' && (
                  <div className="mt-3 flex flex-wrap gap-2">
                    <button className={secondary} onClick={() => setPhaseDialog({ kind: 'milestone', initial: m })}>Sửa</button>
                    <button className={primary} disabled={busy}
                      onClick={() => void confirmThen(`Chốt milestone "${m.ten}"? Không thể hoàn tác.`, 'Chốt', () => kanbanService.closeMilestone(m.maGiaiDoan), 'Đã chốt milestone.')}>Chốt</button>
                    <button className={danger} disabled={busy}
                      onClick={() => void confirmThen(`Xóa milestone "${m.ten}"?`, 'Xóa', () => kanbanService.deleteMilestone(m.maGiaiDoan), 'Đã xóa milestone.', true)}>Xóa</button>
                  </div>
                )}
              </div>
            )
          })}
        </section>
      )}

      {board.sprints.length === 0 && (
        <div className={`${panel} text-center text-base text-slate-600`}>
          Chưa có sprint nào. {board.coTheQuanLySprint ? 'Bấm "+ Sprint" để tạo sprint đầu tiên.' : 'Nhóm trưởng sẽ tạo sprint đầu tiên.'}
        </div>
      )}

      {/* Bốn cột */}
      <section aria-label="Bảng Kanban" className="grid gap-3 md:grid-cols-2 xl:grid-cols-4">
        {COLUMNS.map(col => {
          const items = tasks.filter(t => t.trangThai === col.key)
          const droppable = dragging?.chuyenDuoc.includes(col.key) ?? false
          return (
            <div key={col.key}
              onDragOver={e => { if (droppable) { e.preventDefault(); setOverColumn(col.key) } }}
              onDragLeave={() => setOverColumn(current => (current === col.key ? null : current))}
              onDrop={e => { e.preventDefault(); setOverColumn(null); if (dragging) requestMove(dragging, col.key); setDragging(null) }}
              className={`min-h-40 rounded-xl border-2 p-3 transition-colors ${col.tone} ${
                dragging ? (droppable ? (overColumn === col.key ? 'border-emerald-500' : 'border-emerald-200') : 'border-transparent opacity-60') : 'border-transparent'}`}>
              <h3 className="mb-3 flex items-center justify-between font-semibold">{col.label}<span className="rounded-full bg-white px-2 py-0.5 text-sm">{items.length}</span></h3>
              <ul className="space-y-2">
                {items.map(task => {
                  const due = dueInfo(task.hanChot, task.trangThai === 'HoanThanh')
                  const mine = task.maNguoiNhan === myId
                  return (
                    <li key={task.maCongViec} draggable={task.chuyenDuoc.length > 0 && !busy}
                      onDragStart={e => { e.dataTransfer.setData('text/plain', String(task.maCongViec)); setDragging(task) }}
                      onDragEnd={() => { setDragging(null); setOverColumn(null) }}
                      className={`rounded-lg border bg-white p-3 shadow-sm ${due?.overdue ? 'border-rose-300' : mine ? 'border-primary/40' : 'border-slate-200'} ${
                        task.chuyenDuoc.length > 0 ? 'cursor-grab' : ''}`}>
                      <button type="button" className="block w-full text-left" onClick={() => setOpenTaskId(task.maCongViec)}>
                        <p className="font-medium leading-snug">{task.tieuDe}</p>
                        <p className="mt-2 flex flex-wrap items-center gap-2 text-sm text-slate-600">
                          {task.nguoiNhan
                            ? <span className="flex items-center gap-1"><span aria-hidden className="flex size-6 items-center justify-center rounded-full bg-primary-soft text-xs font-bold text-primary-dark">{task.nguoiNhan.trim().split(' ').pop()?.[0]}</span>{task.nguoiNhan}</span>
                            : <span className="text-slate-400">Chưa giao</span>}
                          {due && <span className={`rounded-full px-2 py-0.5 text-xs font-medium ${due.tone}`}>{due.text}</span>}
                          {task.soBinhLuan > 0 && <span>💬 {task.soBinhLuan}</span>}
                        </p>
                        {board.milestones.length + board.sprints.length > 0 && scope && scope.kind !== 'sprint' && (
                          <p className="mt-1 text-xs text-slate-500">{sprintMap.get(task.maSprint)?.ten}</p>
                        )}
                      </button>
                      {task.chuyenDuoc.length > 0 && (
                        <label className="mt-2 block text-sm">
                          <span className="sr-only">Chuyển task sang cột khác</span>
                          <select className="w-full rounded-lg border border-slate-300 bg-white px-2 py-1.5 text-sm" value="" disabled={busy}
                            onChange={e => requestMove(task, e.target.value as TaskColumn)}>
                            <option value="">Chuyển sang...</option>
                            {task.chuyenDuoc.map(to => <option key={to} value={to}>{columnTitle(to).label}</option>)}
                          </select>
                        </label>
                      )}
                    </li>
                  )
                })}
              </ul>
              {items.length === 0 && <p className="py-4 text-center text-sm text-slate-500">Trống</p>}
            </div>
          )
        })}
      </section>
      {currentMilestone && currentMilestone.soSprint === 0 && <p className="text-sm text-slate-500">Milestone này chưa có sprint con.</p>}

      <TaskDrawer board={board} task={openTask} onClose={() => setOpenTaskId(null)}
        onEdit={task => { setOpenTaskId(null); setTaskDialog({ task, sprintId: task.maSprint }) }}
        onDelete={task => { setOpenTaskId(null); void confirmThen(`Xóa task "${task.tieuDe}"?`, 'Xóa', () => kanbanService.deleteTask(task.maCongViec), 'Đã xóa task.', true) }}
        onChanged={() => void load()} />

      {taskDialog && (
        <TaskDialog key={taskDialog.task?.maCongViec ?? 'new'} open task={taskDialog.task} sprints={board.sprints}
          defaultSprintId={taskDialog.sprintId} members={board.thanhVien} myId={myId} canAssignOthers={board.coTheGiaoNguoiKhac}
          onClose={() => setTaskDialog(null)}
          onSubmit={async (sprintId, input) => {
            apply(taskDialog.task ? await kanbanService.updateTask(taskDialog.task.maCongViec, input) : await kanbanService.createTask(sprintId, input))
            toast.success(taskDialog.task ? 'Đã lưu task.' : 'Đã thêm task.')
          }} />
      )}

      {phaseDialog && (
        <PhaseDialog key={`${phaseDialog.kind}-${phaseDialog.initial?.maGiaiDoan ?? 'new'}`} open kind={phaseDialog.kind}
          initial={phaseDialog.initial} milestones={board.milestones} onClose={() => setPhaseDialog(null)}
          onSubmit={async input => {
            const { maMilestone, ...plain } = input
            const initial = phaseDialog.initial
            if (phaseDialog.kind === 'milestone') {
              apply(initial ? await kanbanService.updateMilestone(initial.maGiaiDoan, plain) : await kanbanService.createMilestone(topicId, plain))
            } else {
              apply(initial ? await kanbanService.updateSprint(initial.maGiaiDoan, input) : await kanbanService.createSprint(topicId, { ...plain, maMilestone }))
            }
            toast.success('Đã lưu.')
          }} />
      )}

      {returning && (
        <ReasonDialog open title="Trả task về" label="Lý do trả về" confirmLabel="Trả về" onClose={() => setReturning(null)}
          onSubmit={async reason => { apply(await kanbanService.moveTask(returning.maCongViec, 'DangLam', reason)); toast.success('Đã trả task về.') }} />
      )}
    </div>
  )
}
