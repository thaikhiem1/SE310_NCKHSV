import { useCallback, useEffect, useMemo, useState } from 'react'
import { ReasonDialog } from '../kanban/KanbanForms'
import { field, formatDate, primary } from '../../pages/groupResearch/shared'
import {
  FINAL_MAX_COMMENT, finalReportService, type DocumentComment, type DocumentCommentsView,
} from '../../services/finalReportService'
import { getErrorMessage } from '../../utils/getErrorMessage'
import { toast } from '../../utils/toast'

/**
 * Bình luận theo luồng trên một tài liệu (báo cáo, source code, tài liệu dự án). Mỗi bình luận gắn người viết và thời điểm,
 * không ai xóa được; chỉ GVHD ẩn được (kèm lý do). Trả lời chỉ hai tầng.
 */
export default function DocumentComments({ documentId, title = 'Bình luận' }: { documentId: number; title?: string }) {
  const [view, setView] = useState<DocumentCommentsView | null>(null)
  const [text, setText] = useState('')
  const [replyTo, setReplyTo] = useState<DocumentComment | null>(null)
  const [busy, setBusy] = useState(false)
  const [hiding, setHiding] = useState<DocumentComment | null>(null)

  const load = useCallback(async () => {
    try { setView(await finalReportService.comments(documentId)) }
    catch (e) { toast.error(getErrorMessage(e)) }
  }, [documentId])
  useEffect(() => { void load() }, [load])

  const roots = useMemo(() => (view?.binhLuans ?? []).filter(c => c.maBinhLuanCha === null), [view])
  const repliesOf = (id: number) => (view?.binhLuans ?? []).filter(c => c.maBinhLuanCha === id)

  const send = async () => {
    if (!text.trim()) return
    setBusy(true)
    try {
      setView(await finalReportService.addComment(documentId, text.trim(), replyTo?.maBinhLuan ?? null))
      setText(''); setReplyTo(null)
    } catch (e) { toast.error(getErrorMessage(e)) }
    finally { setBusy(false) }
  }

  const item = (c: DocumentComment, nested: boolean) => (
    <li key={c.maBinhLuan} className={`rounded-lg p-3 text-base ${nested ? 'ml-6' : ''} ${c.daAn ? 'bg-slate-50 text-slate-500' : 'bg-slate-100'}`}>
      <p className="text-sm text-slate-500">{c.nguoiViet} · {formatDate(c.ngayTao)}</p>
      <p className="mt-1 whitespace-pre-wrap">{c.noiDung}</p>
      {c.daAn && c.lyDoAn && <p className="mt-1 text-sm">Đã ẩn: {c.lyDoAn}</p>}
      <p className="mt-1 flex gap-3 text-sm">
        {view?.coTheBinhLuan && !c.daAn && <button type="button" className="text-primary underline" onClick={() => setReplyTo(c)}>Trả lời</button>}
        {view?.coTheAn && !c.daAn && <button type="button" className="text-rose-700 underline" onClick={() => setHiding(c)}>Ẩn bình luận</button>}
      </p>
    </li>
  )

  if (view === null) return <div className="h-12 animate-pulse rounded-lg bg-slate-200/70" aria-busy="true" />
  return (
    <section aria-label={title}>
      <h4 className="font-semibold">{title} ({view.binhLuans.length})</h4>
      {view.binhLuans.length === 0 ? <p className="mt-2 text-base text-slate-500">Chưa có bình luận.</p> : (
        <ul className="mt-2 space-y-2">
          {roots.map(root => (
            <li key={root.maBinhLuan} className="list-none">
              <ul className="space-y-2">{item(root, false)}{repliesOf(root.maBinhLuan).map(r => item(r, true))}</ul>
            </li>
          ))}
        </ul>
      )}
      {view.coTheBinhLuan && (
        <div className="mt-3">
          {replyTo && (
            <p className="mb-1 flex items-center justify-between rounded-lg bg-primary-soft px-3 py-1.5 text-sm">
              <span>Trả lời {replyTo.nguoiViet}</span>
              <button type="button" className="text-primary underline" onClick={() => setReplyTo(null)}>Hủy</button>
            </p>
          )}
          <label className="sr-only" htmlFor={`final-comment-${documentId}`}>Viết bình luận</label>
          <textarea id={`final-comment-${documentId}`} className={field} rows={3} maxLength={FINAL_MAX_COMMENT} placeholder="Viết bình luận..."
            value={text} onChange={e => setText(e.target.value)} />
          <div className="mt-2 flex justify-end">
            <button className={primary} disabled={busy || !text.trim()} onClick={() => void send()}>{busy ? 'Đang gửi...' : 'Gửi'}</button>
          </div>
        </div>
      )}
      <ReasonDialog open={hiding !== null} title="Ẩn bình luận" label="Lý do ẩn" confirmLabel="Ẩn" onClose={() => setHiding(null)}
        onSubmit={async reason => { if (hiding) setView(await finalReportService.hideComment(hiding.maBinhLuan, reason)) }} />
    </section>
  )
}
