import { useCallback, useEffect, useState } from 'react'
import Modal from '../common/Modal'
import { ReasonDialog } from './KanbanForms'
import { danger, field, formatDate, primary, secondary } from '../../pages/groupResearch/shared'
import { COLUMNS, kanbanService, type KanbanBoard, type KanbanComment, type KanbanTask } from '../../services/kanbanService'
import { getErrorMessage } from '../../utils/getErrorMessage'
import { toast } from '../../utils/toast'

/** Ngăn chi tiết task: thông tin, bình luận, sửa và xóa. Nhóm, GVHD và Khoa bình luận; chỉ GVHD ẩn được bình luận (kèm lý do). */
export default function TaskDrawer({ board, task, onClose, onEdit, onDelete, onChanged }: {
  board: KanbanBoard
  task: KanbanTask | null
  onClose: () => void
  onEdit: (task: KanbanTask) => void
  onDelete: (task: KanbanTask) => void
  onChanged: () => void
}) {
  const [comments, setComments] = useState<KanbanComment[] | null>(null)
  const [text, setText] = useState('')
  const [busy, setBusy] = useState(false)
  const [hiding, setHiding] = useState<KanbanComment | null>(null)
  const taskId = task?.maCongViec ?? null

  const load = useCallback(async () => {
    if (taskId === null) return
    try { setComments(await kanbanService.comments(taskId)) }
    catch (e) { toast.error(getErrorMessage(e)); setComments([]) }
  }, [taskId])
  useEffect(() => { setComments(null); setText(''); void load() }, [load])

  const send = async () => {
    if (taskId === null || !text.trim()) return
    setBusy(true)
    try { setComments(await kanbanService.addComment(taskId, text.trim())); setText(''); onChanged() }
    catch (e) { toast.error(getErrorMessage(e)) }
    finally { setBusy(false) }
  }

  const column = COLUMNS.find(c => c.key === task?.trangThai)
  const canComment = board.coTheBinhLuan
  const sprint = board.sprints.find(s => s.maGiaiDoan === task?.maSprint)

  return (
    <>
      <Modal open={task !== null} side title="Chi tiết task" onClose={onClose}>
        {task && (
          <div className="space-y-4">
            <div>
              <h3 className="text-xl font-semibold leading-snug">{task.tieuDe}</h3>
              <p className="mt-1 flex flex-wrap items-center gap-2 text-sm">
                <span className="rounded-full bg-slate-100 px-2.5 py-0.5 font-medium">{column?.label}</span>
                {sprint && <span className="text-slate-500">{sprint.ten}</span>}
              </p>
            </div>
            <dl className="grid gap-x-6 gap-y-1 text-base sm:grid-cols-[auto_1fr]">
              <dt className="text-slate-500">Người nhận</dt><dd>{task.nguoiNhan ?? 'Chưa giao'}</dd>
              <dt className="text-slate-500">Hạn chót</dt><dd>{task.hanChot ? formatDate(task.hanChot) : 'Chưa đặt'}</dd>
              <dt className="text-slate-500">Người tạo</dt><dd>{task.nguoiTao} · {formatDate(task.ngayTao)}</dd>
            </dl>
            <p className="whitespace-pre-wrap text-base">{task.moTa || 'Không có mô tả.'}</p>
            {(task.coTheSua || task.coTheXoa) && (
              <div className="flex gap-2">
                {task.coTheSua && <button className={secondary} onClick={() => onEdit(task)}>Sửa</button>}
                {task.coTheXoa && <button className={danger} onClick={() => onDelete(task)}>Xóa</button>}
              </div>
            )}

            <section aria-label="Bình luận" className="border-t border-slate-200 pt-4">
              <h4 className="font-semibold">Bình luận ({comments?.length ?? 0})</h4>
              {comments === null ? <div className="mt-2 h-12 animate-pulse rounded-lg bg-slate-200/70" />
                : comments.length === 0 ? <p className="mt-2 text-base text-slate-500">Chưa có bình luận.</p>
                  : (
                    <ul className="mt-2 space-y-2">
                      {comments.map(c => (
                        <li key={c.maBinhLuan} className={`rounded-lg p-3 text-base ${c.daAn ? 'bg-slate-50 text-slate-500' : 'bg-slate-100'}`}>
                          <p className="text-sm text-slate-500">{c.nguoiViet} · {formatDate(c.ngayTao)}</p>
                          <p className="mt-1 whitespace-pre-wrap">{c.noiDung}</p>
                          {c.daAn && c.lyDoAn && <p className="mt-1 text-sm">Đã ẩn: {c.lyDoAn}</p>}
                          {board.vaiTro === 'GVHD' && !c.daAn && board.bangMo && (
                            <button className="mt-1 text-sm text-rose-700 underline" onClick={() => setHiding(c)}>Ẩn bình luận</button>
                          )}
                        </li>
                      ))}
                    </ul>
                  )}
              {canComment && (
                <div className="mt-3">
                  <label className="sr-only" htmlFor="kanban-comment">Viết bình luận</label>
                  <textarea id="kanban-comment" className={field} rows={3} maxLength={2000} placeholder="Viết bình luận..."
                    value={text} onChange={e => setText(e.target.value)} />
                  <div className="mt-2 flex justify-end">
                    <button className={primary} disabled={busy || !text.trim()} onClick={() => void send()}>{busy ? 'Đang gửi...' : 'Gửi'}</button>
                  </div>
                </div>
              )}
            </section>
          </div>
        )}
      </Modal>
      <ReasonDialog open={hiding !== null} title="Ẩn bình luận" label="Lý do ẩn" confirmLabel="Ẩn"
        onClose={() => setHiding(null)}
        onSubmit={async reason => { if (hiding) { setComments(await kanbanService.hideComment(hiding.maBinhLuan, reason)) } }} />
    </>
  )
}
