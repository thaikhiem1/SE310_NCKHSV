import { useEffect, useRef, useState, useSyncExternalStore } from 'react'
import { answerConfirm, dismissToast, getToasts, subscribeToasts, type ToastItem, type ToastKind } from '../../utils/toast'

const STYLE: Record<ToastKind, { box: string; icon: string; symbol: string }> = {
  success: { box: 'border-emerald-300 bg-emerald-50 text-emerald-900', icon: 'bg-success text-white', symbol: '✓' },
  error: { box: 'border-rose-300 bg-rose-50 text-rose-900', icon: 'bg-danger text-white', symbol: '!' },
  warning: { box: 'border-amber-300 bg-amber-50 text-amber-900', icon: 'bg-warning text-white', symbol: '!' },
  info: { box: 'border-blue-200 bg-primary-soft text-primary-dark', icon: 'bg-primary text-white', symbol: 'i' },
}

function ToastCard({ item }: { item: ToastItem }) {
  const [paused, setPaused] = useState(false)
  const style = STYLE[item.kind]
  // Mỗi lần thông báo lặp lại (count đổi) thì hẹn giờ lại; rê chuột hoặc focus thì tạm dừng.
  const timer = useRef<number | undefined>(undefined)
  useEffect(() => {
    if (item.durationMs <= 0 || paused) return
    timer.current = window.setTimeout(() => dismissToast(item.id), item.durationMs)
    return () => window.clearTimeout(timer.current)
  }, [item.id, item.count, item.durationMs, paused])

  return (
    <div
      role={item.kind === 'error' ? 'alert' : 'status'}
      onMouseEnter={() => setPaused(true)} onMouseLeave={() => setPaused(false)}
      onFocus={() => setPaused(true)} onBlur={() => setPaused(false)}
      className={`toast-enter pointer-events-auto flex w-full items-start gap-3 rounded-xl border p-4 shadow-lg ${style.box}`}
    >
      <span aria-hidden className={`mt-0.5 flex size-6 shrink-0 items-center justify-center rounded-full text-sm font-bold ${style.icon}`}>{style.symbol}</span>
      <div className="min-w-0 flex-1">
        <p className="break-words text-base leading-snug">
          {item.message}
          {item.count > 1 && <span className="ml-2 rounded-full bg-black/10 px-2 py-0.5 text-sm font-medium">×{item.count}</span>}
        </p>
        {item.action && (
          <button type="button" className="mt-2 text-sm font-semibold underline underline-offset-2"
            onClick={() => { item.action?.onClick(); dismissToast(item.id) }}>
            {item.action.label}
          </button>
        )}
      </div>
      <button type="button" aria-label="Đóng thông báo" onClick={() => dismissToast(item.id)}
        className="-mr-1 -mt-1 shrink-0 rounded-md p-1 text-xl leading-none opacity-60 hover:opacity-100 focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-current">
        ×
      </button>
    </div>
  )
}

/** Thông báo xác nhận: hiện giữa phía trên màn hình, chờ chọn Xác nhận hoặc Hủy; Esc là hủy. */
function ConfirmCard({ item }: { item: ToastItem }) {
  const confirm = item.confirm!
  const cancelRef = useRef<HTMLButtonElement>(null)
  const okRef = useRef<HTMLButtonElement>(null)
  // Việc nguy hiểm thì focus nút Hủy; còn lại focus nút Xác nhận để thao tác bằng bàn phím nhanh.
  useEffect(() => { (confirm.danger ? cancelRef : okRef).current?.focus() }, [confirm.danger])
  useEffect(() => {
    const onKey = (event: KeyboardEvent) => { if (event.key === 'Escape') answerConfirm(item.id, false) }
    document.addEventListener('keydown', onKey)
    return () => document.removeEventListener('keydown', onKey)
  }, [item.id])
  return (
    <div role="alertdialog" aria-modal="false" aria-label="Xác nhận" aria-describedby={`confirm-${item.id}`}
      className={`toast-enter pointer-events-auto w-full rounded-xl border-2 bg-white p-5 shadow-2xl ${confirm.danger ? 'border-rose-400' : 'border-amber-400'}`}>
      <div className="flex items-start gap-3">
        <span aria-hidden className={`mt-0.5 flex size-7 shrink-0 items-center justify-center rounded-full text-base font-bold text-white ${confirm.danger ? 'bg-danger' : 'bg-warning'}`}>?</span>
        <p id={`confirm-${item.id}`} className="whitespace-pre-line break-words text-base leading-snug text-ink">{item.message}</p>
      </div>
      <div className="mt-4 flex justify-end gap-2">
        <button ref={cancelRef} type="button" onClick={() => answerConfirm(item.id, false)}
          className="rounded-lg border border-slate-300 bg-white px-4 py-2 text-base font-medium hover:bg-slate-50 focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-primary">
          {confirm.cancelLabel}
        </button>
        <button ref={okRef} type="button" onClick={() => answerConfirm(item.id, true)}
          className={`rounded-lg px-4 py-2 text-base font-semibold text-white focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-primary ${confirm.danger ? 'bg-danger hover:bg-rose-700' : 'bg-primary hover:bg-primary-dark'}`}>
          {confirm.confirmLabel}
        </button>
      </div>
    </div>
  )
}

/** Khung hiển thị thông báo nổi. Đặt một lần ở App. Máy tính: góc dưới bên phải; điện thoại: kéo dài đáy màn hình. */
export default function ToastViewport() {
  const items = useSyncExternalStore(subscribeToasts, getToasts, getToasts)
  const confirms = items.filter(item => item.confirm)
  const plain = items.filter(item => !item.confirm)
  return (
    <>
      {confirms.length > 0 && (
        <div className="pointer-events-none fixed inset-0 z-[110] flex flex-col items-center gap-3 bg-black/30 p-4 pt-[15vh]">
          <div className="flex w-full max-w-lg flex-col gap-3">
            {confirms.map(item => <ConfirmCard key={item.id} item={item} />)}
          </div>
        </div>
      )}
      <div aria-label="Thông báo" className="pointer-events-none fixed inset-x-0 bottom-0 z-[100] flex flex-col items-stretch gap-3 p-4 sm:inset-x-auto sm:right-0 sm:w-[26rem]">
        {plain.map(item => <ToastCard key={item.id} item={item} />)}
      </div>
    </>
  )
}
