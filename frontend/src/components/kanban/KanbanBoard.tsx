import { useCallback, useEffect, useMemo, useState } from 'react'
import { useAuthSession } from '../../hooks/useAuthSession'
import { formatDate, primary, secondary } from '../../pages/groupResearch/shared'
import {
  COLUMNS, kanbanService, type KanbanBoard as Board, type KanbanMilestone, type KanbanSprint, type KanbanTask, type TaskColumn,
} from '../../services/kanbanService'
import { getErrorMessage } from '../../utils/getErrorMessage'
import { toast } from '../../utils/toast'
import { EndSprintDialog, PhaseDialog, ReasonDialog, TaskDialog } from './KanbanForms'
import TaskDrawer from './TaskDrawer'

type Scope = { kind: 'sprint' | 'milestone' | 'loose' | 'all'; id: number }

const SPRINT_STATE: Record<KanbanSprint['trangThai'], { label: string; chip: string; dot: string }> = {
  ChuaBatDau: { label: 'Chưa bắt đầu', chip: 'bg-slate-200 text-slate-800', dot: 'border-2 border-slate-400 bg-white' },
  DangChay: { label: 'Đang chạy', chip: 'bg-emerald-600 text-white', dot: 'bg-emerald-500 ring-4 ring-emerald-100' },
  DaKetThuc: { label: 'Đã kết thúc', chip: 'bg-slate-700 text-white', dot: 'bg-slate-600' },
}

/** Màu từng cột: dải trên, chấm và viền trái của thẻ. */
const COLUMN_STYLE: Record<TaskColumn, { bar: string; dot: string; stripe: string; badge: string }> = {
  CanLam: { bar: 'bg-slate-500', dot: 'bg-slate-500', stripe: 'border-l-slate-500', badge: 'bg-slate-200 text-slate-800' },
  DangLam: { bar: 'bg-blue-600', dot: 'bg-blue-600', stripe: 'border-l-blue-600', badge: 'bg-blue-100 text-blue-800' },
  ChoDuyet: { bar: 'bg-amber-500', dot: 'bg-amber-500', stripe: 'border-l-amber-500', badge: 'bg-amber-100 text-amber-900' },
  HoanThanh: { bar: 'bg-emerald-600', dot: 'bg-emerald-600', stripe: 'border-l-emerald-600', badge: 'bg-emerald-100 text-emerald-800' },
}

const AVATAR_COLORS = ['bg-blue-600', 'bg-emerald-600', 'bg-violet-600', 'bg-rose-600', 'bg-amber-600', 'bg-cyan-700', 'bg-fuchsia-600']

const shortDate = (iso: string) => new Date(iso).toLocaleDateString('vi-VN', { day: '2-digit', month: '2-digit' })

/** Hạn chót còn bao lâu, kèm màu theo mức khẩn. */
function dueInfo(iso: string | null, done: boolean) {
  if (!iso || done) return null
  const days = Math.ceil((Date.parse(iso) - Date.now()) / 86_400_000)
  if (days < 0) return { text: `Quá hạn ${-days} ngày`, tone: 'bg-rose-600 text-white', overdue: true }
  if (days === 0) return { text: 'Hạn hôm nay', tone: 'bg-rose-100 text-rose-800', overdue: false }
  if (days <= 3) return { text: `Còn ${days} ngày`, tone: 'bg-amber-100 text-amber-900', overdue: false }
  return { text: `Còn ${days} ngày`, tone: 'bg-emerald-100 text-emerald-800', overdue: false }
}

function Avatar({ name, id, size = 'size-7' }: { name: string; id: number | null; size?: string }) {
  const initial = name.trim().split(' ').pop()?.[0]?.toUpperCase() ?? '?'
  return (
    <span aria-hidden className={`flex ${size} shrink-0 items-center justify-center rounded-full text-xs font-bold text-white ${AVATAR_COLORS[(id ?? 0) % AVATAR_COLORS.length]}`}>
      {initial}
    </span>
  )
}

function Bar({ percent, thick = false }: { percent: number; thick?: boolean }) {
  return (
    <div className={`${thick ? 'h-3' : 'h-2'} overflow-hidden rounded-full bg-slate-200`} role="progressbar" aria-valuenow={percent} aria-valuemin={0} aria-valuemax={100}>
      <div className="h-full rounded-full bg-gradient-to-r from-emerald-500 to-emerald-600 transition-all" style={{ width: `${percent}%` }} />
    </div>
  )
}

/**
 * Bảng Kanban của một đề tài. Dùng cho sinh viên (kéo thả, tạo task, chủ nhiệm duyệt hoàn thành), GVHD (duyệt hoặc trả về,
 * quản lý milestone) và Khoa (xem, bình luận). Đề tài đã qua giai đoạn thực hiện thì bảng chỉ còn xem.
 */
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
  const [phaseDialog, setPhaseDialog] = useState<{ kind: 'milestone' | 'sprint'; initial: KanbanMilestone | KanbanSprint | null; parent: number | null } | null>(null)
  const [returning, setReturning] = useState<KanbanTask | null>(null)
  const [endingSprint, setEndingSprint] = useState<KanbanSprint | null>(null)

  const apply = useCallback((next: Board) => { setBoard(next); onChanged?.() }, [onChanged])

  const load = useCallback(async () => {
    try { setBoard(await kanbanService.board(topicId)) }
    catch (e) { toast.error(getErrorMessage(e)) }
    finally { setLoading(false) }
  }, [topicId])
  useEffect(() => { setLoading(true); setScope(null); setBoard(null); void load() }, [load])

  // Phạm vi mặc định: sprint đang chạy, nếu không có thì sprint đầu chưa bắt đầu, cuối cùng là tất cả.
  useEffect(() => {
    if (!board || scope) return
    const pick = board.sprints.find(s => s.trangThai === 'DangChay') ?? board.sprints.find(s => s.trangThai === 'ChuaBatDau')
    setScope(pick ? { kind: 'sprint', id: pick.maGiaiDoan } : { kind: 'all', id: 0 })
  }, [board, scope])

  // Phạm vi đang chọn đã bị xóa thì quay về tất cả.
  useEffect(() => {
    if (!board || !scope) return
    const gone = (scope.kind === 'sprint' && !board.sprints.some(s => s.maGiaiDoan === scope.id)) ||
      (scope.kind === 'milestone' && !board.milestones.some(m => m.maGiaiDoan === scope.id))
    if (gone) setScope({ kind: 'all', id: 0 })
  }, [board, scope])

  const visibleSprintIds = useMemo(() => {
    if (!board || !scope) return new Set<number>()
    return new Set(board.sprints.filter(s =>
      scope.kind === 'all' ? true : scope.kind === 'sprint' ? s.maGiaiDoan === scope.id
        : scope.kind === 'milestone' ? s.maMilestone === scope.id : s.maMilestone === null).map(s => s.maGiaiDoan))
  }, [board, scope])

  const tasks = useMemo(() => (board?.tasks ?? []).filter(t => visibleSprintIds.has(t.maSprint)), [board, visibleSprintIds])
  const sprintMap = useMemo(() => new Map((board?.sprints ?? []).map(s => [s.maGiaiDoan, s])), [board])

  if (loading || !board) return <div className="space-y-3" aria-busy="true">{[1, 2].map(i => <div key={i} className="h-32 animate-pulse rounded-2xl bg-slate-200" />)}</div>
  // Chưa từng mở (đề tài chưa thực hiện) thì chỉ báo lý do; đã có dữ liệu thì vẫn hiện bảng ở chế độ chỉ xem.
  const hasData = board.sprints.length > 0 || board.milestones.length > 0
  if (!board.bangMo && !hasData) return <div className="rounded-2xl border border-slate-300 bg-white p-6 text-center text-base text-slate-700 shadow-sm">{board.lyDoDong ?? 'Bảng Kanban chưa mở.'}</div>

  const currentSprint = scope?.kind === 'sprint' ? sprintMap.get(scope.id) ?? null : null
  const currentMilestone = scope?.kind === 'milestone' ? board.milestones.find(m => m.maGiaiDoan === scope.id) ?? null : null
  const parentOfSprint = currentSprint?.maMilestone ? board.milestones.find(m => m.maGiaiDoan === currentSprint.maMilestone) ?? null : null
  const done = tasks.filter(t => t.trangThai === 'HoanThanh').length
  const percent = tasks.length === 0 ? 0 : Math.round((done * 100) / tasks.length)
  const openTask = board.tasks.find(t => t.maCongViec === openTaskId) ?? null
  const totalDone = board.tasks.filter(t => t.trangThai === 'HoanThanh').length
  const totalPercent = board.tasks.length === 0 ? 0 : Math.round((totalDone * 100) / board.tasks.length)
  const looseSprints = board.sprints.filter(s => s.maMilestone === null)

  const scopeTitle = currentSprint ? currentSprint.ten : currentMilestone ? `Milestone: ${currentMilestone.ten}`
    : scope?.kind === 'loose' ? 'Sprint lẻ' : 'Tất cả công việc'

  const run = async (action: () => Promise<Board>, success?: string) => {
    setBusy(true)
    try { apply(await action()); if (success) toast.success(success) }
    catch (e) { toast.error(getErrorMessage(e)); await load() }
    finally { setBusy(false) }
  }
  const confirmThen = async (message: string, label: string, action: () => Promise<Board>, success: string, isDanger = false) => {
    if (await toast.confirm(message, { confirmLabel: label, danger: isDanger })) await run(action, success)
  }
  const requestMove = (task: KanbanTask, to: TaskColumn) => {
    if (!task.chuyenDuoc.includes(to)) return
    if (board.vaiTro === 'GVHD' && task.trangThai === 'ChoDuyet' && to === 'DangLam') { setReturning(task); return }
    void run(() => kanbanService.moveTask(task.maCongViec, to))
  }
  const defaultSprintId = currentSprint && currentSprint.trangThai !== 'DaKetThuc' ? currentSprint.maGiaiDoan
    : board.sprints.find(s => s.trangThai === 'DangChay')?.maGiaiDoan ?? null
  const canAddTask = board.coTheTaoTask && board.sprints.some(s => s.trangThai !== 'DaKetThuc')

  // ----- Lộ trình bên trái: milestone và sprint con hiển thị sẵn, bấm để chọn -----
  const sprintRow = (s: KanbanSprint) => {
    const selected = scope?.kind === 'sprint' && scope.id === s.maGiaiDoan
    const st = SPRINT_STATE[s.trangThai]
    return (
      <li key={s.maGiaiDoan}>
        <button type="button" aria-current={selected} onClick={() => setScope({ kind: 'sprint', id: s.maGiaiDoan })}
          className={`group flex w-full items-center gap-3 rounded-lg px-3 py-2 text-left transition-colors ${selected ? 'bg-primary text-white shadow-sm' : 'hover:bg-slate-100'}`}>
          <span aria-hidden className={`size-3 shrink-0 rounded-full ${st.dot} ${selected ? 'ring-white/40' : ''}`} />
          <span className="min-w-0 flex-1">
            <span className="block truncate font-medium">{s.ten}</span>
            <span className={`block text-xs ${selected ? 'text-white/80' : 'text-slate-500'}`}>{shortDate(s.ngayBatDau)} – {shortDate(s.ngayKetThuc)} · {st.label}</span>
          </span>
          <span className={`whitespace-nowrap rounded-full px-2 py-0.5 text-xs font-semibold ${selected ? 'bg-white/20 text-white' : 'bg-slate-200 text-slate-800'}`}>{s.taskXong}/{s.tongTask}</span>
        </button>
      </li>
    )
  }

  const roadmap = (
    <aside aria-label="Lộ trình" className="space-y-3 xl:sticky xl:top-4">
      <div className="rounded-2xl border border-slate-300 bg-white shadow-sm">
        <div className="flex items-center justify-between gap-2 border-b border-slate-200 px-4 py-3">
          <h2 className="text-base font-bold text-slate-900">Lộ trình</h2>
          {board.coTheQuanLyMilestone && (
            <button className="rounded-lg bg-slate-900 px-3 py-1.5 text-sm font-semibold text-white hover:bg-slate-700"
              onClick={() => setPhaseDialog({ kind: 'milestone', initial: null, parent: null })}>+ Milestone</button>
          )}
        </div>

        <div className="space-y-1 p-2">
          <button type="button" aria-current={scope?.kind === 'all'} onClick={() => setScope({ kind: 'all', id: 0 })}
            className={`w-full rounded-lg px-3 py-2.5 text-left transition-colors ${scope?.kind === 'all' ? 'bg-primary text-white shadow-sm' : 'hover:bg-slate-100'}`}>
            <span className="flex items-center justify-between font-semibold">Tất cả công việc
              <span className={`text-sm ${scope?.kind === 'all' ? 'text-white/90' : 'text-slate-600'}`}>{totalDone}/{board.tasks.length}</span></span>
            <span className={`mt-1.5 block h-1.5 overflow-hidden rounded-full ${scope?.kind === 'all' ? 'bg-white/30' : 'bg-slate-200'}`}>
              <span className="block h-full rounded-full bg-emerald-400" style={{ width: `${totalPercent}%` }} /></span>
          </button>
        </div>

        {board.milestones.map(m => {
          const selected = scope?.kind === 'milestone' && scope.id === m.maGiaiDoan
          const due = dueInfo(m.ngayKetThuc, m.trangThai === 'DaChot')
          const children = board.sprints.filter(s => s.maMilestone === m.maGiaiDoan)
          return (
            <section key={m.maGiaiDoan} className="border-t border-slate-200 p-2" aria-label={`Milestone ${m.ten}`}>
              <button type="button" aria-current={selected} onClick={() => setScope({ kind: 'milestone', id: m.maGiaiDoan })}
                className={`w-full rounded-lg px-3 py-2.5 text-left transition-colors ${selected ? 'bg-slate-900 text-white shadow-sm' : 'hover:bg-slate-100'}`}>
                <span className="flex items-start justify-between gap-2">
                  <span className="min-w-0">
                    <span className="flex items-center gap-2 font-bold">
                      <span aria-hidden className="text-base">🚩</span><span className="truncate">{m.ten}</span>
                    </span>
                    <span className={`block text-xs ${selected ? 'text-white/70' : 'text-slate-500'}`}>{shortDate(m.ngayBatDau)} – {shortDate(m.ngayKetThuc)} · {m.soSprint} sprint</span>
                  </span>
                  <span className="flex shrink-0 flex-col items-end gap-1">
                    {m.trangThai === 'DaChot' && <span className="rounded-full bg-slate-700 px-2 py-0.5 text-xs font-semibold text-white">Đã chốt</span>}
                    {due && <span className={`rounded-full px-2 py-0.5 text-xs font-semibold ${due.tone}`}>{due.text}</span>}
                  </span>
                </span>
                <span className={`mt-2 flex items-center gap-2 text-xs ${selected ? 'text-white/80' : 'text-slate-600'}`}>
                  <span className={`block h-2 flex-1 overflow-hidden rounded-full ${selected ? 'bg-white/25' : 'bg-slate-200'}`}>
                    <span className="block h-full rounded-full bg-emerald-400" style={{ width: `${m.tienDo}%` }} /></span>
                  {m.tienDo}%
                </span>
              </button>
              <ul className="mt-1 space-y-0.5 border-l-2 border-slate-200 pl-2 ml-4">
                {children.map(sprintRow)}
                {children.length === 0 && <li className="px-3 py-1.5 text-sm text-slate-500">Chưa có sprint con.</li>}
              </ul>
              <div className="mt-1 flex flex-wrap gap-x-3 gap-y-1 px-3 text-sm">
                {board.coTheQuanLySprint && m.trangThai === 'Mo' && (
                  <button className="font-semibold text-primary hover:underline" onClick={() => setPhaseDialog({ kind: 'sprint', initial: null, parent: m.maGiaiDoan })}>+ Sprint</button>
                )}
                {board.coTheQuanLyMilestone && m.trangThai === 'Mo' && (
                  <>
                    <button className="text-slate-700 hover:underline" onClick={() => setPhaseDialog({ kind: 'milestone', initial: m, parent: null })}>Sửa</button>
                    <button className="text-slate-700 hover:underline" disabled={busy}
                      onClick={() => void confirmThen(`Chốt milestone "${m.ten}"? Không thể hoàn tác.`, 'Chốt', () => kanbanService.closeMilestone(m.maGiaiDoan), 'Đã chốt milestone.')}>Chốt</button>
                    <button className="text-rose-700 hover:underline" disabled={busy}
                      onClick={() => void confirmThen(`Xóa milestone "${m.ten}"?`, 'Xóa', () => kanbanService.deleteMilestone(m.maGiaiDoan), 'Đã xóa milestone.', true)}>Xóa</button>
                  </>
                )}
              </div>
            </section>
          )
        })}

        {(looseSprints.length > 0 || board.coTheQuanLySprint) && (
          <section className="border-t border-slate-200 p-2" aria-label="Sprint lẻ">
            <button type="button" aria-current={scope?.kind === 'loose'} onClick={() => setScope({ kind: 'loose', id: 0 })}
              className={`w-full rounded-lg px-3 py-2 text-left font-bold transition-colors ${scope?.kind === 'loose' ? 'bg-slate-900 text-white' : 'hover:bg-slate-100'}`}>
              Sprint lẻ <span className={`text-sm font-normal ${scope?.kind === 'loose' ? 'text-white/70' : 'text-slate-500'}`}>(không thuộc milestone)</span>
            </button>
            <ul className="mt-1 space-y-0.5 border-l-2 border-slate-200 pl-2 ml-4">
              {looseSprints.map(sprintRow)}
              {looseSprints.length === 0 && <li className="px-3 py-1.5 text-sm text-slate-500">Chưa có sprint lẻ.</li>}
            </ul>
            {board.coTheQuanLySprint && (
              <div className="mt-1 px-3 text-sm">
                <button className="font-semibold text-primary hover:underline" onClick={() => setPhaseDialog({ kind: 'sprint', initial: null, parent: null })}>+ Sprint lẻ</button>
              </div>
            )}
          </section>
        )}
      </div>
    </aside>
  )

  // ----- Đầu bảng: tên phạm vi, tiến độ, hành động -----
  const stateChip = currentSprint ? SPRINT_STATE[currentSprint.trangThai] : null
  const sprintDue = currentSprint && currentSprint.trangThai !== 'DaKetThuc' ? dueInfo(currentSprint.ngayKetThuc, false) : null
  const header = (
    <section aria-label="Phạm vi đang xem" className="rounded-2xl border border-slate-300 bg-white p-5 shadow-sm">
      <div className="flex flex-wrap items-start justify-between gap-3">
        <div className="min-w-0">
          {parentOfSprint && <p className="text-sm font-medium text-slate-500">🚩 {parentOfSprint.ten}</p>}
          <h2 className="text-2xl font-bold leading-tight text-slate-900">{scopeTitle}</h2>
          <p className="mt-1.5 flex flex-wrap items-center gap-2 text-sm text-slate-600">
            {stateChip && <span className={`rounded-full px-2.5 py-0.5 font-semibold ${stateChip.chip}`}>{stateChip.label}</span>}
            {currentSprint && <span>{formatDate(currentSprint.ngayBatDau)} – {formatDate(currentSprint.ngayKetThuc)}</span>}
            {currentMilestone && <span>{formatDate(currentMilestone.ngayBatDau)} – {formatDate(currentMilestone.ngayKetThuc)}</span>}
            {sprintDue && <span className={`rounded-full px-2.5 py-0.5 font-semibold ${sprintDue.tone}`}>{sprintDue.text}</span>}
          </p>
        </div>
        <div className="flex flex-wrap gap-2">
          {board.coTheQuanLySprint && currentSprint?.trangThai === 'ChuaBatDau' && (
            <button className={primary} disabled={busy}
              onClick={() => void confirmThen(`Bắt đầu sprint "${currentSprint.ten}"? Từ lúc này mới kéo thả được các thẻ.`, 'Bắt đầu', () => kanbanService.startSprint(currentSprint.maGiaiDoan), 'Đã bắt đầu sprint.')}>▶ Bắt đầu sprint</button>
          )}
          {board.coTheQuanLySprint && currentSprint?.trangThai === 'DangChay' && (
            <button className="rounded-lg border border-amber-400 bg-amber-100 px-4 py-2.5 text-base font-semibold text-amber-900 hover:bg-amber-200" disabled={busy}
              onClick={() => setEndingSprint(currentSprint)}>■ Kết thúc sprint</button>
          )}
          {board.coTheQuanLySprint && currentSprint && currentSprint.trangThai !== 'DaKetThuc' && (
            <button className={secondary} onClick={() => setPhaseDialog({ kind: 'sprint', initial: currentSprint, parent: null })}>Sửa</button>
          )}
          {board.coTheQuanLySprint && currentSprint?.trangThai === 'ChuaBatDau' && (
            <button className="rounded-lg border border-rose-300 bg-white px-4 py-2.5 text-base font-medium text-rose-700 hover:bg-rose-50" disabled={busy}
              onClick={() => void confirmThen(`Xóa sprint "${currentSprint.ten}"?`, 'Xóa', () => kanbanService.deleteSprint(currentSprint.maGiaiDoan), 'Đã xóa sprint.', true)}>Xóa</button>
          )}
          {canAddTask && <button className={primary} onClick={() => setTaskDialog({ task: null, sprintId: defaultSprintId })}>+ Thêm thẻ</button>}
        </div>
      </div>
      <div className="mt-4 flex items-center gap-4">
        <div className="flex-1"><Bar percent={percent} thick /></div>
        <p className="whitespace-nowrap text-sm font-semibold text-slate-800">{done}/{tasks.length} task xong · {percent}%</p>
      </div>
      {board.bangMo && currentSprint?.trangThai === 'ChuaBatDau' && (
        <p className="mt-3 rounded-lg bg-slate-100 px-3 py-2 text-sm text-slate-700">Sprint chưa bắt đầu nên chưa kéo thả được thẻ. Nhóm trưởng bấm "Bắt đầu sprint" để mở.</p>
      )}
    </section>
  )

  // ----- Bốn cột -----
  const columns = (
    <section aria-label="Bảng Kanban" className="grid gap-4 sm:grid-cols-2 min-[1700px]:grid-cols-4">
      {COLUMNS.map(col => {
        const style = COLUMN_STYLE[col.key]
        const items = tasks.filter(t => t.trangThai === col.key)
        const droppable = dragging?.chuyenDuoc.includes(col.key) ?? false
        return (
          <div key={col.key}
            onDragOver={e => { if (droppable) { e.preventDefault(); setOverColumn(col.key) } }}
            onDragLeave={() => setOverColumn(current => (current === col.key ? null : current))}
            onDrop={e => { e.preventDefault(); setOverColumn(null); if (dragging) requestMove(dragging, col.key); setDragging(null) }}
            className={`flex min-h-48 flex-col overflow-hidden rounded-2xl border bg-slate-100 shadow-sm transition-all ${
              dragging ? (droppable ? (overColumn === col.key ? 'border-emerald-500 ring-4 ring-emerald-200' : 'border-emerald-300') : 'border-slate-300 opacity-50') : 'border-slate-300'}`}>
            <div className={`h-1.5 ${style.bar}`} />
            <h3 className="flex items-center justify-between px-4 pb-2 pt-3 text-base font-bold text-slate-900">
              <span className="flex items-center gap-2"><span aria-hidden className={`size-2.5 rounded-full ${style.dot}`} />{col.label}</span>
              <span className={`rounded-full px-2.5 py-0.5 text-sm font-bold ${style.badge}`}>{items.length}</span>
            </h3>
            <ul className="flex-1 space-y-2.5 px-3 pb-3">
              {items.map(task => {
                const due = dueInfo(task.hanChot, task.trangThai === 'HoanThanh')
                const mine = task.maNguoiNhan === myId
                return (
                  <li key={task.maCongViec} draggable={task.chuyenDuoc.length > 0 && !busy}
                    onDragStart={e => { e.dataTransfer.setData('text/plain', String(task.maCongViec)); setDragging(task) }}
                    onDragEnd={() => { setDragging(null); setOverColumn(null) }}
                    className={`rounded-xl border border-l-4 bg-white shadow-sm transition-shadow hover:shadow-md ${style.stripe} ${
                      due?.overdue ? 'border-rose-300' : 'border-slate-300'} ${mine ? 'ring-2 ring-primary/30' : ''} ${task.chuyenDuoc.length > 0 ? 'cursor-grab active:cursor-grabbing' : ''}`}>
                    <button type="button" className="block w-full px-3.5 pb-2 pt-3 text-left" onClick={() => setOpenTaskId(task.maCongViec)}>
                      <p className="text-base font-semibold leading-snug text-slate-900">{task.tieuDe}</p>
                      {task.moTa && <p className="mt-1 line-clamp-2 text-sm text-slate-600">{task.moTa}</p>}
                      <span className="mt-2.5 flex flex-wrap items-center gap-x-2.5 gap-y-1.5 text-sm text-slate-700">
                        {task.nguoiNhan
                          ? <span className="flex items-center gap-1.5"><Avatar name={task.nguoiNhan} id={task.maNguoiNhan} />{task.nguoiNhan.trim().split(' ').slice(-2).join(' ')}</span>
                          : <span className="rounded-full border border-dashed border-slate-400 px-2 py-0.5 text-xs text-slate-500">Chưa giao</span>}
                        {due && <span className={`rounded-full px-2 py-0.5 text-xs font-semibold ${due.tone}`}>{due.text}</span>}
                        {task.soBinhLuan > 0 && <span className="text-slate-600">💬 {task.soBinhLuan}</span>}
                      </span>
                      {scope && scope.kind !== 'sprint' && (
                        <span className="mt-2 inline-block rounded-md bg-slate-100 px-2 py-0.5 text-xs font-medium text-slate-700">{sprintMap.get(task.maSprint)?.ten}</span>
                      )}
                    </button>
                    {task.chuyenDuoc.length > 0 && (
                      <div className="flex flex-wrap gap-1.5 border-t border-slate-200 px-3 py-2">
                        {task.chuyenDuoc.map(to => {
                          const forward = COLUMNS.findIndex(c => c.key === to) > COLUMNS.findIndex(c => c.key === task.trangThai)
                          return (
                            <button key={to} type="button" disabled={busy} onClick={() => requestMove(task, to)}
                              aria-label={`Chuyển sang ${COLUMNS.find(c => c.key === to)!.label}`}
                              className={`rounded-md px-2.5 py-1 text-xs font-semibold transition-colors disabled:opacity-50 ${
                                forward ? 'bg-primary text-white hover:bg-primary-dark' : 'border border-slate-300 bg-white text-slate-700 hover:bg-slate-100'}`}>
                              {forward ? '' : '← '}{COLUMNS.find(c => c.key === to)!.label}{forward ? ' →' : ''}
                            </button>
                          )
                        })}
                      </div>
                    )}
                  </li>
                )
              })}
              {items.length === 0 && (
                <li className="rounded-xl border-2 border-dashed border-slate-300 px-3 py-6 text-center text-sm text-slate-500">
                  {dragging && droppable ? 'Thả thẻ vào đây' : 'Chưa có thẻ'}
                </li>
              )}
            </ul>
            {col.key === 'CanLam' && canAddTask && (
              <button type="button" className="mx-3 mb-3 rounded-xl border-2 border-dashed border-slate-400 py-2 text-sm font-semibold text-slate-700 hover:border-primary hover:text-primary"
                onClick={() => setTaskDialog({ task: null, sprintId: defaultSprintId })}>+ Thêm thẻ</button>
            )}
          </div>
        )
      })}
    </section>
  )

  return (
    <div className="grid items-start gap-5 xl:grid-cols-[20rem_minmax(0,1fr)]">
      {roadmap}
      <div className="min-w-0 space-y-4">
        {!board.bangMo && (
          <p role="status" className="rounded-xl border border-slate-300 bg-slate-100 px-4 py-3 text-base text-slate-800">
            <strong>Chỉ xem.</strong> {board.lyDoDong}
          </p>
        )}
        {header}
        {board.sprints.length === 0 && (
          <div className="rounded-2xl border-2 border-dashed border-slate-300 bg-white p-6 text-center text-base text-slate-700">
            Chưa có sprint nào. {board.coTheQuanLySprint ? 'Bấm "+ Sprint lẻ" ở lộ trình để tạo sprint đầu tiên.' : 'Nhóm trưởng sẽ tạo sprint đầu tiên.'}
          </div>
        )}
        {columns}
      </div>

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
        <PhaseDialog key={`${phaseDialog.kind}-${phaseDialog.initial?.maGiaiDoan ?? 'new'}-${phaseDialog.parent ?? 0}`} open kind={phaseDialog.kind}
          initial={phaseDialog.initial} defaultParent={phaseDialog.parent} milestones={board.milestones} onClose={() => setPhaseDialog(null)}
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

      {endingSprint && (
        <EndSprintDialog open sprint={endingSprint}
          unfinished={board.tasks.filter(t => t.maSprint === endingSprint.maGiaiDoan && t.trangThai !== 'HoanThanh').length}
          candidates={board.sprints.filter(s => s.maGiaiDoan !== endingSprint.maGiaiDoan && s.trangThai !== 'DaKetThuc')}
          onClose={() => setEndingSprint(null)}
          onSubmit={async next => { apply(await kanbanService.endSprint(endingSprint.maGiaiDoan, next)); toast.success('Đã kết thúc sprint.') }} />
      )}

      {returning && (
        <ReasonDialog open title="Trả task về" label="Lý do trả về" confirmLabel="Trả về" onClose={() => setReturning(null)}
          onSubmit={async reason => { apply(await kanbanService.moveTask(returning.maCongViec, 'DangLam', reason)); toast.success('Đã trả task về.') }} />
      )}
    </div>
  )
}
