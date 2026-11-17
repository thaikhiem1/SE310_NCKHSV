import { useEffect, useRef, type ReactNode } from 'react'

/**
 * Hộp thoại dùng thẻ dialog của trình duyệt: có sẵn bẫy tiêu điểm, đóng bằng Esc.
 * `side` hiện như ngăn trượt từ bên phải (dùng cho chi tiết), mặc định là hộp giữa màn hình.
 */
export default function Modal({ open, title, onClose, children, side = false }: {
  open: boolean; title: string; onClose: () => void; children: ReactNode; side?: boolean
}) {
  const ref = useRef<HTMLDialogElement>(null)
  useEffect(() => {
    const dialog = ref.current
    if (!dialog) return
    if (open && !dialog.open) dialog.showModal()
    if (!open && dialog.open) dialog.close()
  }, [open])

  const position = side
    ? 'ml-auto mr-0 h-full max-h-none w-full max-w-xl rounded-none sm:rounded-l-2xl'
    : 'm-auto w-full max-w-lg rounded-2xl'
  return (
    <dialog ref={ref} onClose={onClose} aria-label={title}
      className={`${position} border-0 p-0 shadow-xl backdrop:bg-slate-900/40`}
      onClick={event => { if (event.target === ref.current) onClose() }}>
      {open && (
        <div className="flex max-h-[90vh] flex-col">
          <div className="flex items-center justify-between gap-3 border-b border-slate-200 px-5 py-4">
            <h2 className="text-lg font-semibold">{title}</h2>
            <button type="button" aria-label="Đóng" onClick={onClose}
              className="rounded-lg px-3 py-1 text-xl leading-none text-slate-500 hover:bg-slate-100">×</button>
          </div>
          <div className="overflow-y-auto px-5 py-4">{children}</div>
        </div>
      )}
    </dialog>
  )
}
